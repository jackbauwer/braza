// Player oficial do YouTube (IFrame API) em um WebView2, numa janela e numa thread próprias:
// o desenho da pista nunca espera por ele. Fala direto com o runtime do WebView2 que já vem no Windows.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Security;
using System.Text;
using System.Threading;

[ComVisible(true), Guid("4e8a3389-c9d8-4bd2-b6b5-124fee6cc14d"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
public interface IEnvDone { [PreserveSig] int Invoke(int hr, IntPtr env); }
[ComVisible(true), Guid("6c4819f3-c9b7-4260-8127-c9f5bde7f68c"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
public interface ICtlDone { [PreserveSig] int Invoke(int hr, IntPtr ctl); }
[ComVisible(true), Guid("57213f19-00e6-49fa-8e07-898ea01ecbd2"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
public interface IWebMsg { [PreserveSig] int Invoke(IntPtr sender, IntPtr args); }
[ComVisible(true), Guid("2fde08a8-1e9a-4766-8c05-95a9ceb9d1c5"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
public interface IEnvOpt
{
    [PreserveSig] int GetArgs(out IntPtr s); [PreserveSig] int PutArgs(IntPtr s);
    [PreserveSig] int GetLang(out IntPtr s); [PreserveSig] int PutLang(IntPtr s);
    [PreserveSig] int GetVer(out IntPtr s); [PreserveSig] int PutVer(IntPtr s);
    [PreserveSig] int GetSso(out int b); [PreserveSig] int PutSso(int b);
}
[ComVisible(true), ClassInterface(ClassInterfaceType.None)] public class EnvDone : IEnvDone { public int Invoke(int hr, IntPtr e) { return Yt.OnEnv(hr, e); } }
[ComVisible(true), ClassInterface(ClassInterfaceType.None)] public class CtlDone : ICtlDone { public int Invoke(int hr, IntPtr c) { return Yt.OnCtl(hr, c); } }
[ComVisible(true), ClassInterface(ClassInterfaceType.None)] public class WebMsg : IWebMsg { public int Invoke(IntPtr s, IntPtr a) { return Yt.OnMsg(a); } }
[ComVisible(true), ClassInterface(ClassInterfaceType.None)]
public class EnvOpt : IEnvOpt
{
    public int GetArgs(out IntPtr s) { s = Marshal.StringToCoTaskMemUni("--autoplay-policy=no-user-gesture-required --disable-features=CalculateNativeWinOcclusion --disable-background-timer-throttling --disable-backgrounding-occluded-windows --disable-renderer-backgrounding"); return 0; }
    public int PutArgs(IntPtr s) { return 0; }
    public int GetLang(out IntPtr s) { s = Marshal.StringToCoTaskMemUni("pt-BR"); return 0; }
    public int PutLang(IntPtr s) { return 0; }
    public int GetVer(out IntPtr s) { s = Marshal.StringToCoTaskMemUni("100.0.1185.36"); return 0; }
    public int PutVer(IntPtr s) { return 0; }
    public int GetSso(out int b) { b = 0; return 0; }
    public int PutSso(int b) { return 0; }
}

[SuppressUnmanagedCodeSecurity]
public static unsafe class Yt
{
    [DllImport("user32")] static extern int GetMessageW(W.MSG* m, IntPtr h, uint a, uint b);
    [DllImport("user32")] static extern int PostMessageW(IntPtr h, uint m, IntPtr w, IntPtr l);
    [DllImport("kernel32", CharSet = CharSet.Unicode)] static extern IntPtr LoadLibraryW(string s);
    [DllImport("kernel32", CharSet = CharSet.Ansi)] static extern IntPtr GetProcAddress(IntPtr h, string n);

    // ---------- estado visto pelo jogo ----------
    static readonly object lk = new object();
    static volatile bool ready_; static volatile string fail; static volatile int err; static volatile int st = -9; static volatile string title_ = ""; static double dur;
    public static bool Ready { get { return fake || ready_; } }          // página e API carregadas
    public static string Fail { get { return fail; } }            // o player não pôde ser criado
    public static int Err { get { return err; } }                 // código de erro do YouTube
    public static int State { get { return fake ? fakeOn ? 1 : 2 : st; } }                // 1 tocando, 2 pausado, 3 carregando, 0 fim, -1 não iniciado, 5 pronto
    public static string Title { get { return title_; } }
    public static double Duration { get { if (fake) return fakeDur; lock (lk) return dur; } }
    public static IntPtr Hwnd { get { return hwnd; } }
    static IntPtr hwnd; static Thread th; static string dataDir; static bool hidden;

    // relógio: pares (instante do jogo, tempo do vídeo); a mediana filtra o tremor das leituras
    const int NS = 31; static readonly double[] off = new double[NS], tmp = new double[NS]; static int nOff, iOff; static double perfOff = 1e18, lastRaw, lastRawAt, movedAt; static double med;
    public static int samples; public static double lastSampleErr; static double lastOff, tickSum; static int tickN; public static double TickMax;
    /// última leitura crua: tempo do vídeo menos relógio do jogo
    public static double LastOff { get { lock (lk) return lastOff; } }
    public static double TickAvg { get { return tickN > 0 ? tickSum / tickN : 0; } }
    static double vel_ = 1, fakeVel = 1;
    /// velocidade que a página confirma; o pedido pode demorar um instante ou ser recusado
    public static double Vel { get { if (fake) return fakeVel; lock (lk) return vel_; } }
    static void Sample(int state, double t, double perf, double vel)
    {
        double now = W.Now();
        lock (lk)
        {
            perfOff = Math.Min(perfOff + 1e-6, now - perf);       // relógio da página -> relógio do jogo (menor atraso visto)
            double q = perf + perfOff; if (state == 1 && st == 1) { double g = now - lastRawAt; tickSum += g; tickN++; if (g > TickMax) TickMax = g; } if (st != state || Math.Abs(vel - vel_) > 1e-3) { nOff = iOff = 0; vel_ = vel; }
            st = state; if (Math.Abs(t - lastRaw) > 1e-4) movedAt = now;
            if (state == 1)
            {
                double o = t - q * vel_; if (nOff > 0 && Math.Abs(o - med) > .25) nOff = iOff = 0;   // salto: busca ou anúncio
                off[iOff] = o; iOff = (iOff + 1) % NS; if (nOff < NS) nOff++; Array.Copy(off, tmp, nOff); Array.Sort(tmp, 0, nOff); med = nOff % 2 == 1 ? tmp[nOff / 2] : (tmp[nOff / 2 - 1] + tmp[nOff / 2]) / 2;
                lastOff = o; lastSampleErr = o - med; samples++;
            }
            lastRaw = t; lastRawAt = now;
        }
    }
    /// tempo do vídeo agora; falso se ele não estiver andando
    public static bool Time(out double t)
    { if (fake) { t = fakeT; return fakeOn; }
        lock (lk) { double now = W.Now(); bool ok = st == 1 && nOff >= 3 && now - lastRawAt < 1.0 && now - movedAt < .4; t = ok ? now * vel_ + med : lastRaw; return ok; }
    }

    // ---------- comandos ----------
    static readonly Queue<string> q_ = new Queue<string>(); static int px = -6000, py, pw = 640, ph = 360; static bool show;
    static void Cmd(string s) { lock (lk) q_.Enqueue(s); if (hwnd != IntPtr.Zero) PostMessageW(hwnd, 0x8001, IntPtr.Zero, IntPtr.Zero); }
    static string F(double v) { return v.ToString("F3", CultureInfo.InvariantCulture); }
    public static void Load(string id, double at) { Quer = false; if (fake) { fakeT = at; fakeOn = false; return; } lock (lk) { st = -9; err = 0; nOff = iOff = 0; dur = 0; title_ = ""; lastRaw = at; } Cmd("load|" + id + "|" + F(at)); }
    /// o jogo quer o vídeo tocando agora
    public static bool Quer; public static void Play() { Quer = true; if (fake) { fakeOn = true; return; } Cmd("play"); }
    public static void Pause() { Quer = false; if (fake) { fakeOn = false; return; } Cmd("pause"); }
    public static void Seek(double t) { if (fake) { fakeT = Math.Max(0, t); return; } lock (lk) { nOff = iOff = 0; lastRaw = t; } Cmd("seek|" + F(Math.Max(0, t))); }
    public static void Rate(double r) { if (fake) { fakeVel = r; return; } Cmd("vel|" + F(r)); }
    public static void Stop() { Quer = false; if (fake) return; Cmd("stop"); }
    public static void Volume(float v) { if (fake) return; Cmd("vol|" + (tap ? 100 : (int)Math.Round(v * 100))); }

    // ---------- medida do som (só em teste, com --ouvir): a página manda a energia por faixa de frequência, nunca o áudio ----------
    public static bool tap; static readonly List<string> tapBuf = new List<string>();
    public static string[] TapDrain() { lock (tapBuf) { string[] o = tapBuf.ToArray(); tapBuf.Clear(); return o; } }
    // Roda dentro do quadro do YouTube. O som do vídeo passa só pelo medidor, com ganho zero na saída: nada toca no fone.
    const string TapJs = @"(function(){
if(top===self)return;
if(!/(^|\.)youtube(-nocookie)?\.com$/.test(location.hostname))return;
var say=function(s){try{parent.postMessage('brasa:'+s,'*')}catch(e){}};
var done=false;
function hook(v){
 if(done)return;done=true;
 try{
  var ctx=new (window.AudioContext||window.webkitAudioContext)();
  var src=ctx.createMediaElementSource(v);
  var BL=2048,N=1024,H=256,NB=24;
  var sp=ctx.createScriptProcessor(BL,2,1);
  var g=ctx.createGain();g.gain.value=0;
  src.connect(sp);sp.connect(g);g.connect(ctx.destination);
  var sr=ctx.sampleRate,i,b;
  var win=new Float32Array(N),cs=new Float32Array(N/2),sn=new Float32Array(N/2),rev=new Uint16Array(N);
  for(i=0;i<N;i++)win[i]=.5-.5*Math.cos(2*Math.PI*i/N);
  for(i=0;i<N/2;i++){cs[i]=Math.cos(2*Math.PI*i/N);sn[i]=Math.sin(2*Math.PI*i/N)}
  for(i=0;i<N;i++){var r=0,x=i;for(b=0;b<10;b++){r=r<<1|x&1;x>>=1}rev[i]=r}
  var lo=new Int32Array(NB),hi=new Int32Array(NB);
  for(b=0;b<NB;b++){var f0=50*Math.pow(240,b/NB),f1=50*Math.pow(240,(b+1)/NB);lo[b]=Math.max(b>0?hi[b-1]:1,Math.round(f0*N/sr));hi[b]=Math.max(lo[b]+1,Math.round(f1*N/sr))}
  var ring=new Float32Array(N),rp=0,re=new Float32Array(N),im=new Float32Array(N),pos=0,out=[],nb=0,ply=null;
  sp.onaudioprocess=function(e){
   var ct=v.currentTime,L=e.inputBuffer.getChannelData(0),R=e.inputBuffer.numberOfChannels>1?e.inputBuffer.getChannelData(1):L;
   var bytes=new Uint8Array((BL/H)*NB),k=0,j;
   for(var h=0;h<BL;h+=H){
    for(j=0;j<H;j++){ring[rp]=(L[h+j]+R[h+j])*.5;rp=(rp+1)&(N-1)}
    for(j=0;j<N;j++){var q=rev[j];re[q]=ring[(rp+j)&(N-1)]*win[j];im[q]=0}
    for(var s=1;s<N;s<<=1){var st=N/(s<<1);for(var a=0;a<N;a+=s<<1)for(var m=0;m<s;m++){var c=cs[m*st],d=-sn[m*st],u=a+m,w=u+s,tr=re[w]*c-im[w]*d,ti=re[w]*d+im[w]*c;re[w]=re[u]-tr;im[w]=im[u]-ti;re[u]+=tr;im[u]+=ti}}
    for(var bb=0;bb<NB;bb++){var E=0;for(var z=lo[bb];z<hi[bb]&&z<N/2;z++)E+=re[z]*re[z]+im[z]*im[z];var db=10*Math.log10(E+1e-12);bytes[k++]=Math.max(0,Math.min(255,Math.round((db+50)*255/110)))}
   }
   var str='';for(j=0;j<bytes.length;j++)str+=String.fromCharCode(bytes[j]);
   if(!ply)ply=document.querySelector('.html5-video-player');
   var ad=ply&&ply.classList.contains('ad-showing')?1:0;
   out.push(pos+','+ct.toFixed(5)+','+(v.paused?1:0)+','+v.playbackRate+','+ad+','+e.playbackTime.toFixed(5)+','+ctx.currentTime.toFixed(5)+','+btoa(str));
   pos+=BL;
   if(++nb%6==0){say('k|'+out.join(';'));out=[]}
  };
  if(ctx.state!=='running')ctx.resume();
  say('ok|'+sr+'|'+ctx.state+'|'+N+'|'+H+'|'+NB+'|'+BL);
 }catch(err){say('err|'+err)}
}
var iv=setInterval(function(){var v=document.querySelector('video');if(v){clearInterval(iv);hook(v)}},100);
})();";
    const string TapRelay = "addEventListener('message',e=>{if(typeof e.data==='string'&&e.data.startsWith('brasa:'))post('a|'+e.data.slice(6))});";
    public static void Place(int x, int y, int w, int h, bool vis) { lock (lk) { px = x; py = y; pw = w; ph = h; show = vis; } if (hwnd != IntPtr.Zero) PostMessageW(hwnd, 0x8002, IntPtr.Zero, IntPtr.Zero); }

    public static void Start(string dir, bool hide)
    { if (fake) return;
        if (th != null) return; dataDir = Path.GetFullPath(dir); hidden = hide;
        th = new Thread(() => { try { Run(); } catch (Exception e) { fail = e.Message; Game.Log("player: " + e); } }); th.IsBackground = true; th.SetApartmentState(ApartmentState.STA); th.Start();
    }
    public static void Close() { if (th == null || hwnd == IntPtr.Zero) return; PostMessageW(hwnd, 0x8003, IntPtr.Zero, IntPtr.Zero); th.Join(3000); }

    // ---------- thread do player ----------
    static void* Vt(IntPtr p, int i) { return (*(void***)p)[i]; }
    static IntPtr env, ctl, web; static W.WndProcD proc; static EnvDone hEnv; static CtlDone hCtl; static WebMsg hMsg; static EnvOpt opt; static IntPtr cEnv, cCtl, cMsg, cOpt;

    static IntPtr WndProc(IntPtr h, uint m, IntPtr w, IntPtr l)
    {
        switch (m)
        {
            case 0x8001: Pump(); return IntPtr.Zero;
            case 0x8002: Apply(); return IntPtr.Zero;
            case 0x8003: if (ctl != IntPtr.Zero) ((delegate* unmanaged[Stdcall]<IntPtr, int>)Vt(ctl, 24))(ctl); PostThreadQuit(); return IntPtr.Zero;
            case 0x21: return (IntPtr)3;    // WM_MOUSEACTIVATE: clicar no vídeo não tira o jogo do primeiro plano
            case 0x10: return IntPtr.Zero;
        }
        return W.DefWindowProcW(h, m, w, l);
    }
    [DllImport("user32")] static extern void PostQuitMessage(int c);
    static void PostThreadQuit() { PostQuitMessage(0); }

    // vídeo de mentira para simular partidas inteiras em segundos
    public static bool fake, fakeOn; public static double fakeDur = 269.521, fakeT, fakeRate = 1; public static void FakeStep(double d) { if (fakeOn) fakeT += d * fakeRate * fakeVel; }
    public static bool testNoRuntime;
    static string RuntimeDll()
    {
        if (testNoRuntime) return null;
        foreach (string k in new[] { @"HKEY_LOCAL_MACHINE\SOFTWARE\WOW6432Node\Microsoft\EdgeUpdate\ClientState\{F3017226-FE2A-4295-8BDF-00C3A9A7E4C5}", @"HKEY_CURRENT_USER\SOFTWARE\Microsoft\EdgeUpdate\ClientState\{F3017226-FE2A-4295-8BDF-00C3A9A7E4C5}" })
        {
            string d = Microsoft.Win32.Registry.GetValue(k, "EBWebView", null) as string; if (string.IsNullOrEmpty(d)) continue;
            string f = Path.Combine(d, @"EBWebView\x64\EmbeddedBrowserWebView.dll"); if (File.Exists(f)) return f;
        }
        return null;
    }

    static void Run()
    {
        W.CoInitializeEx(IntPtr.Zero, 2);
        string dll = RuntimeDll(); if (dll == null) throw new Exception("O WebView2 não está instalado no Windows");
        IntPtr mod = LoadLibraryW(dll); if (mod == IntPtr.Zero) throw new Exception("Não consegui carregar o WebView2");
        var create = (delegate* unmanaged[Stdcall]<byte, int, char*, IntPtr, IntPtr, int>)GetProcAddress(mod, "CreateWebViewEnvironmentWithOptionsInternal"); if (create == null) throw new Exception("Versão do WebView2 não reconhecida");
        Serve();
        proc = WndProc; W.WNDCLASSEX c = new W.WNDCLASSEX(); c.cbSize = Marshal.SizeOf(typeof(W.WNDCLASSEX)); c.lpfnWndProc = Marshal.GetFunctionPointerForDelegate(proc); c.hInstance = W.GetModuleHandleW(IntPtr.Zero); c.hCursor = W.LoadCursorW(IntPtr.Zero, (IntPtr)32512); c.lpszClassName = "BrasaVideo"; W.RegisterClassExW(ref c);
        // TOOLWINDOW: fora da barra de tarefas; NOACTIVATE: nunca toma o foco
        IntPtr h = W.CreateWindowExW(0x08000080u | (hidden ? 0u : 8u), "BrasaVideo", "BRASA vídeo", 0x80000000, -6000, 0, 640, 360, IntPtr.Zero, IntPtr.Zero, c.hInstance, IntPtr.Zero); if (h == IntPtr.Zero) throw new Exception("Janela do vídeo");
        hwnd = h;
        hEnv = new EnvDone(); hCtl = new CtlDone(); hMsg = new WebMsg(); opt = new EnvOpt();
        cEnv = Marshal.GetComInterfaceForObject(hEnv, typeof(IEnvDone)); cCtl = Marshal.GetComInterfaceForObject(hCtl, typeof(ICtlDone)); cMsg = Marshal.GetComInterfaceForObject(hMsg, typeof(IWebMsg)); cOpt = Marshal.GetComInterfaceForObject(opt, typeof(IEnvOpt));
        Directory.CreateDirectory(dataDir); int hr; fixed (char* p = dataDir) hr = create(1, 0, p, cOpt, cEnv); if (hr < 0) throw new Exception("WebView2 não iniciou (0x" + hr.ToString("X8") + ")");
        W.MSG m; while (GetMessageW(&m, IntPtr.Zero, 0, 0) > 0) { W.TranslateMessage(&m); W.DispatchMessageW(&m); }
        W.DestroyWindow(h); hwnd = IntPtr.Zero;
    }
    static int Bad(string s, int hr) { fail = s + " (0x" + hr.ToString("X8") + ")"; Game.Log(fail); return 0; }
    internal static int OnEnv(int hr, IntPtr e)
    {
        if (hr < 0 || e == IntPtr.Zero) return Bad("WebView2 não iniciou", hr); env = e; Marshal.AddRef(e);
        hr = ((delegate* unmanaged[Stdcall]<IntPtr, IntPtr, IntPtr, int>)Vt(e, 3))(e, hwnd, cCtl); if (hr < 0) Bad("WebView2 não abriu", hr); return 0;
    }
    internal static int OnCtl(int hr, IntPtr c)
    {
        if (hr < 0 || c == IntPtr.Zero) return Bad("WebView2 não abriu", hr); ctl = c; Marshal.AddRef(c);
        IntPtr v; ((delegate* unmanaged[Stdcall]<IntPtr, IntPtr*, int>)Vt(c, 25))(c, &v); web = v; Apply();
        long tok; ((delegate* unmanaged[Stdcall]<IntPtr, IntPtr, long*, int>)Vt(v, 34))(v, cMsg, &tok);
        if (tap) fixed (char* js = TapJs) { int h2 = ((delegate* unmanaged[Stdcall]<IntPtr, char*, IntPtr, int>)Vt(v, 27))(v, js, IntPtr.Zero); if (h2 < 0) Bad("Medidor de som", h2); }
        fixed (char* u = "http://localhost:" + port + "/") hr = ((delegate* unmanaged[Stdcall]<IntPtr, char*, int>)Vt(v, 5))(v, u); if (hr < 0) Bad("Página do player", hr); return 0;
    }
    static void Apply()
    {
        int x, y, w, h; bool s; lock (lk) { x = px; y = py; w = pw; h = ph; s = show; }
        if (hidden) { x = -6000; y = 0; }
        W.SetWindowPos(hwnd, hidden ? IntPtr.Zero : (IntPtr)(-1), x, y, w, h, 0x10u | (hidden ? 4u : 0u)); W.ShowWindow(hwnd, s ? 4 : 0);
        if (ctl == IntPtr.Zero) return; W.RECT r; r.l = r.t = 0; r.r = w; r.b = h;
        ((delegate* unmanaged[Stdcall]<IntPtr, W.RECT, int>)Vt(ctl, 6))(ctl, r); ((delegate* unmanaged[Stdcall]<IntPtr, int, int>)Vt(ctl, 4))(ctl, s ? 1 : 0); ((delegate* unmanaged[Stdcall]<IntPtr, int>)Vt(ctl, 23))(ctl);
    }
    static void Pump()
    {
        if (!ready_ || web == IntPtr.Zero) return;
        while (true) { string s; lock (lk) { if (q_.Count == 0) return; s = q_.Dequeue(); } fixed (char* p = s) ((delegate* unmanaged[Stdcall]<IntPtr, char*, int>)Vt(web, 33))(web, p); }
    }
    internal static int OnMsg(IntPtr a)
    {
        try
        {
            IntPtr p = IntPtr.Zero; if (((delegate* unmanaged[Stdcall]<IntPtr, IntPtr*, int>)Vt(a, 5))(a, &p) < 0 || p == IntPtr.Zero) return 0; string s = Marshal.PtrToStringUni(p); Marshal.FreeCoTaskMem(p);
            string[] f = s.Split(new[] { '|' }, 5); CultureInfo I = CultureInfo.InvariantCulture;
            switch (f[0])
            {
                case "r": ready_ = true; Pump(); break;
                case "t": Sample(int.Parse(f[1], I), double.Parse(f[2], I), double.Parse(f[3], I), f.Length > 4 ? double.Parse(f[4], I) : 1); break;
                case "i": lock (lk) dur = double.Parse(f[1], I); title_ = f.Length > 2 ? s.Substring(f[0].Length + f[1].Length + 2) : ""; break;
                case "e": err = int.Parse(f[1], I); Game.Log("YouTube: erro " + err); break;
                case "x": fail = "Sem acesso ao YouTube. Confira a internet."; break;
                case "a": lock (tapBuf) tapBuf.Add(s.Substring(2)); break;
            }
        }
        catch (Exception e) { Game.Log("mensagem do player: " + e.Message); }
        return 0;
    }

    // ---------- página local ----------
    // O endereço http://localhost faz o navegador enviar o cabeçalho Referer que o YouTube exige.
    static int port;
    static void Serve()
    {
        TcpListener l; try { l = new TcpListener(IPAddress.Loopback, 47813); l.Start(); } catch (SocketException) { l = new TcpListener(IPAddress.Loopback, 0); l.Start(); }
        port = ((IPEndPoint)l.LocalEndpoint).Port; byte[] body = Encoding.UTF8.GetBytes(tap ? Html.Replace("</script></body>", TapRelay + "</script></body>") : Html);
        Thread t = new Thread(() =>
        {
            byte[] b = new byte[8192];
            while (true) try
                {
                    using (TcpClient c = l.AcceptTcpClient())
                    {
                        c.ReceiveTimeout = c.SendTimeout = 2000; NetworkStream s = c.GetStream(); int n = 0, k; while (n < b.Length && (k = s.Read(b, n, b.Length - n)) > 0) { n += k; if (Encoding.ASCII.GetString(b, 0, n).Contains("\r\n\r\n")) break; }
                        bool ok = Encoding.ASCII.GetString(b, 0, n).StartsWith("GET / "); byte[] d = ok ? body : new byte[0];
                        byte[] hd = Encoding.ASCII.GetBytes("HTTP/1.1 " + (ok ? "200 OK" : "404 Not Found") + "\r\nContent-Type: text/html; charset=utf-8\r\nReferrer-Policy: strict-origin-when-cross-origin\r\nCache-Control: no-store\r\nContent-Length: " + d.Length + "\r\nConnection: close\r\n\r\n");
                        s.Write(hd, 0, hd.Length); s.Write(d, 0, d.Length);
                    }
                }
                catch (IOException) { } catch (SocketException) { }
        }); t.IsBackground = true; t.Start();
    }
    const string Html = @"<!DOCTYPE html><html lang='pt-BR'><head><meta charset='utf-8'><title>BRASA</title><style>html,body{margin:0;height:100%;background:#000;overflow:hidden}#p{width:100%;height:100%;border:0}</style></head><body><div id='p'></div><script>
const post=s=>chrome.webview.postMessage(s);let P=null,ok=false,last=null,info='';
function onYouTubeIframeAPIReady(){post('r')}
const tag=document.createElement('script');tag.src='https://www.youtube.com/iframe_api';tag.onerror=()=>post('x');document.head.appendChild(tag);
function tick(){if(!ok)return;const t=P.getCurrentTime()||0,s=P.getPlayerState();if(typeof s!=='number')return;post('t|'+s+'|'+t.toFixed(5)+'|'+(performance.now()/1000).toFixed(6)+'|'+(P.getPlaybackRate?P.getPlaybackRate()||1:1));
 const d=P.getDuration()||0;if(d>0){const v=P.getVideoData?P.getVideoData():{};const i='i|'+d+'|'+((v&&v.title)||'');if(i!==info){info=i;post(i)}}}
setInterval(tick,40);
function run(s){const a=s.split('|');switch(a[0]){
 case'load':info='';if(!P){P=new YT.Player('p',{width:'100%',height:'100%',videoId:a[1],playerVars:{autoplay:0,playsinline:1,rel:0,disablekb:1,origin:location.origin,start:Math.floor(+a[2])},events:{onReady:()=>{ok=true;const w=wait;wait=[];w.forEach(run)},onStateChange:e=>{tick();if(e.data===5&&want)P.playVideo()},onError:e=>post('e|'+e.data)}})}else if(ok){want=false;P.setPlaybackRate(1);P.cueVideoById(a[1],+a[2])}else wait.push(s);break;
 default:if(!ok){wait.push(s);return}
 if(a[0]=='play'){want=true;P.playVideo()}else if(a[0]=='pause'){want=false;P.pauseVideo()}else if(a[0]=='seek')P.seekTo(+a[1],true);else if(a[0]=='vel')P.setPlaybackRate(+a[1]);else if(a[0]=='stop'){want=false;P.stopVideo()}else if(a[0]=='vol'){if(+a[1]<=0)P.mute();else{P.unMute();P.setVolume(+a[1])}}}}
let wait=[],want=false;chrome.webview.addEventListener('message',e=>run(e.data));
</script></body></html>";
}
