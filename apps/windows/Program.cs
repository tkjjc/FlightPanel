using System;
using System.IO;
using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Linq;
using Microsoft.Web.WebView2.Wpf;
using Microsoft.Web.WebView2.Core;
using System.Threading.Tasks;
using System.Security.Cryptography.X509Certificates;
using System.Security.Cryptography;
using System.Net;

class Desk:Window {
    static bool Smoke=>Environment.GetCommandLineArgs().Contains("--smoke");
    static readonly string Home=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"FlightPanel");
    static Brush ColorOf(string s)=>new SolidColorBrush((Color)ColorConverter.ConvertFromString(s));
    Process bridge;
    string url;
    StackPanel controls=new StackPanel{Margin=new Thickness(34)};
    TextBlock status=new TextBlock{TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,12,0,12)};
    PasswordBox secret=new PasswordBox{Height=34,FontSize=16};
    ComboBox listen=new ComboBox{Height=34};
    CheckBox agree=new CheckBox{Content="我已阅读连接说明与 RSI 条款并符合其使用条件",Foreground=ColorOf("#D0EBE5"),Margin=new Thickness(0,16,0,8)};
    Button ButtonOf(string title,Action action){
        var b=new Button{Content=title,Padding=new Thickness(14,9,14,9),Margin=new Thickness(0,5,8,5),Background=ColorOf("#13353B"),BorderBrush=ColorOf("#397D78"),Foreground=ColorOf("#B2FDE4")};
        b.Click+=(_,_)=>action();return b;
    }
    void LabelOf(string s)=>controls.Children.Add(new TextBlock{Text=s,TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,10,0,10)});
    [STAThread] public static void Main(){new Application().Run(new Desk());}
    Desk(){
        Title="FlightPanel  /  本机桥接";Width=660;Height=700;MinWidth=490;MinHeight=440;
        WindowStartupLocation=WindowStartupLocation.CenterScreen;FontSize=15;
        Foreground=ColorOf("#AAE3D6");Background=ColorOf("#091519");
        controls.Children.Add(new TextBlock{Text="FLIGHTPANEL   /   01",FontSize=28,FontWeight=FontWeights.Bold});
        LabelOf("非官方免费工具　·　模拟模式无需游戏。实机模式只读游戏提供的遥测，并转发手动操作。仅与自己的设备配对，遥测不写入历史文件。");
        LabelOf("网络范围");
        listen.Items.Add("仅本机");
        foreach(var ip in NetworkInterface.GetAllNetworkInterfaces().Where(a=>a.OperationalStatus==OperationalStatus.Up).SelectMany(a=>a.GetIPProperties().UnicastAddresses).Select(u=>u.Address).Where(a=>a.AddressFamily==AddressFamily.InterNetwork)){
            var b=ip.GetAddressBytes();if(b[0]==10||b[0]==192&&b[1]==168||b[0]==172&&b[1]>=16&&b[1]<=31)listen.Items.Add(ip.ToString());
        }
        listen.SelectedIndex=0;controls.Children.Add(listen);
        LabelOf("实机遥测口令　·　仅传给本机桥接进程，不写入文件。请勿输入账号密码。");
        controls.Children.Add(secret);controls.Children.Add(agree);
        var row=new WrapPanel();controls.Children.Add(row);
        row.Children.Add(ButtonOf("启动模拟",()=>Launch(false)));row.Children.Add(ButtonOf("接入游戏",()=>Launch(true)));
        row.Children.Add(ButtonOf("许可与条款",()=>Open(Path.Combine(AppContext.BaseDirectory,"licenses"))));
        row.Children.Add(ButtonOf("证书目录",()=>Open(Home)));
        LabelOf("局域网需选择网卡并在手机上信任本机生成的专用根证书。请先核对证书指纹，勿分享私钥。关闭主窗口即停止服务。");
        controls.Children.Add(status);Content=new ScrollViewer{Content=controls,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
        Directory.CreateDirectory(Home);Closed+=(_,_)=>Stop();
        if(Smoke){
            ShowInTaskbar=false;Opacity=0;
            Loaded+=(_,_)=>Launch(false);
        }
    }
    static void Open(string path)=>Process.Start(new ProcessStartInfo(path){UseShellExecute=true});
    static string Cert(string ip){
        var path=Path.Combine(Home,ip+".pfx");
        var pub=Path.Combine(Home,ip+".cer");
        if(File.Exists(path)&&File.Exists(pub)&&new X509Certificate2(path).NotAfter>DateTime.Now.AddDays(1))return path;
        using var rootKey=RSA.Create(3072);
        var root=new CertificateRequest("CN=FlightPanel private "+ip,rootKey,HashAlgorithmName.SHA256,RSASignaturePadding.Pkcs1);
        root.CertificateExtensions.Add(new X509BasicConstraintsExtension(true,true,0,true));
        root.CertificateExtensions.Add(new X509KeyUsageExtension(X509KeyUsageFlags.KeyCertSign|X509KeyUsageFlags.CrlSign,true));
        using var ca=root.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1),DateTimeOffset.UtcNow.AddDays(180));
        using var key=RSA.Create(2048);
        var req=new CertificateRequest("CN="+ip,key,HashAlgorithmName.SHA256,RSASignaturePadding.Pkcs1);
        var san=new SubjectAlternativeNameBuilder();san.AddIpAddress(IPAddress.Parse(ip));
        req.CertificateExtensions.Add(san.Build());
        req.CertificateExtensions.Add(new X509BasicConstraintsExtension(false,false,0,true));
        req.CertificateExtensions.Add(new X509EnhancedKeyUsageExtension(new OidCollection{new Oid("1.3.6.1.5.5.7.3.1")},false));
        using var leaf=req.Create(ca,DateTimeOffset.UtcNow.AddHours(-1),DateTimeOffset.UtcNow.AddDays(120),RandomNumberGenerator.GetBytes(16));
        using var cert=leaf.CopyWithPrivateKey(key);
        File.WriteAllBytes(path,cert.Export(X509ContentType.Pfx));
        File.WriteAllBytes(pub,ca.Export(X509ContentType.Cert));return path;
    }
    async void Launch(bool live){
        if(live&&agree.IsChecked!=true){status.Text="请先阅读许可目录的 RSI-LICENSE.txt 并确认使用条件。";return;}
        controls.IsEnabled=false;
        try{
            var start=new ProcessStartInfo(Path.Combine(AppContext.BaseDirectory,"FlightPanel.exe"),live?"--live":"--demo"){UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true};
            foreach(var k in new[]{"FP_GAME","FP_LAN","FP_PFX","SC_PASSPHRASE","FP_PFX_PASSWORD","FP_PORT"})start.Environment.Remove(k);
            if(live&&secret.Password.Length>0)start.Environment["SC_PASSPHRASE"]=secret.Password;
            secret.Clear();
            if(listen.SelectedIndex>0){
                var ip=listen.SelectedItem.ToString();
                start.Environment["FP_LAN"]=ip;
                start.Environment["FP_PFX"]=Cert(ip);
                var file=Path.Combine(Home,ip+".cer");
                MessageBox.Show("只将此公钥证书传给自己的设备："+Environment.NewLine+file+Environment.NewLine+"SHA256 "+Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(file))),"局域网证书");
            }
            bridge=Process.Start(start);
            start.Environment.Remove("SC_PASSPHRASE");
            url=await bridge.StandardOutput.ReadLineAsync().WaitAsync(TimeSpan.FromSeconds(20));
            if(url==null||!url.StartsWith("http://127.0.0.1:4876/#host="))throw new Exception("启动失败，请检查 4876 端口及桥接文件。");
            var dock=new DockPanel();var bar=new WrapPanel();DockPanel.SetDock(bar,Dock.Top);dock.Children.Add(bar);
            bar.Children.Add(ButtonOf("打开副屏",()=>Second()));
            var web=new WebView2();dock.Children.Add(web);
            bar.Children.Add(ButtonOf("停止并返回",()=>{foreach(Window w in OwnedWindows.Cast<Window>().ToArray())w.Close();web.Dispose();Stop();Content=new ScrollViewer{Content=controls};controls.IsEnabled=true;}));
            Content=null;
            if(controls.Parent is ScrollViewer old)old.Content=null;
            Content=dock;Width=Math.Min(SystemParameters.WorkArea.Width,1400);Height=Math.Min(SystemParameters.WorkArea.Height,880);Left=(SystemParameters.WorkArea.Width-Width)/2;Top=10;
            await ShowPanel(web);
            if(Smoke){
                for(int i=0;i<80;i++){
                    await Task.Delay(200);
                    if(await web.ExecuteScriptAsync("document.querySelectorAll('.grip:enabled').length")== "2"){
                        web.Dispose();Stop();Application.Current.Shutdown(0);return;
                    }
                }
                Stop();Application.Current.Shutdown(12);
            }
        }catch(Exception ex){Stop();controls.IsEnabled=true;status.Text=ex.Message;if(Smoke){Application.Current.Shutdown(11);return;}MessageBox.Show("无法启动面板。请检查 WebView2 和端口。"+ex.Message);}
    }
    async Task ShowPanel(WebView2 web){
        var env=await CoreWebView2Environment.CreateAsync(null,Path.Combine(Home,"Browser"));
        await web.EnsureCoreWebView2Async(env);web.Source=new Uri(url);
    }
    async void Second(){
        var web=new WebView2();var w=new Window{Owner=this,Content=web,Title="FlightPanel · 副屏",Width=1050,Height=730};
        w.Closed+=(_,_)=>web.Dispose();w.Show();try{await ShowPanel(web);}catch{w.Close();}
    }
    void Stop(){if(bridge!=null&&!bridge.HasExited)bridge.Kill(true);bridge?.Dispose();bridge=null;}
}
