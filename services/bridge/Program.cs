using System.Net;
using System.Net.WebSockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Threading.Channels;
using Grpc.Core;
using Grpc.Net.Client;
using Google.Protobuf;
using Sc.Game.Telemetry.V1;
using Rpc = Sc.Game.Telemetry.V1.GameTelemetryService.GameTelemetryServiceClient;

Directory.SetCurrentDirectory(AppContext.BaseDirectory);
var live = args.Contains("--live");
var port = int.Parse(Environment.GetEnvironmentVariable("FP_PORT") ?? "4876");
string? lan = Environment.GetEnvironmentVariable("FP_LAN");
string? cert = Environment.GetEnvironmentVariable("FP_PFX");
var builder = WebApplication.CreateBuilder(new WebApplicationOptions{WebRootPath="wwwroot"});
builder.Logging.ClearProviders();
builder.WebHost.ConfigureKestrel(k=>{
    k.Listen(IPAddress.Loopback,port);
    if (!string.IsNullOrEmpty(lan)){
        var address=IPAddress.Parse(lan);
        var b=address.GetAddressBytes();
        if(b.Length!=4 || !(b[0]==10 || b[0]==192&&b[1]==168 || b[0]==172&&b[1]>=16&&b[1]<=31))
            throw new Exception("FP_LAN requires a private IPv4 address");
        k.Listen(address,port,l=>l.UseHttps(cert??throw new Exception("Set FP_PFX"),Environment.GetEnvironmentVariable("FP_PFX_PASSWORD")));
    }
});
var app=builder.Build();
var hub=new Hub(live,lan,port);
app.Use(async(c,next)=>{
    if(!IPAddress.TryParse(c.Request.Host.Host,out var addr)|| !addr.Equals(c.Connection.LocalIpAddress)){
        c.Response.StatusCode=403;return;
    }
    c.Response.Headers["Content-Security-Policy"]="default-src 'self'; connect-src 'self' ws://127.0.0.1:"+port+" wss:; style-src 'self' 'unsafe-inline'; frame-ancestors 'none'; base-uri 'none'";
    c.Response.Headers["Referrer-Policy"]="no-referrer";
    c.Response.Headers["Cache-Control"]="no-cache";
    await next();
});
app.UseDefaultFiles();app.UseStaticFiles();app.UseWebSockets();
app.Map("/ws",async (HttpContext c)=>{
    if(!c.WebSockets.IsWebSocketRequest || c.Request.Headers.Origin.ToString()!=c.Request.Scheme+"://"+c.Request.Host){
        c.Response.StatusCode=403;return;
    }
    using var socket=await c.WebSockets.AcceptWebSocketAsync();
    await hub.Serve(socket,IPAddress.IsLoopback(c.Connection.RemoteIpAddress!),c.RequestAborted);
});
await app.StartAsync();
var url=$"http://127.0.0.1:{port}/#host={hub.Secret}";
Console.WriteLine(url);
if(args.Contains("--open")) System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(url){UseShellExecute=true});
var stop=app.Lifetime.ApplicationStopping;
_ = hub.Run(stop);
await app.WaitForShutdownAsync();

sealed class Peer(WebSocket ws,bool local){
    public readonly string Id=Guid.NewGuid().ToString("N")[..10];
    public readonly bool Local=local;
    public readonly WebSocket Socket=ws;
    public readonly Channel<string> Output=Channel.CreateBounded<string>(32);
    public string Role="guest", Name="设备";
    public long Last, Armed, Grant;
    public string? Danger;
    public void Send(object o){
        if(!Output.Writer.TryWrite(JsonSerializer.Serialize(o))) Socket.Abort();
    }
}
sealed partial class Hub(bool live,string? lan,int port){
    public readonly string Secret=Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
    readonly object gate=new();
    readonly List<Peer> peers=new();
    readonly HashSet<string> seen=new();
    readonly Dictionary<string,long> latest=new();
    readonly Dictionary<string,SemaphoreSlim> locks=new();
    readonly HashSet<string> catalog=JsonSerializer.Deserialize<Dictionary<string,string[]>>(File.ReadAllText("actions.json"))!.Keys.ToHashSet();
    readonly HashSet<string> actions=new();
    readonly Dictionary<string,string> results=new();
    static long Now=>Environment.TickCount64;
    static string Code()=>RandomNumberGenerator.GetInt32(100000,1000000).ToString();
    string code=Code(),state=live?"connecting":"demo",session=Guid.NewGuid().ToString("N"),context="",scene="flight";
    long expiry=Now+120000,lastFrame,seq,order,failStart;
    int fails;
    Rpc? rpc;
    Metadata auth=new();
    JsonNode? frame;
    bool Active=>state is "live" or "demo" && Now-lastFrame<2200;
    static bool Danger(string a)=>a is "v_eject" or "v_self_destruct" or "v_emergency_exit" or "v_jettison_volatile_cargo";
    static string Resource(string a)=>a switch{
        "v_deploy_landing_system" or "v_retract_landing_system" or "v_toggle_landing_system"=>"gear",
        "v_lights_on" or "v_lights_off" or "v_lights"=>"lights",
        "v_open_all_doors" or "v_close_all_doors" or "v_toggle_all_doors"=>"doors",
        "v_lock_all_doors" or "v_unlock_all_doors" or "v_toggle_all_doorlocks"=>"locks",
        "v_transform_deploy" or "v_transform_retract" or "v_transform_cycle"=>"wings",
        _ when a.StartsWith("v_power_")=>a.Replace("_set","").Replace("_toggle","").Replace("_on","").Replace("_off",""),
        _ when a.StartsWith("v_master_mode_")=>"mode",
        _ when a.StartsWith("v_vtol_")=>"vtol",
        _ when a.StartsWith("v_ifcs_vector_decoupling_")=>"coupled",
        _ when a.StartsWith("v_set_")&&a.EndsWith("_mode")=>"operator",
        _=>a
    };
    void Reset(string next){
        session=Guid.NewGuid().ToString("N");seq=0;state=next;seen.Clear();latest.Clear();results.Clear();actions.Clear();frame=null;
        foreach(var p in peers)p.Danger=null;
    }
    void Devices(){
        foreach(var p in peers.Where(x=>x.Role=="host"))
            p.Send(new{type="devices",code,seconds=Math.Max(0,(expiry-Now)/1000),url=string.IsNullOrEmpty(lan)?"":$"https://{lan}:{port}/",devices=peers.Where(x=>x.Role is "pending" or "read" or "control").Select(x=>new{id=x.Id,name=x.Name,role=x.Role})});
    }
    void Role(Peer p,string role){
        p.Role=role;p.Grant++;p.Danger=null;p.Send(new{type="role",role,live});Devices();
    }
    public async Task Serve(WebSocket ws,bool local,CancellationToken stop){
        var p=new Peer(ws,local);
        lock(gate){if(peers.Count>=32)return;peers.Add(p);}
        using var end=CancellationTokenSource.CreateLinkedTokenSource(stop);
        var writer=Task.Run(async()=>{
            try{await foreach(var s in p.Output.Reader.ReadAllAsync(end.Token))
                await ws.SendAsync(Encoding.UTF8.GetBytes(s),WebSocketMessageType.Text,true,end.Token);
            }catch{ws.Abort();}
        });
        try{
            var buf=new byte[4096];
            while(ws.State==WebSocketState.Open){
                int n=0;
                using var timeout=CancellationTokenSource.CreateLinkedTokenSource(stop);
                timeout.CancelAfter(TimeSpan.FromSeconds(45));
                while(true){
                    var r=await ws.ReceiveAsync(new ArraySegment<byte>(buf,n,buf.Length-n),timeout.Token);
                    if(r.MessageType!=WebSocketMessageType.Text)return;
                    n+=r.Count;if(r.EndOfMessage)break;if(n==buf.Length)return;
                }
                var msg=JsonNode.Parse(buf.AsSpan(0,n))!.AsObject();
                lock(gate)Handle(p,msg);
            }
        }catch(Exception e) when(e is WebSocketException or OperationCanceledException or JsonException or InvalidOperationException or FormatException){}
        finally{lock(gate){peers.Remove(p);p.Role="closed";Devices();}end.Cancel();await writer;}
    }
    void Handle(Peer p,JsonObject m){
        string V(string k)=>m[k]?.ToString()??"";
        var op=V("op");
        void Error(string error)=>p.Send(new{type="error",error});
        if(op=="ping")return;
        if(op=="host"&&p.Local&&V("secret")==Secret){Role(p,"host");return;}
        if(op=="pair"&&p.Role=="guest"){
            if(Now-failStart>60000){fails=0;failStart=Now;}
            if(fails>=8){Error("稍后再试");return;}
            if(V("code")!=code||Now>expiry){fails++;Error("配对码无效或过期");return;}
            p.Name=V("name") is {Length:>0 and <=30} name?name:"设备";
            code=Code();expiry=Now+120000;Role(p,"pending");return;
        }
        if(p.Role=="host"){
            if(op=="rotate"){code=Code();expiry=Now+120000;fails=0;Devices();return;}
            if(op=="grant"){
                var device=peers.FirstOrDefault(x=>x.Id==V("id")&&x.Role is "pending" or "read" or "control");
                var role=V("role");
                if(device!=null && (role=="guest" || role=="read" || role=="control" && device.Role=="read"))Role(device,role);
                return;
            }
            if(op=="scene"&&!live&&V("scene") is "flight" or "alert" or "foot" or "offline" or "menu"){
                scene=V("scene");Reset(scene is "offline" or "menu"?scene:"demo");Demo();return;
            }
        }
        var a=V("action");
        if(p.Role is not ("host" or "control")||!Active||session!=V("session")||!actions.Contains(a)){Error("无控制权、数据过期或动作不可用");return;}
        if(op=="cancel"){p.Danger=null;return;}
        if(!long.TryParse(V("at"),out var stamp)||DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()-stamp is <0 or >2000){
            Error("请求已过期，请看最新仪表再操作");return;
        }
        if(op=="arm"&&Danger(a)){p.Danger=a;p.Armed=Now;p.Send(new{type="armed",action=a});return;}
        if(op!="act"||!Guid.TryParse(V("id"),out _)||!seen.Add(V("id"))){Error("请求无效或重复");return;}
        if(Danger(a)){
            var ok=p.Danger==a&&Now-p.Armed is >=1800 and <10000;p.Danger=null;
            if(!ok){Error("安全锁未解除");return;}
        }
        if(Now-p.Last<80){Error("操作过快");return;}p.Last=Now;
        string key=Resource(a);
        bool target=key!=a&&!a.Contains("toggle")&&!a.EndsWith("_cycle")&&a!="v_lights";
        if(!target&&results.GetValueOrDefault(key)?.StartsWith("…")==true){Error("上一请求处理中");return;}
        if(!locks.ContainsKey(key))locks[key]=new(1);
        latest[key]=++order;results[key]="… "+a;
        _=Execute(p,session,key,a,order,target,Now,p.Grant);
    }
    async Task Execute(Peer p,string original,string key,string action,long ticket,bool target,long start,long grant){
        var mutex=locks[key];
        if(target)await Task.Delay(125);
        await mutex.WaitAsync();
        try{
            Task<TriggerGameActionResponse>? sent=null;
            lock(gate){
                if(original!=session||latest.GetValueOrDefault(key)!=ticket)return;
                if(!Active||Now-start>1800||p.Grant!=grant||p.Role is not ("host" or "control")||!actions.Contains(action)){
                    results[key]="已取消 "+action;return;
                }
                if(live)sent=rpc!.TriggerGameActionAsync(new(){ActionName=action},auth,DateTime.UtcNow.AddSeconds(2)).ResponseAsync;
                else Simulate(action);
            }
            string outcome="模拟完成";
            if(sent!=null){
                try{var reply=await sent;outcome=(int)reply.Status==1?"已受理":reply.Status.ToString();}
                catch(RpcException){outcome="回执未知";}
            }
            lock(gate)if(original==session&&latest.GetValueOrDefault(key)==ticket){
                results[key]=outcome+" "+action;p.Send(new{type="receipt",action,outcome,ticket});
            }
        }finally{mutex.Release();}
    }
    public async Task Run(CancellationToken stop){
        if(live)_=Stream(stop);
        using var tick=new PeriodicTimer(TimeSpan.FromMilliseconds(125));
        int i=0;
        while(await tick.WaitForNextTickAsync(stop))lock(gate){
            if(!live)Demo();
            if(state=="live"&&!Active)Reset("stale");
            if(++i%8==0){if(Now>=expiry){code=Code();expiry=Now+120000;}Devices();}
            var packet=new{type="frame",live,state,session,seq,at=DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),age=Active?Now-lastFrame:-1,frame=Active?frame:null,actions=Active?actions.ToArray():Array.Empty<string>(),results};
            foreach(var p in peers)if(p.Role is "host" or "read" or "control")p.Send(packet);
        }
    }
}
