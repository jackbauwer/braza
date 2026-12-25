// Testa só o player: janela fora da tela, mudo. Grava estados, relógio e comportamento de pausa/busca.
using System; using System.IO; using System.Threading;
static class Game { public static StringWriter o=new StringWriter(); public static void Log(string s){ lock(o) o.WriteLine("LOG "+s); } }
static class TestYt {
  static void Main(string[] a){ double t0=W.Now(); var o=Game.o; Action<string> P=s=>{ lock(o) o.WriteLine((W.Now()-t0).ToString("F2")+"s "+s); };
    IntPtr fg=W.GetForegroundWindow(); Yt.Start("build/webview_teste",true); Yt.Place(0,0,640,360,true); Yt.Load(a[0],0); Yt.Volume(0); Yt.Play();
    int last=-99; double end=t0+double.Parse(a[1]); bool paused=false, resumed=false, seeked=false, info=false; double playAt=0; double mx=0,sum=0; int n=0, seen=0;
    while(W.Now()<end&&Yt.Fail==null&&Yt.Err==0){ Thread.Sleep(5); int s=Yt.State; double t; bool ok=Yt.Time(out t);
      if(s!=last){ P("estado "+s+" t="+t.ToString("F3")); last=s; } if(ok&&playAt==0){ playAt=W.Now(); P("relogio andando"); }
      if(!info&&Yt.Duration>0){ info=true; P("titulo '"+Yt.Title+"' duracao "+Yt.Duration); }
      if(ok&&Yt.samples!=seen&&W.Now()-playAt>2){ seen=Yt.samples; double e=Math.Abs(Yt.lastSampleErr)*1000; sum+=e; n++; if(e>mx) mx=e; }
      if(playAt>0){ double q=W.Now()-playAt; if(!paused&&q>8){ paused=true; Yt.Pause(); P("pausa"); } if(!resumed&&q>10){ resumed=true; Yt.Play(); P("retoma"); } if(!seeked&&q>14){ seeked=true; Yt.Seek(60); P("busca 60"); } } }
    P("fim: falha="+Yt.Fail+" erro="+Yt.Err+" amostras="+n+" tremor medio="+(n>0?sum/n:0).ToString("F2")+"ms max="+mx.ToString("F2")+"ms foco preservado="+(W.GetForegroundWindow()!=Yt.Hwnd));
    Yt.Close(); File.WriteAllText("build/yt.txt",o.ToString()); } }
