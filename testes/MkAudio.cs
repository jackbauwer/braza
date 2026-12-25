// Codifica a música de demonstração em mp3, m4a e flac com os codificadores do próprio Windows, só para testar a leitura.
using System; using System.IO; using System.Runtime.InteropServices; using System.Linq; using System.Collections.Generic;
static unsafe class MkAudio {
  [DllImport("mfreadwrite",CharSet=CharSet.Unicode)] static extern int MFCreateSinkWriterFromURL(string u,void* bs,void* at,void** w);
  [DllImport("mfplat")] static extern int MFCreateSample(void** s); [DllImport("mfplat")] static extern int MFCreateMemoryBuffer(uint n,void** b);
  [DllImport("mf")] static extern int MFTranscodeGetAudioOutputAvailableTypes(Guid* sub,uint fl,void* cfg,void** coll);
  static void* Vt(void* p,int i){return (*(void***)p)[i];}
  static void K(int hr,string m){ if(hr<0) throw new Exception(m+" 0x"+hr.ToString("X8")); }
  static void G(void* t,string k,string v){Guid a=new Guid(k),b=new Guid(v); K(((delegate* unmanaged[Stdcall]<void*,Guid*,Guid*,int>)Vt(t,24))(t,&a,&b),"g");}
  static void U(void* t,string k,uint v){Guid a=new Guid(k); K(((delegate* unmanaged[Stdcall]<void*,Guid*,uint,int>)Vt(t,21))(t,&a,v),"u");}
  static uint GU(void* t,string k){Guid a=new Guid(k); uint v=0; ((delegate* unmanaged[Stdcall]<void*,Guid*,uint*,int>)Vt(t,7))(t,&a,&v); return v;}
  const string CH="37e48bf5-645e-4c5b-89de-ada9e29b696a",SR="5faeeae7-0290-4c31-9e8a-c534f68d9dba",BA="322de230-9eeb-43bd-ab7a-ff412251541d",AB="1aab75c8-cfef-451c-ab95-ac034b8e1731",BPS="f2deb57f-40fa-4764-aa33-ed4f2d1ff669";
  static void Enc(short[] pcm,string path,string sub){
    void* w=null,ot=null,it=null,co=null; K(MFCreateSinkWriterFromURL(path,null,null,&w),"writer"); Guid s=new Guid(sub);
    K(MFTranscodeGetAudioOutputAvailableTypes(&s,0x3F,null,&co),"tipos"); uint n; ((delegate* unmanaged[Stdcall]<void*,uint*,int>)Vt(co,3))(co,&n); uint best=0;
    for(uint i=0;i<n;i++){ void* t; ((delegate* unmanaged[Stdcall]<void*,uint,void**,int>)Vt(co,4))(co,i,&t); uint b=GU(t,AB); if(GU(t,SR)==44100&&GU(t,CH)==2&&b>=best&&GU(t,"bfbabe79-7434-4d1c-94f0-72a3b9e17188")==0&&(!sub.StartsWith("00001610")||b==24000)&&(GU(t,BPS)==16||GU(t,BPS)==0)){best=b; ot=t;} }
    if(ot==null) throw new Exception("sem codificador"); uint si; K(((delegate* unmanaged[Stdcall]<void*,void*,uint*,int>)Vt(w,3))(w,ot,&si),"add");
    K(W.MFCreateMediaType(&it),"mt"); G(it,"48eba18e-f8c9-4687-bf11-0a74c9f96a8f","73647561-0000-0010-8000-00AA00389B71"); G(it,"f7e34c9a-42e8-4714-b74b-cb29d72c35e5","00000001-0000-0010-8000-00aa00389b71"); U(it,CH,2);U(it,SR,44100);U(it,BPS,16);U(it,BA,4);U(it,AB,176400);
    K(((delegate* unmanaged[Stdcall]<void*,uint,void*,void*,int>)Vt(w,4))(w,si,it,null),"in"); K(((delegate* unmanaged[Stdcall]<void*,int>)Vt(w,5))(w),"begin");
    for(int o=0;o<pcm.Length;){ int c=Math.Min(44100,pcm.Length-o); void* sm,mb; MFCreateSample(&sm); MFCreateMemoryBuffer((uint)c*2,&mb); byte* p; ((delegate* unmanaged[Stdcall]<void*,byte**,uint*,uint*,int>)Vt(mb,3))(mb,&p,null,null); Marshal.Copy(pcm,o,(IntPtr)p,c); ((delegate* unmanaged[Stdcall]<void*,int>)Vt(mb,4))(mb); ((delegate* unmanaged[Stdcall]<void*,uint,int>)Vt(mb,6))(mb,(uint)c*2);
      ((delegate* unmanaged[Stdcall]<void*,void*,int>)Vt(sm,42))(sm,mb); ((delegate* unmanaged[Stdcall]<void*,long,int>)Vt(sm,36))(sm,(long)(o/2)*10000000/44100); ((delegate* unmanaged[Stdcall]<void*,long,int>)Vt(sm,38))(sm,(long)(c/2)*10000000/44100);
      K(((delegate* unmanaged[Stdcall]<void*,uint,void*,int>)Vt(w,6))(w,si,sm),"write"); ((delegate* unmanaged[Stdcall]<void*,uint>)Vt(mb,2))(mb); ((delegate* unmanaged[Stdcall]<void*,uint>)Vt(sm,2))(sm); o+=c; }
    K(((delegate* unmanaged[Stdcall]<void*,int>)Vt(w,11))(w),"fim"); ((delegate* unmanaged[Stdcall]<void*,uint>)Vt(w,2))(w);
  }
  static void Wav(string p,short[] pcm,int rate){ using(var f=new BinaryWriter(File.Create(p))){ int b=pcm.Length*2; f.Write(0x46464952);f.Write(36+b);f.Write(0x45564157);f.Write(0x20746D66);f.Write(16);f.Write((short)1);f.Write((short)2);f.Write(rate);f.Write(rate*4);f.Write((short)4);f.Write((short)16);f.Write(0x61746164);f.Write(b); byte[] by=new byte[b]; Buffer.BlockCopy(pcm,0,by,0,b); f.Write(by);} }
  static void Main(){
    var o=new StringWriter(); W.CoInitializeEx(IntPtr.Zero,0); W.MFStartup(0x20070,0); string d="build/musicas_teste/"; Directory.CreateDirectory(d); Chart[] dc; short[] pcm=Demo.Render(out dc);
    var tr=Demo.hits.Distinct().OrderBy(x=>x).ToArray();
    short[] p48=new short[(int)(pcm.Length/2*48000L/44100)*2]; for(int i=0;i<p48.Length/2;i++){ double q=i*44100.0/48000; int k=Math.Min((int)q,pcm.Length/2-2); double f=q-k; for(int c=0;c<2;c++) p48[i*2+c]=(short)(pcm[k*2+c]*(1-f)+pcm[k*2+2+c]*f);}
    var T=new List<string[]>{ new[]{"Coração à Noite.mp3","00000055-0000-0010-8000-00aa00389b71"}, new[]{"Fogão e Chão.m4a","00001610-0000-0010-8000-00aa00389b71"}, new[]{"夜の火花.flac","0000F1AC-0000-0010-8000-00aa00389b71"}, new[]{"Ação 48 kHz.wav",null} };
    foreach(var t in T){ try{ string p=d+t[0]; if(t[1]==null) Wav(p,p48,48000); else Enc(pcm,Path.GetFullPath(p),t[1]);
        double t0=W.Now(); short[] r=Decode.File(Path.GetFullPath(p),null); double td=W.Now()-t0; t0=W.Now(); Chart[] g=Gen.Make(r,null); double tg=W.Now()-t0; double s=0; int n=0; foreach(var x in Gen.lastOnsets){ double b=tr.OrderBy(q=>Math.Abs(q-x.t)).First()-x.t; if(Math.Abs(b)<.08){s-=b;n++;} }
        o.WriteLine(t[0]+": "+(r.Length/2/44100.0).ToString("F2")+"s, leitura "+(td*1000).ToString("F0")+"ms, mapa "+(tg*1000).ToString("F0")+"ms, notas "+string.Join("/",g.Select(c=>c.notes.Length))+", desvio "+(s/n*1000).ToString("F1")+"ms em "+n+" ataques, bpm "+g[0].bpm.ToString("F1")); }catch(Exception e){ o.WriteLine(t[0]+": FALHOU "+e.Message);} }
    File.WriteAllBytes(d+"defeituoso.mp3",new byte[]{1,2,3,4,5}); try{ Decode.File(Path.GetFullPath(d+"defeituoso.mp3"),null); o.WriteLine("defeituoso: aceitou?!"); }catch(Exception e){ o.WriteLine("defeituoso: recusado: "+e.Message); }
    File.WriteAllText("build/mkaudio.txt",o.ToString());
  } }
