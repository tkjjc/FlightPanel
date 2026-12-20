using Sc.Game.Telemetry.V1;
using Grpc.Core;
using Microsoft.AspNetCore.Server.Kestrel.Core;
var b=WebApplication.CreateBuilder(args);
b.WebHost.ConfigureKestrel(k=>k.Listen(System.Net.IPAddress.Loopback,14942,l=>l.Protocols=HttpProtocols.Http2));
b.Services.AddGrpc();
b.Logging.ClearProviders();
var app=b.Build();
app.MapGrpcService<Fixture>();
await app.StartAsync();Console.WriteLine("fixture");await app.WaitForShutdownAsync();

class Fixture:GameTelemetryService.GameTelemetryServiceBase{
    static volatile int gear=3, freeze;
    static void Check(ServerCallContext c){
        if(c.RequestHeaders.FirstOrDefault(h=>h.Key=="authorization")?.Value!="Bearer fixture")
            throw new RpcException(new Status(StatusCode.Unauthenticated,"invalid"));
    }
    public override async Task TelemetryStream(TelemetryStreamRequest req,IServerStreamWriter<TelemetryStreamResponse> stream,ServerCallContext c){
        Check(c);ulong seq=0;
        while(!c.CancellationToken.IsCancellationRequested){
            if(freeze>0){freeze=0;await Task.Delay(3000,c.CancellationToken);}
            await stream.WriteAsync(new(){Header=new(){Sequence=++seq},Vehicle=new(){State=new(){Name="RIG",Flight=new(){State=new(){Gear=(VehicleComponentDeploymentState)gear},Instruments=new(){Speed=127,RadarAltitude=442}}}},Game=new(){State=(GameState)3}});
            await Task.Delay(55,c.CancellationToken);
        }
    }
    public override Task<ListTriggerableActionsResponse> ListTriggerableActions(ListTriggerableActionsRequest req,ServerCallContext c){
        Check(c);var list=new ListTriggerableActionsResponse();
        foreach(var s in new[]{"v_deploy_landing_system","v_retract_landing_system","v_invoke_ping","unlisted"})list.Actions.Add(new TriggerableAction(){ActionName=s});
        return Task.FromResult(list);
    }
    public override async Task<TriggerGameActionResponse> TriggerGameAction(TriggerGameActionRequest req,ServerCallContext c){
        Check(c);Console.WriteLine(req.ActionName);
        if(req.ActionName=="v_invoke_ping")freeze=1;
        else {await Task.Delay(260);gear=req.ActionName=="v_deploy_landing_system"?3:1;}
        return new(){Status=(TriggerGameActionStatus)1};
    }
}

