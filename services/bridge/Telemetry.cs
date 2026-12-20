using System.Text.Json.Nodes;
using Grpc.Core;
using Grpc.Net.Client;
using Google.Protobuf;
using Sc.Game.Telemetry.V1;
using Rpc=Sc.Game.Telemetry.V1.GameTelemetryService.GameTelemetryServiceClient;

sealed partial class Hub {
    async Task Stream(CancellationToken stop){
        var formatter=new JsonFormatter(new JsonFormatter.Settings(true));
        var key=Environment.GetEnvironmentVariable("SC_PASSPHRASE");
        if(!string.IsNullOrEmpty(key))auth.Add("authorization","Bearer "+key);
        while(!stop.IsCancellationRequested){
            try{
                var uri=new Uri(Environment.GetEnvironmentVariable("FP_GAME")??"http://127.0.0.1:2942");
                if(uri.Host!="127.0.0.1")throw new InvalidOperationException();
                using var channel=GrpcChannel.ForAddress(uri);
                var client=new Rpc(channel);
                using var stream=client.TelemetryStream(new(),auth,cancellationToken:stop);
                long refresh=0;ulong? old=null;
                lock(gate){rpc=client;context="";Reset("connecting");}
                while(true){
                    using var deadline=CancellationTokenSource.CreateLinkedTokenSource(stop);
                    deadline.CancelAfter(4500);
                    if(!await stream.ResponseStream.MoveNext(deadline.Token))break;
                    var f=stream.ResponseStream.Current;
                    if(f.Header==null||f.Header.Sequence==old)continue;
                    old=f.Header.Sequence;
                    var v=f.Vehicle?.State;var actor=f.Actor?.State;
                    string mode=f.Game?.MenuOpen==true||f.Game is not null&&(int)f.Game.State!=3?"menu":v==null&&actor==null?"waiting":"live";
                    var ctx=$"{mode}|{v?.ClassName}|{v?.Name}|{actor?.SeatName}|{actor?.Locomotion}|{actor?.OperatorMode}";
                    var data=JsonNode.Parse(formatter.Format(f))!;
                    data.RemoveUnused();
                    bool fetch;
                    lock(gate){
                        if(context!=ctx||state!=mode){Reset(mode);context=ctx;refresh=0;}
                        frame=data;lastFrame=Now;seq++;
                        fetch=mode=="live"&&Now>=refresh;
                    }
                    if(fetch){
                        refresh=Now+12000;
                        _=Refresh(client,session,stop);
                    }
                }
                lock(gate)Reset("offline");
            }catch(RpcException ex){lock(gate)Reset(ex.StatusCode is StatusCode.Unauthenticated or StatusCode.PermissionDenied?"auth":"offline");}
            catch(Exception){lock(gate)Reset("offline");}
            await Task.Delay(2000,stop);
        }
    }
    async Task Refresh(Rpc client,string id,CancellationToken stop){
        try{
            var available=await client.ListTriggerableActionsAsync(new(),auth,DateTime.UtcNow.AddSeconds(3),stop);
            lock(gate)if(session==id){
                actions.Clear();
                foreach(var a in available.Actions)if(catalog.Contains(a.ActionName))actions.Add(a.ActionName);
            }
        }catch{lock(gate)if(id==session)actions.Clear();}
    }
    bool gear=true,lights=false,doors=false,vtol=false,coupled=true,power=true,shields=true,weapons=true,engines=true;
    string op="FLIGHT",master="SCM";
    void Simulate(string a){
        switch(Resource(a)){
            case "gear":gear=a=="v_deploy_landing_system";break;
            case "doors":doors=a=="v_open_all_doors";break;
            case "lights":lights=a=="v_lights_on";break;
            case "vtol":vtol=a=="v_vtol_on";break;
            case "coupled":coupled=a.EndsWith("_off");break;
            case "mode":master=a.EndsWith("nav")?"NAVIGATION":"SCM";break;
            case "operator":op=a.Split('_')[2].ToUpperInvariant();break;
            case "v_power":power=a.EndsWith("_on");break;
            case "v_power_shields":shields=!shields;break;
            case "v_power_weapons":weapons=!weapons;break;
            case "v_power_thrusters":engines=!engines;break;
        }
        Demo();
    }
    void Demo(){
        if(scene is "offline" or "menu")return;
        if(actions.Count==0&&scene!="foot")actions.UnionWith(("v_deploy_landing_system v_retract_landing_system v_vtol_on v_vtol_off v_lights_on v_lights_off v_open_all_doors v_close_all_doors v_ifcs_vector_decoupling_on v_ifcs_vector_decoupling_off v_atc_request v_master_mode_set_scm v_master_mode_set_nav v_set_mining_mode v_set_salvage_mode v_set_scan_mode v_set_flight_mode v_set_quantum_mode v_power_set_on v_power_set_off v_power_toggle_weapons v_power_toggle_thrusters v_power_toggle_shields v_invoke_ping v_eject v_self_destruct v_emergency_exit").Split(' '));
        if(scene=="foot")actions.UnionWith(catalog.Where(x=>x.StartsWith("emote_")));
        var t=Now/1000d;bool low=scene=="alert";
        string Deploy(bool x)=>x?"DEPLOYED":"RETRACTED";
        object Gauge(int n)=>new{current=n,max=100};
        frame=System.Text.Json.JsonSerializer.SerializeToNode(new{
            vehicle=scene=="foot"?null:new{state=new{
                name="F7 MK II",className="ANVL_Hornet",health=.96,lightsEnabled=lights,
                doors=new{openState=doors?"OPENED":"CLOSED"},
                power=new{powerplants=power,engines=power&&engines,weapons=power&&weapons,shieldGenerators=power&&shields,coolers=power,sensors=power},
                shields=new{level=power&&shields?(low?.12:.82):0,faces=new[]{.88,.76}},
                masterMode=new{mode=master},quantumTravel=new{state="READY",spoolRatio=.94,calibrationRatio=.72,destination=new{displayName="ARC-L1"},remainingDistanceM=18273000,etaSeconds=84},
                flight=new{state=new{gear=Deploy(gear),vtol=Deploy(vtol)},settings=new{ifcsCoupled=new{active=coupled}},
                instruments=new{speed=86+Math.Sin(t)*4,radarAltitude=320+Math.Cos(t*.4)*13,verticalSpeedIndicator=-5.2*Math.Sin(t*.4),heading=274,hydrogenFuel=.76,quantumFuel=.93,boost=new{reserves=.91}}}
            }},
            weapons=new{presetName="ALPHA",weapons=new[]{new{name="PANTHER",readyToFire=power&&weapons},new{name="OMNISKY",readyToFire=power&&weapons}},countermeasures=new[]{new{type="DECOY",amount=24},new{type="NOISE",amount=4}}},
            actor=new{state=new{operatorMode=scene=="foot"?"ON FOOT":op,seatName=scene=="foot"?"":"PILOT",trackedContract=new{details=new{title="轨道补给",giverName="PORT CONTROL",currentObjective=new{text="前往指定机库"},objectivesCompleted=1,objectivesTotal=3}}},
            vitals=new{health=Gauge(97),oxygen=Gauge(88),heartRate=74+(int)(Math.Sin(t)*4),hunger=Gauge(68),thirst=Gauge(71)}},
            game=new{debug=new{fps=95+Math.Sin(t)*7,network=new{pingMs=36,packetLossPercent=0},server=new{fps=30}}}
        });lastFrame=Now;seq++;
    }
}
static class Privacy{
    public static void RemoveUnused(this JsonNode f){
        static void Keep(JsonNode? obj,params string[] allowed){
            if(obj is not JsonObject map)return;
            foreach(var key in map.Select(k=>k.Key).Except(allowed).ToArray())map.Remove(key);
        }
        Keep(f,"vehicle","actor","weapons","game");
        Keep(f["actor"],"state","vitals");
        Keep(f["actor"]?["state"],"operatorMode","seatName","trackedContract");
        Keep(f["actor"]?["state"]?["trackedContract"]?["details"],"title","giverName","currentObjective","objectivesCompleted","objectivesTotal");
        Keep(f["actor"]?["vitals"],"health","heartRate","hunger","thirst","oxygen");
        Keep(f["weapons"],"presetName","weapons","countermeasures");
        Keep(f["game"],"debug");
        Keep(f["game"]?["debug"],"network","fps","server");
        Keep(f["game"]?["debug"]?["network"],"pingMs","packetLossPercent");
        Keep(f["game"]?["debug"]?["server"],"fps");
        Keep(f["vehicle"]?["state"]?["flight"]?["settings"],"ifcsCoupled");
    }
}
