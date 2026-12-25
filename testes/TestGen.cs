using System; using System.Collections.Generic; using System.Diagnostics; using System.IO; using System.Linq;
static class TestGen {
  static void Main(string[] a){
    var w=new StringWriter(); try{
    var sw=Stopwatch.StartNew(); Chart[] dc; short[] pcm=Demo.Render(out dc); w.WriteLine("render "+sw.ElapsedMilliseconds+"ms  "+pcm.Length/2/44100.0+"s");
    double e=0; int cl=0; foreach(short s in pcm){ e+=(double)s*s; if(Math.Abs((int)s)>30500) cl++; } w.WriteLine("rms "+Math.Sqrt(e/pcm.Length).ToString("F0")+" perto do teto "+cl);
    sw.Restart(); Chart[] g=Gen.Make(pcm,null); w.WriteLine("gen "+sw.ElapsedMilliseconds+"ms bpm "+g[0].bpm.ToString("F2"));
    var tr=Demo.hits.Distinct().OrderBy(x=>x).ToList(); var er=new List<double>(); int far=0;
    foreach(var o in Gen.lastOnsets){ double b=tr.OrderBy(x=>Math.Abs(x-o.t)).First(); if(Math.Abs(b-o.t)<.05) er.Add((o.t-b)*1000); else far++; }
    er.Sort(); w.WriteLine("ataques "+Gen.lastOnsets.Count+" longe "+far+" desvio medio "+er.Average().ToString("F2")+"ms mediana "+er[er.Count/2].ToString("F2")+" p5 "+er[er.Count/20].ToString("F1")+" p95 "+er[er.Count*19/20].ToString("F1"));
    int hit=tr.Count(t=>Gen.lastOnsets.Any(o=>Math.Abs(o.t-t)<.05)); w.WriteLine("cobertura "+hit+"/"+tr.Count);
    double beat=60.0/132; var be=g[0].beats.Select(t=>{double p=(t-Demo.T0)/beat; return Math.Abs(p-Math.Round(p))*beat*1000;}).ToList(); w.WriteLine("batidas "+be.Count+" erro medio "+be.Average().ToString("F1")+"ms");
    foreach(var set in new[]{dc,g}){ w.WriteLine(set==dc?"-- demo":"-- gerado"); for(int d=0;d<4;d++){ var n=set[d].notes; double span=n[n.Length-1].t-n[0].t; var L=new int[5]; foreach(var x in n) L[x.lane]++; double mg=9; for(int i=1;i<n.Length;i++) if(n[i].t-n[i-1].t>.001) mg=Math.Min(mg,n[i].t-n[i-1].t);
      w.WriteLine("d"+d+" notas "+n.Length+" ("+(n.Select(x=>x.t).Distinct().Count()/span).ToString("F2")+"/s) longas "+n.Count(x=>x.dur>0)+" acordes "+(n.Length-n.Select(x=>x.t).Distinct().Count())+" especiais "+set[d].phrases+" trilhas "+string.Join(",",L)+" menor intervalo "+(mg*1000).ToString("F0")+"ms"); } }
    using(var f=new BinaryWriter(File.Create("build/demo.wav"))){ int b=pcm.Length*2; f.Write(0x46464952);f.Write(36+b);f.Write(0x45564157);f.Write(0x20746D66);f.Write(16);f.Write((short)1);f.Write((short)2);f.Write(44100);f.Write(176400);f.Write((short)4);f.Write((short)16);f.Write(0x61746164);f.Write(b); byte[] by=new byte[b]; Buffer.BlockCopy(pcm,0,by,0,b); f.Write(by);}
    }catch(Exception x){ w.WriteLine(x); }
    File.WriteAllText("build/testgen.txt",w.ToString());
  } }
