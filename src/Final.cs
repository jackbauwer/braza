// Final livre (nota por nota), ponto destoante no meio da música e propostas de correção. Continua o assistente de Alinhar.cs.
using System;
using System.Collections.Generic;
using System.IO;

static unsafe partial class Game
{
    // ---------- relógio que aceita velocidade menor ----------
    static double AlNow { get { return clock - offF / 1000 * Yt.Vel; } }     // o atraso do fone é em tempo real: com o vídeo lento, vale menos tempo de vídeo
    public static double velErr; public static int velN; static double velSoma;
    static bool StepVel()
    {
        double v, r = Yt.Vel; bool ok = Yt.Time(out v); if (!ok) { if (!frozen) { frozen = true; frozenAt = T; } AlInsiste(); return false; }
        if (frozen) { frozen = false; runAt = T; if (Math.Abs(v - clock) > .05) clock = v; } clock += dt * r; double e = v - clock; if (Math.Abs(e) > .25) { clock = v; jumps++; } else clock += e * Math.Min(1, dt * 4);
        if (T - runAt > 1) { velN++; velSoma += Math.Abs(e); velErr = Math.Max(velErr, Math.Abs(e)); } return true;
    }

    // ---------- parte firme e quebras ----------
    static double[] alNq, alBq; static readonly List<double[]> alBr = new List<double[]>(); static List<double[]> alFim = new List<double[]>(); static double alFimD;     // quebra: {nota em que muda, nota anterior, quanto}
    static double[] Firmes(double[] q) { return Array.FindAll(q, x => x < mapA.livre); }
    static double Sq(double s) { double d = 0; foreach (double[] b in alBr) if (s >= b[0]) d += b[2]; return s + d; }
    static double SqInv(double x) { double c = 0; foreach (double[] b in alBr) { if (x >= b[0] + c + b[2] - 1e-6) c += b[2]; else if (x > b[1] + c + 1e-6) return double.NaN; else break; } return x - c; }
    static void AlQuebra() { alBr.Sort((x, y) => x[0].CompareTo(y[0])); alNq = Array.ConvertAll(alN, Sq); alBq = Array.ConvertAll(alB, Sq); }
    static double AlVid(double s) { double x = Sq(s), v = x + Casa.Em(alCv, x); for (int i = 0; i < 4; i++) v = x + Casa.Em(alCv, v); return v; }
    /// a curva vira pontos do mapa. Uma quebra ganha um ponto de cada lado, e o fim do trecho firme também: nada do que vem depois puxa o que veio antes.
    static void AlPts()
    {
        List<double[]> o = new List<double[]>(); foreach (double[] p in alCv) { double s = SqInv(p[0] - p[1]); if (!double.IsNaN(s) && s < mapA.livre) o.Add(new[] { s, p[0] }); } foreach (double[] b in alBr) { o.Add(new[] { b[1], AlVid(b[1]) }); o.Add(new[] { b[0], AlVid(b[0]) }); }
        if (!double.IsInfinity(mapA.livre)) { double sp = alN[alN.Length - 1], v = AlVid(sp), d = v - alFimD; o.RemoveAll(p => p[0] > sp); o.Add(new[] { sp, v }); foreach (double[] p in alFim) { double q = p[1] + (Math.Abs(d) < .15 && mapA.livreSalvo ? 0 : d); if (q > v + .04) o.Add(new[] { p[0], q }); } }
        o.Sort((x, y) => x[0].CompareTo(y[0])); mapA.pts.Clear(); foreach (double[] p in o) { int n = mapA.pts.Count; if (n > 0 && (p[0] - mapA.pts[n - 1][0] < .01 || p[1] <= mapA.pts[n - 1][1])) continue; mapA.pts.Add(p); }
    }

    // ---------- ponto que não combina com os vizinhos ----------
    static int oI; static List<int> oC = new List<int>(); static bool oAntes; static double oD;
    static bool AlDestoa() { if (alPr.Count < 2) return false; double m = 1e9; int n = 0; foreach (double[] p in alPr) { double d = Math.Abs(p[0] - alCen); if (d < 6) continue; n++; m = Math.Min(m, d); } return n >= 2 && Math.Abs(alDv) > .04 + .0015 * m; }
    static void AlOnde()
    {
        double c = mapA.Inv(alCen), lo = -1, hi = 1e9; foreach (double[] p in alPr) if (Math.Abs(p[0] - alCen) >= 6) { double s = mapA.Inv(p[0]); if (s < c) lo = Math.Max(lo, s); else hi = Math.Min(hi, s); }
        oAntes = lo < 0; oD = oAntes ? -alDv : alDv; oC.Clear(); double g = 0; oI = 0; for (int i = 1; i < alN.Length; i++) { if (oAntes ? alN[i] < c || alN[i] > hi : alN[i] <= lo || alN[i] > c + .5) continue; double w = alN[i] - alN[i - 1]; if (w + oD < .06 || alBr.Exists(b => Math.Abs(b[0] - alN[i]) < .01)) continue; if (w > g + .02) { g = w; oI = oC.Count; } oC.Add(i); }
        if (oC.Count == 0) { alAviso = true; AlFinoOk(); return; } al = Et.Onde; AlOndeVe(true);
    }
    static void AlOndeVe(bool toca) { int i = oC[oI]; alBr.Add(new[] { alN[i], alN[i - 1], oD }); AlQuebra(); if (oAntes) foreach (double[] p in alCv) p[1] -= oD; AlMapa(); double v = mapA.Map(alN[i]); if (oAntes) foreach (double[] p in alCv) p[1] += oD; alBr.RemoveAll(b => b[0] == alN[i]); AlQuebra(); double x = alDv; if (toca) AlGo(v - 4, v + 4); alDv = 0; oGuarda = toca && x != 0 ? x : oGuarda; }
    static double oGuarda;
    static void AlOndeOk()
    {
        int i = oC[oI]; if (oAntes) { foreach (double[] p in alCv) p[1] -= oD; foreach (double[] p in alPr) p[1] -= oD; } alBr.Add(new[] { alN[i], alN[i - 1], oD }); AlQuebra(); alPr.RemoveAll(p => Math.Abs(p[0] - alCen) < 6 || !oAntes && p[0] > alCen); alPr.Add(new[] { alCen, Casa.Em(alCv, alCen) });     // o que foi aceito depois daqui era previsão: pergunta de novo
        alDv = 0; AlCurva(); AlGrava(); Say("Anotado: a música muda aos " + Clk(mapA.Map(alN[i]))); AlSegue();
    }
    static void AlSegue() { if (alVolta == Et.Modo) AlPonto(); else if (alVolta == Et.Prova) { alPi++; AlProva(); } else { al = Et.Linha; Yt.Pause(); } }

    // ---------- final livre ----------
    static double[] fTodas, fs; static int fIx, fJan, fPass, fRep, fV, fSel; static double fVel = 1, fV0; static readonly List<ToqueL> fTp = new List<ToqueL>(), fVelho = new List<ToqueL>(); static readonly Dictionary<int, int> fTk = new Dictionary<int, int>(); static List<NotaL> fN; static double fAj, fAte = 1e9; static YtMap fBase; static bool fSalvou, fDuv; static List<double> fIni;
    const double FJ = 9; static string FFile { get { return YF(Vid + ".final.txt"); } } static bool FTem { get { return File.Exists(P(FFile)); } }
    static YtMap Firme(YtMap m) { YtMap b = new YtMap(); b.end = m.end; b.pts = m.pts.FindAll(p => p[0] < m.livre).ConvertAll(p => (double[])p.Clone()); if (b.pts.Count == 0) b.pts = Copia(m.pts); return b; }
    static void FAbre()
    {
        fTodas = On(mapA.nom[3].notes); double l = double.IsInfinity(mapA.livre) ? fTodas[(int)(fTodas.Length * .85)] : mapA.livre; fIx = Array.FindIndex(fTodas, x => x >= l); if (fIx < 1) fIx = Math.Max(1, fTodas.Length - 1); fTp.Clear(); fVelho.Clear(); fTk.Clear(); fAte = 1e9; fSalvou = false; fN = null; bool tem = FLe(); al = Et.FIni; Yt.Pause(); if (tem) { FBase(); FProx(); }
    }
    static void FBase() { double l = mapA.livre; mapA.livre = fTodas[fIx]; mapA.pts = Copia(alOld); fBase = Firme(mapA); mapA.livre = l; fs = new double[fTodas.Length - fIx + 1]; Array.Copy(fTodas, fIx - 1, fs, 0, fs.Length); fV0 = fBase.Map(fs[0]); }
    static double FA(int j) { return fV0 + FJ * j; } static double FMax { get { return Math.Min(fAte, Yt.Duration > 0 ? Yt.Duration - .6 : 1e9); } } static int FN { get { return Math.Max(1, (int)Math.Ceiling((FMax - fV0 - 1) / FJ)); } }
    static int FTk(int j) { int n; return fTk.TryGetValue(j, out n) ? n : 0; }
    /// próxima parte que ainda precisa de toques; quando não há mais, casa tudo
    static void FProx() { for (int j = 0; j < FN; j++) if (FTk(j) < 2 || fRep == j + 1) { fJan = j; FToca(); return; } FCasa(); }
    static void FToca() { fPass = FTk(fJan); FLimpa(); al = Et.FToca; AlGo(FA(fJan) - .3, Math.Min(FMax, FA(fJan) + FJ + .8)); }
    static void FLimpa() { if (al == Et.FToca || fPass == FTk(fJan)) fTp.RemoveAll(x => x.jan == fJan && x.pass == fPass); }
    static void FToque(double t) { if (t > fV0 + .05 && t >= FA(fJan) - .3 && t <= FA(fJan) + FJ + .6) fTp.Add(new ToqueL { t = t, vel = Yt.Vel, jan = fJan, pass = fPass }); }
    static List<double> FDe(int j, int p) { List<double> o = new List<double>(); foreach (ToqueL x in fTp) if (x.jan == j && x.pass == p) o.Add(x.t); o.Sort(); return o; }
    static void FTocou()
    {
        int n = fTk[fJan] = fPass + 1; FGrava(); if (n < 2) { FToca(); return; } double best = 0; List<double> a = FDe(fJan, n - 1); for (int p = 0; p < n - 1; p++) best = Math.Max(best, Livre.Acordo(FDe(fJan, p), a));
        if (best < .65 && n < 4) { Say("Esta parte saiu diferente das outras vezes. Mais uma"); FToca(); return; } fRep = 0; FProx();
    }
    static void FCasa()
    {
        fRep = 0; Yt.Pause(); fSel = -1; double[] alt = mapA.outro.Count == 0 ? null : Array.ConvertAll(fs, FOutro); List<Grupo> g = Livre.Junta(fTp, t => { int c = 0; foreach (KeyValuePair<int, int> k in fTk) if (t >= FA(k.Key) - .3 && t <= FA(k.Key) + FJ + .6) c += k.Value; return c; });
        if (g.Count < 4) { Say("Ouvi poucas notas. Vamos de novo"); fTk.Clear(); fTp.Clear(); al = Et.FIni; return; } fN = Livre.Casa_(fs, alt, fV0, g, out fAj); FMapa(); fDuv = FCertas < .45 * FDentro; al = Et.FRes;
    }
    static double FOutro(double s) { List<double[]> o = mapA.outro; if (s <= o[0][0]) return s; for (int i = 1; i < o.Count; i++) if (s <= o[i][0]) { double f = (s - o[i - 1][0]) / (o[i][0] - o[i - 1][0]); return o[i - 1][1] + f * (o[i][1] - o[i - 1][1]); } return s - o[o.Count - 1][0] + o[o.Count - 1][1]; }
    static int FCertas { get { int n = 0; for (int i = 1; i < fN.Count; i++) if (fN[i].conf >= .8 && fN[i].v < FMax) n++; return n; } } static int FDentro { get { int n = 0; for (int i = 1; i < fN.Count; i++) if (fN[i].v < FMax) n++; return Math.Max(1, n); } }
    static void FMapa() { mapA.pts = Copia(fBase.pts); mapA.pts.RemoveAll(p => p[0] >= fs[0] - .01 || p[1] >= fV0); foreach (NotaL n in fN) mapA.pts.Add(new[] { n.s, n.v }); mapA.rate = 1; mapA.BuildTab(); ch = mapA.charts[diff]; }
    /// a parte com mais notas duvidosas: os toques dela saem de lado (ficam guardados) e ela é tocada outra vez
    static void FRefaz() { int b = 0; double m = -1; for (int j = 0; j < FN; j++) { double c = 0; foreach (NotaL n in fN) if (n.v >= FA(j) && n.v < FA(j) + FJ) c += 1 - n.conf; if (c > m) { m = c; b = j; } } FRefazJ(b); }
    static void FRefazJ(int j) { foreach (ToqueL x in fTp) if (x.jan == j) fVelho.Add(x); fTp.RemoveAll(x => x.jan == j); fTk[j] = 0; FGrava(); FProx(); }
    static void FConfere() { fIni = new List<double>(); double u = -99; foreach (NotaL n in fN) if (n != fN[0] && n.v < FMax && n.v > u + 7) { fIni.Add(n.v); u = n.v; } fV = 0; FVer(); }
    static void FVer() { if (fV >= fIni.Count) { FSalva(); return; } fSel = -1; al = Et.FVer; alDv = 0; AlGo(fIni[fV] - 1, Math.Min(FMax, (fV + 1 < fIni.Count ? fIni[fV + 1] : fIni[fV] + 7) + .6)); }
    static List<NotaL> FDaVez() { double a = fIni[fV], b = fV + 1 < fIni.Count ? fIni[fV + 1] : 1e9; return fN.FindAll(n => n != fN[0] && n.v >= a - .001 && n.v < b - .001); }
    static void FMove(double d)
    {
        List<NotaL> q = FDaVez(); if (q.Count == 0) return; if (fSel >= 0) q = new List<NotaL> { q[Math.Min(fSel, q.Count - 1)] }; int i = fN.IndexOf(q[0]), k = fN.IndexOf(q[q.Count - 1]); if (q[0].v + d < fN[i - 1].v + .04) d = fN[i - 1].v + .04 - q[0].v; if (k + 1 < fN.Count && q[q.Count - 1].v + d > fN[k + 1].v - .04) { if (fSel < 0) for (int z = k + 1; z < fN.Count; z++) fN[z].v += d; else d = fN[k + 1].v - .04 - q[0].v; }
        double a0 = fIni[fV]; foreach (NotaL n in q) { n.v += d; n.conf = 1; } fIni[fV] = fSel <= 0 ? q[0].v : a0; for (int z = fV + 1; z < fIni.Count; z++) if (fIni[z] <= q[q.Count - 1].v) fIni[z] = q[q.Count - 1].v + .02; FMapa();
    }
    
    /// o começo do final é gravado no meio do intervalo entre as duas notas: arredondar no arquivo não troca nota de lado
    static void FSalva()
    {
        Yt.Pause(); Yt.Rate(1); FMapa(); mapA.livre = fs.Length > 1 ? (fs[0] + fs[1]) / 2 : fs[0]; mapA.livreSalvo = true; if (!mapA.travado) { mapA.travado = true; mapA.offAt = offMs; } map = mapA; Guarda(YF(Vid + ".alinhamento.txt"), "anteriores"); SaveAlign(true); FGrava(); Guarda(FFile, "toques"); try { File.Delete(P(FFile)); } catch (Exception e) { Log(e.ToString()); } alSalvo = fSalvou = true; al = Et.Fim; Audio.Sfx(Audio.sOk);
    }
    static void FGrava()
    {
        System.Text.StringBuilder s = new System.Text.StringBuilder("BRASA final livre\n"); s.AppendFormat(Ci, "comeco {0:F4} {1:F4} {2:F2} {3:F3}\n", fTodas[fIx], fV0, fVel, fAte); foreach (KeyValuePair<int, int> k in fTk) s.AppendFormat(Ci, "parte {0} {1}\n", k.Key, k.Value); foreach (ToqueL x in fTp) s.AppendFormat(Ci, "toque {0:F4} {1:F2} {2} {3}\n", x.t, x.vel, x.pass, x.jan); foreach (ToqueL x in fVelho) s.AppendFormat(Ci, "velho {0:F4} {1:F2} {2} {3}\n", x.t, x.vel, x.pass, x.jan); Write(FFile, s.ToString());
    }
    static bool FLe()
    {
        if (!FTem) return false; try
        {
            foreach (string l in File.ReadAllLines(P(FFile))) { string[] a = l.Split(' '); if (a[0] == "comeco") { double s = double.Parse(a[1], Ci); int i = Array.FindIndex(fTodas, x => Math.Abs(x - s) < .01); if (i < 1) return false; fIx = i; FBase(); if (Math.Abs(fV0 - double.Parse(a[2], Ci)) > .02) { Guarda(FFile, "toques"); File.Delete(P(FFile)); Say("A parte de antes mudou. O final começa de novo"); return false; } fVel = double.Parse(a[3], Ci); fAte = double.Parse(a[4], Ci); } else if (a[0] == "parte") fTk[int.Parse(a[1])] = int.Parse(a[2]); else if (a[0] == "toque" || a[0] == "velho") (a[0] == "toque" ? fTp : fVelho).Add(new ToqueL { t = double.Parse(a[1], Ci), vel = double.Parse(a[2], Ci), pass = int.Parse(a[3]), jan = int.Parse(a[4]) }); }
            return fTk.Count > 0;
        }
        catch (Exception e) { Log(e.ToString()); fTp.Clear(); fTk.Clear(); return false; }
    }

    // ---------- propostas ao abrir a música: nada muda sem a pessoa aceitar ----------
    static List<double[]> prP; static string prT, prId;
    static void Propostas()
    {
        try
        {
            if (scr != Scr.YtMenu || mapT == null || !mapT.travado || auto_ || robo && Environment.GetEnvironmentVariable("BRASA_PROPOSTA") == null) return; string f = P(AFile(mapT)), rec = P(YF(Vid + ".recusadas.txt")); if (!File.Exists(f)) return; string at = File.ReadAllText(f), nao = File.Exists(rec) ? File.ReadAllText(rec) : "";
            foreach (Func<bool> q in new Func<bool>[] { PrFinal, PrSetas, PrArrasto }) { if (!q()) continue; if (!prId.StartsWith("final")) prId = prId + " " + Marca_(at); if (nao.Contains(prId)) continue; mapA = mapT; alOld = Copia(mapA.pts); alOldRate = mapA.rate; alSalvo = false; alPausa = false; al = Et.Propoe; scr = Scr.Alinhar; return; }
        }
        catch (Exception e) { Log(e.ToString()); scr = Scr.YtMenu; }
    }
    static string Marca_(string s) { uint h = 2166136261; foreach (char c in s) if (c != '\r') h = (h ^ c) * 16777619; return h.ToString("X8"); }
    /// um ponto do final livre puxando, em linha reta, o trecho firme que vem antes
    static bool PrArrasto()
    {
        YtMap m = mapT; if (double.IsInfinity(m.livre)) return false; double[] n = Array.FindAll(On(m.nom[3].notes), x => x < m.livre); if (n.Length == 0) return false; double sp = n[n.Length - 1]; int k = m.pts.FindLastIndex(p => p[0] <= sp); if (k < 0 || k + 1 >= m.pts.Count) return false; double[] a = m.pts[k], b = m.pts[k + 1]; double of = a[1] - a[0], d = b[1] - b[0] - of, lag = d * (sp - a[0]) / (b[0] - a[0]); if (Math.Abs(d) / (b[0] - a[0]) < .0015 || Math.Abs(lag) < .03) return false;
        prP = Copia(m.pts); prP.Insert(k + 1, new[] { sp, sp + of }); double x0 = a[0] + .016 / Math.Abs(lag) * (sp - a[0]); prId = "arrasto"; prT = "De " + Clk(m.Map(x0)) + " a " + Clk(m.Map(sp)) + ", as notas vão ficando até " + Math.Round(Math.Abs(lag) * 1000) + " ms " + (lag > 0 ? "atrasadas" : "adiantadas") + ", puxadas por um ponto do final."; return true;
    }
    /// final livre salvo com a conta antiga, que perdia uma nota quando a mão espalhava mais de 110 ms: refaz com os toques guardados e troca só o que ficou certo
    static bool PrFinal()
    {
        YtMap m = mapT; if (!m.livreSalvo || !Directory.Exists(P(YF("toques")))) return false; string[] q = Directory.GetFiles(P(YF("toques")), Vid + ".final_*.txt"); if (q.Length == 0) return false; Array.Sort(q, StringComparer.Ordinal); string arq = q[q.Length - 1];
        double c0 = -1, v0 = 0, ate = 1e9; List<ToqueL> tp = new List<ToqueL>(); Dictionary<int, int> tk = new Dictionary<int, int>(); foreach (string l in File.ReadAllLines(arq)) { string[] a = l.Split(' '); if (a[0] == "comeco") { c0 = double.Parse(a[1], Ci); v0 = double.Parse(a[2], Ci); ate = double.Parse(a[4], Ci); } else if (a[0] == "parte") tk[int.Parse(a[1])] = int.Parse(a[2]); else if (a[0] == "toque") tp.Add(new ToqueL { t = double.Parse(a[1], Ci), vel = double.Parse(a[2], Ci), pass = int.Parse(a[3]), jan = int.Parse(a[4]) }); }
        double[] on = On(m.nom[3].notes); int ix = Array.FindIndex(on, x => Math.Abs(x - c0) < .01); if (ix < 1 || tp.Count < 8) return false; double[] s = new double[on.Length - ix + 1]; Array.Copy(on, ix - 1, s, 0, s.Length); double dv = m.Map(s[0]) - v0; if (Math.Abs(dv) > .25) return false;     // a música inteira pode ter andado depois; o final andou junto
        List<Grupo> g = Livre.Junta(tp, t => { int c = 0; foreach (KeyValuePair<int, int> k in tk) if (t >= v0 + FJ * k.Key - .3 && t <= v0 + FJ * k.Key + FJ + .6) c += k.Value; return c; }); if (g.Count < 4) return false; YtMap ma = mapA; mapA = m; double[] alt = m.outro.Count == 0 ? null : Array.ConvertAll(s, FOutro); mapA = ma; double aj; List<NotaL> n = Livre.Casa_(s, alt, v0, g, out aj);
        Grupo solto = g.Find(x => x.n >= 4 && x.t < ate && !Array.Exists(s, y => Math.Abs(m.Map(y) - dv - x.t) < .08) && n.Exists(y => Math.Abs(y.v - x.t) < .01 && y.conf >= .7)); if (solto == null) return false;     // só com um toque repetido que ficou sem nota
        prP = Copia(m.pts); int nm = 0; foreach (NotaL x in n) { if (x.conf < .7 || x.v > ate) continue; double[] p = prP.Find(y => Math.Abs(y[0] - x.s) < .001); if (p == null || Math.Abs(p[1] - dv - x.v) < .08) continue; p[1] = x.v + dv; nm++; } if (nm == 0) return false; for (int i = 1; i < prP.Count; i++) if (prP[i][1] <= prP[i - 1][1]) return false;
        prId = "final " + Path.GetFileNameWithoutExtension(arq); prT = "No final, perto de " + Clk(solto.t + dv) + ", você bateu " + solto.n + " vezes em uma nota que o jogo ignorou. Com isso, " + nm + (nm == 1 ? " nota ficou" : " notas ficaram") + " fora do lugar."; return true;
    }
    /// setas usadas só no fim de uma partida e salvas para a música inteira
    static bool PrSetas()
    {
        YtMap m = mapT; if (m.livreSalvo || !Directory.Exists(P("dados/partidas"))) return false; string[] fs_ = Directory.GetFiles(P("dados/partidas"), "*" + Vid + "*.txt"); if (fs_.Length == 0) return false; Array.Sort(fs_); string u = fs_[fs_.Length - 1]; if (File.GetLastWriteTime(P(AFile(m))) > File.GetLastWriteTime(u).AddSeconds(5)) return false;     // foi mexido depois da partida: a escolha já é da pessoa
        double tot = 0, ab = 0, pri = 1e9, dur = Yt.Duration > 0 ? Yt.Duration : m.Map(m.end); foreach (string l in File.ReadAllLines(u)) { if (l.Length > 2 && l[1] == ';' && l[0] == 'B') return false; if (!l.StartsWith("M;")) continue; string[] a = l.Split(';'); double z = double.Parse(a[2], Ci); tot += z; ab += Math.Abs(z); pri = Math.Min(pri, double.Parse(a[1], Ci)); }
        if (Math.Abs(tot) < 40 || pri < .7 * dur) return false; prP = Copia(m.pts); foreach (double[] p in prP) p[1] -= tot / 1000; prId = "setas"; prT = "As setas do fim da última partida deixaram a música inteira " + Ms(tot / 1000) + ", também no começo."; return true;
    }
    static void PrOk(bool sim)
    {
        if (sim) { mapA.pts = Copia(prP); mapA.BuildTab(); map = mapA; Guarda(YF(Vid + ".alinhamento.txt"), "anteriores"); SaveAlign(true); map = null; Say("Corrigido e salvo. Dá para desfazer no menu"); } else { string r = YF(Vid + ".recusadas.txt"); Write(r, (File.Exists(P(r)) ? File.ReadAllText(P(r)) : "") + prId + "\n"); Say("Ficou como estava. Não pergunto de novo"); }
        scr = Scr.YtMenu; ySel = 6; alSalvo = true; Propostas();
    }
    public static void AlFoco() { if (al == Et.Achar || al == Et.Fino || al == Et.Toca || al == Et.Prova || al == Et.Onde || al == Et.FToca || al == Et.FVer || al == Et.ApToca) { Yt.Pause(); alPausa = true; } }

    // ---------- teclas ----------
    static void FTecla(int vk, bool rep)
    {
        if (al >= Et.ApLista) { ApTecla(vk, rep); return; }
        bool ent = vk == 13 && !rep, esc = vk == 27 && !rep; int lr = vk == 0x25 ? -1 : vk == 0x27 ? 1 : 0;
        switch (al)
        {
            case Et.Propoe: if (ent) PrOk(true); else if (vk == 'N' && !rep) PrOk(false); else if (esc) { scr = Scr.YtMenu; ySel = 6; alSalvo = true; } break;     // Esc: decide depois
            case Et.Onde: if (lr != 0) { int n = Math.Max(0, Math.Min(oC.Count - 1, oI + lr)); if (n != oI) { oI = n; AlOndeVe(true); } } else if (ent) AlOndeOk(); else if (vk == 'G' && !rep) { alDv = oGuarda; AlMapa(); alAviso = true; AlFinoOk(); } else if (vk == 8 && !rep) { AlMapa(); AlFino(alCen); } else if (esc) { Yt.Pause(); alPausa = true; } break;
            case Et.FIni: if (lr != 0) fIx = Math.Max(1, Math.Min(fTodas.Length - 1, fIx + lr)); else if (vk == 'V' && !rep) FVel(); else if (ent) { FBase(); fTp.Clear(); fTk.Clear(); FProx(); } else if (esc) AlSai(); break;
            case Et.FToca: if (esc) { Yt.Pause(); alPausa = true; } else if (vk == 8 && !rep) FToca(); else if (vk == 'V' && !rep) { FVel(); FToca(); } else if (vk == 'F' && !rep && fTp.Count > 3) { fAte = Math.Max(fV0 + 2, clock); FTocou(); } break;
            case Et.FRes: if (ent) FConfere(); else if (vk == 'R' && !rep) FRefaz(); else if (esc) AlSai(); break;
            case Et.FVer:
                if (lr != 0) FMove(lr * (shift ? .05 : ctrl ? .001 : .01)); else if (vk == 0x26 || vk == 0x28) { int n = FDaVez().Count; fSel += vk == 0x28 ? 1 : -1; if (fSel >= n) fSel = -1; if (fSel < -1) fSel = n - 1; } else if (vk == 'V' && !rep) { FVel(); AlGo(alA, alZ); } else if (vk == 'R' && !rep) { int j = Math.Max(0, Math.Min(FN - 1, (int)((fIni[fV] - fV0) / FJ))); FRefazJ(j); } else if (ent) { Audio.Sfx(Audio.sOk); fV++; FVer(); } else if (esc) { Yt.Pause(); alPausa = true; }
                break;
        }
    }
    static void FVel() { fVel = fVel == 1 ? .75 : fVel == .75 ? .5 : 1; }
    static string FVelT { get { return fVel == 1 ? "normal" : fVel == .75 ? "três quartos" : "metade"; } }

    // ---------- telas ----------
    static void DrawF()
    {
        if (al >= Et.ApLista) { DrawAp(); return; }
        float x = 90, hy = G.VH - 84, w = Vx - 130;
        if (al == Et.Propoe) { AlTopo("PROPOSTA DE CORREÇÃO", "Posso corrigir este trecho?"); float yf = AlFrase(prT, 190) + 50; AlLn(prId.StartsWith("final") ? "A correção usa os toques que você já deu. O resto não muda." : prId.StartsWith("arrasto") ? "A correção segura esse trecho no tempo de antes. O resto não muda." : "A correção volta ao que era antes dessas setas.", yf, true); AlLn("Nada muda se você não aceitar.", yf + 40); Hint("Enter", "corrigir", ref x, hy); Hint("N", "deixar como está", ref x, hy); Hint("Esc", "decidir depois", ref x, hy); }
        else if (al == Et.FIni) { AlTopo("FINAL LIVRE", "Toque nota por nota"); AlLn("Aqui a música não tem batida constante.", 180); AlLn("Você ouve pedaços curtos e bate em cada nota da guitarra.", 214); AlLn("Cada pedaço toca duas vezes. Qualquer tecla da pista serve.", 248); AlLn("Começa em " + Clk(Firme(mapA).Map(fTodas[fIx])) + ", na nota " + (fIx + 1) + " de " + fTodas.Length + ".", 316, true); AlLn("Velocidade do vídeo: " + FVelT + ".", 350, true); Hint("Enter", "começar", ref x, hy); Hint("←→", "onde começa", ref x, hy); Hint("V", "velocidade", ref x, hy); Hint("Esc", "sair", ref x, hy); }
        else if (al == Et.FToca)
        {
            AlTopo("FINAL LIVRE  ·  PARTE " + (fJan + 1) + " DE " + FN, fPass == 0 ? "Bata em cada nota" : "De novo, a mesma parte"); AlLn("Uma batida por nota da guitarra, de ouvido.", 180); AlLn("Se perdeu uma, siga na próxima.", 214); int n = 0; foreach (ToqueL q in fTp) if (q.jan == fJan && q.pass == fPass) n++; G.Text(G.small, "NOTAS", 90, 290, 1, G.C(cDim, 1)); G.Text(G.big, tb.Z().I(n), 90, 316, 1, G.C(cW, 1)); if (fPass > 0) G.Text(G.small, "Da outra vez: " + FDe(fJan, fPass - 1).Count, 330, 360, 1, G.C(cDim, 1)); if (T - lastTap < .2) G.Spr(ref G.glow, 160, 380, 340, 260, G.C(cOr, (float)(1 - (T - lastTap) / .2) * .7f, 1));
            AlBar(90, 470, w, (clock - alA) / (alZ - alA)); AlLn(frozen ? Waiting() : !AlFirme ? "Espere um instante, o vídeo está firmando…" : clock < alA ? "Já vai começar…" : "Pode tocar agora", 500, true); AlLn("Velocidade: " + FVelT, 540); Hint("Backspace", "recomeçar", ref x, hy); Hint("V", "velocidade", ref x, hy); Hint("F", "a guitarra acabou", ref x, hy); Hint("Esc", "pausar", ref x, hy);
        }
        else if (al == Et.FRes) { AlTopo("FINAL LIVRE", fDuv ? "Não reconheci com segurança" : "Encontrei as notas"); AlLn(FCertas + " de " + FDentro + " notas têm lugar certo.", 180, true); AlLn(fDuv ? "Melhor tocar de novo a parte mais fraca. R faz isso." : "As outras ficaram entre as vizinhas. Você confere todas agora.", 214); AlLn("Nada foi salvo ainda.", 248); if (fDuv) { Hint("R", "tocar a parte fraca", ref x, hy); Hint("Enter", "conferir assim mesmo", ref x, hy); } else { Hint("Enter", "conferir", ref x, hy); Hint("R", "tocar a parte fraca", ref x, hy); } Hint("Esc", "sair", ref x, hy); }
        else
        {
            AlNotas(false); float vx = Vx + 60, y = Vy + Vh + 28, vw = Vw - 60; G.TextFit(G.small, songs[cur].title, 56, 34, 1, G.C(cW, .95f), G.VW - 620);
            if (al == Et.Onde) { G.Text(G.small, "ESTE PONTO NÃO COMBINA COM OS VIZINHOS", vx, y, 1, G.C(cOr, 1)); G.TextFit(G.med, oAntes ? "Até onde vai a diferença?" : "Onde a mudança começa?", vx, y + 30, .62f, G.C(cHot, 1), vw); G.TextFit(G.small, "Ele está " + Ms(oGuarda) + " que os outros.", vx, y + 84, 1, G.C(cW, .95f), vw); G.TextFit(G.small, "Mudança na nota de " + Clk(mapA.Map(alN[oC[oI]])) + ". Antes dela, nada se mexe.", vx, y + 116, 1, G.C(cW, .95f), vw); G.TextFit(G.small, "←→ escolhe outra nota.  Backspace: foi engano meu.", vx, y + 148, 1, G.C(cW, .95f), vw); G.TextFit(G.small, "G: a música vai mudando aos poucos.", vx, y + 180, 1, G.C(cW, .95f), vw); x = Vx + 125; Hint("Enter", "começa aqui", ref x, hy); Hint("Esc", "pausar", ref x, hy); }
            else
            {
                List<NotaL> q = FDaVez(); int du = q.FindAll(n => n.conf < .8).Count; G.Text(G.small, "FINAL LIVRE  ·  CONFERIR " + (fV + 1) + " DE " + fIni.Count, vx, y, 1, G.C(cOr, 1)); G.TextFit(G.med, "As notas estão junto com o som?", vx, y + 30, .62f, G.C(cHot, 1), vw); G.TextFit(G.small, fSel < 0 ? "Setas ←→ movem as " + q.Count + " notas deste pedaço." : "Setas ←→ movem só a nota " + (fSel + 1) + " de " + q.Count + ".", vx, y + 84, 1, G.C(cW, .95f), vw); G.TextFit(G.small, "↑↓ escolhe uma nota.  Shift: 50 ms.  Ctrl: 1 ms.", vx, y + 116, 1, G.C(cW, .95f), vw); G.TextFit(G.small, "R: tocar este pedaço de novo.  V: velocidade " + FVelT + ".", vx, y + 148, 1, G.C(cW, .95f), vw); if (du > 0) G.TextFit(G.small, du == 1 ? "1 nota aqui é duvidosa." : du + " notas aqui são duvidosas.", vx, y + 188, 1, G.C(cHot, 1), vw);
                if (fSel >= 0 && fSel < q.Count) { float z = ZT(q[fSel].v - AlNow); if (z > ZN && z < 5) G.Spr(ref G.glow, LX(2, z), ZY(z), 900 / z, 120 / z, G.C(cHot, .5f, 1)); } x = Vx + 125; Hint("Enter", "certo", ref x, hy); Hint("Esc", "pausar", ref x, hy);
            }
            if (frozen && !alPausa) G.Text(G.med, Waiting(), cx, G.VH * .42f, .7f, G.C(cHot, .95f), 1);
        }
    }
    static float AlFrase(string s, float y) { string a = ""; foreach (string p in s.Split(' ')) { if (a.Length + p.Length > 46) { AlLn(a, y); y += 34; a = ""; } a += (a.Length > 0 ? " " : "") + p; } AlLn(a, y); return y; }

    // ---------- tocador simulado do final livre ----------
    static string torto = Environment.GetEnvironmentVariable("BRASA_FINAL"), salto = Environment.GetEnvironmentVariable("BRASA_SALTO"); static YtMap tortoM; static int fR; 
    /// verdade do teste: "outra;255.9" segue a segunda leitura, "solto;s" alarga e balança, "errado;s" não tem nada a ver; salto "s;d" muda o tempo de uma vez
    static double Torto(double s)
    {
        double d = 0; if (salto != null) { string[] a = salto.Split(';'); if (s >= double.Parse(a[0], Ci)) d = double.Parse(a[1], Ci); } if (torto == null) return s + d; string[] b = torto.Split(';'); double l = double.Parse(b[1], Ci); if (s < l) return s + d; if (b[0] == "outra") { if (tortoM == null || tortoM.vid != Vid) { tortoM = YtMap.LoadTab(TabFile, ""); tortoM.vid = Vid; } YtMap k = mapA; mapA = tortoM; double r = FOutro(s); mapA = k; return r + d; }
        return l + (s - l) * 1.25 + .35 * Math.Sin((s - l) / 2.5) + d;
    }
    static void FRobo(bool run)
    {
        if (al == Et.Propoe) { alLog += "\nproposta: " + prT; OnKey(Environment.GetEnvironmentVariable("BRASA_PROPOSTA") == "sim" ? 13 : 'N', true, false); return; }
        if (al == Et.FIni) { string v = Environment.GetEnvironmentVariable("BRASA_VEL"); if (v != null) fVel = double.Parse(v, Ci); fR = 0; OnKey(13, true, false); }
        else if (al == Et.FToca)
        {
            if (!run || !AlFirme) { aK = -1; return; } double f = Fone * Yt.Vel; if (aK < 0) { aK = 1; while (aK < fs.Length && Verd(fs[aK]) + f < clock + .05) aK++; aNext = aK < fs.Length ? Verd(fs[aK]) + f + AGa(alMao) * Yt.Vel : 1e9; }
            bool er = torto != null && torto.StartsWith("errado"); while (aK < fs.Length && clock >= aNext) { if (aR.NextDouble() > .08) { OnKey(keys[aK % 5], true, false); OnKey(keys[aK % 5], false, false); } if (al != Et.FToca) return; aK++; aNext = er ? clock + .2 + .9 * aR.NextDouble() : aK < fs.Length ? Verd(fs[aK]) + f + AGa(alMao) * Yt.Vel : 1e9; }
        }
        else if (al == Et.FRes) { alLog += FResumo(fDuv ? "final livre, sem certeza" : "final livre, casado"); if (fDuv && fR++ < 2) OnKey('R', true, false); else if (fDuv) { alLog += "\nfinal livre: continuou sem certeza, saiu sem salvar"; roboFim = T; OnKey(27, true, false); } else OnKey(13, true, false); }
        else if (al == Et.FVer) { if (run && AlFirme) OnKey(13, true, false); }
        else if (al == Et.Onde)
        {
            if (!run || !AlFirme) return; double so = salto == null ? -1 : double.Parse(salto.Split(';')[0], Ci); int b = -1; if (so > 0) for (int i = 0; i < oC.Count; i++) if (alN[oC[i]] >= so - .01) { b = i; break; } if (b < 0) { alLog += string.Format(Ci, "\nassistente: ponto destoante de {0:F0} ms em {1:F0}s, mudanca gradual", oGuarda * 1000, alCen); OnKey('G', true, false); return; } if (oI != b) { OnKey(b < oI ? 0x25 : 0x27, true, false); if (al == Et.Onde && oI != b) aEsp = T; return; } alLog += string.Format(Ci, "\nassistente: ponto destoante de {0:F0} ms em {1:F0}s, mudanca na nota {2:F2}s, aos {3:F1}", oGuarda * 1000, alCen, alN[oC[oI]], T); OnKey(13, true, false);
        }
    }
    static string FResumo(string nome) { List<double> e = new List<double>(); int bem = 0; for (int i = 1; i < fN.Count; i++) if (Verd(fN[i].s) < FMax) { double z = Math.Abs(fN[i].v + offF / 1000 - Verd(fN[i].s) - Fone); e.Add(z); if (z < .1) bem++; } e.Sort(); int n = 0; foreach (int k in fTk.Values) n += k; return string.Format(Ci, "\n{0}: erro mediano {1:F0} p90 {2:F0} maior {3:F0} ms; ate 100 ms {4}/{5}; certeza {6}/{7}; toques {8} em {9} passadas; vel {10} (pagina {12}); relogio x video medio {13:F1} maior {14:F0} ms em {15} leituras; saltos {16}; tempo {11:F0} s", nome, e[e.Count / 2] * 1000, e[(int)(e.Count * .9)] * 1000, e[e.Count - 1] * 1000, bem, e.Count, FCertas, FDentro, fTp.Count, n, fVel, T, Yt.Vel, velN > 0 ? velSoma / velN * 1000 : 0, velErr * 1000, velN, jumps); }
}
