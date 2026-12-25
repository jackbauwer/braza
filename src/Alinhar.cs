// Assistente "Alinhar música": acha o lugar pelos toques de ouvido, acompanha a música inteira, confere e salva travado.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

static unsafe partial class Game
{
    enum Et { Menu, Achar, Fino, Modo, Toca, Linha, Prova, Fim, Onde, Propoe, FIni, FToca, FRes, FVer, ApLista, ApToca }
    static Et al; static int alSel; static readonly List<string> alIt = new List<string>(); static readonly List<int> alId = new List<int>();
    static readonly List<Toque> alTp = new List<Toque>(); static readonly List<double[]> alPr = new List<double[]>(); static List<double[]> alCv; static List<Trecho> alTr = new List<Trecho>();   // toques, pontos confirmados e curva, tudo em {vídeo, desvio}
    static List<double[]> alOld; static double alOldRate; static bool alSalvo;
    static double[] alN, alB; static double[][] alAlvos; static List<double> alOnde; static int alTent;
    static double alA, alZ, alStab, alParou = -1; static int alJ; static bool alPausa, alLivre; static readonly List<double> alT1 = new List<double>(), alG = new List<double>(); static double alUlt = -9;
    static double alDv, alCen; static List<double[]> alOp = new List<double[]>(); static int alOpI; static Et alVolta; static bool alAviso; static List<double> alPts; static int alPi, alPass, alConf, alFalhas; static bool shift, ctrl, arr; static double arrY, arrD;
    static readonly CultureInfo Ci = CultureInfo.InvariantCulture;
    static string AlFile { get { return YF(Vid + ".alinhando.txt"); } }

    static void AlAbre()
    {
        mapA = mapT; alOld = Copia(mapA.pts); alOldRate = mapA.rate; alSalvo = false; tabAlign = false; alAlvos = new[] { Firmes(On(mapA.nom[1].notes)), Firmes(On(mapA.nom[2].notes)), Firmes(On(mapA.nom[3].notes)) }; alN = alAlvos[2]; alB = Firmes(mapA.nomBeats); alBr.Clear(); AlQuebra(); alFim = mapA.pts.FindAll(p => p[0] >= mapA.livre).ConvertAll(p => (double[])p.Clone()); alFimD = alFim.Count > 0 ? Firme(mapA).Map(alN[alN.Length - 1]) : 0; alOnde = Casa.Trechos(alN, 18, mapA.end * .5); if (alOnde.Count == 0) alOnde = Casa.Trechos(alN, 18, mapA.end); if (alOnde.Count == 0) alOnde.Add(Math.Max(0, alN[0] - 1));
        alTp.Clear(); alPr.Clear(); alCv = null; alTr.Clear(); alTent = 0; alFalhas = 0; alParou = -1; map = null; OffBegin(); scr = Scr.Alinhar; alPausa = false; shift = ctrl = arr = false;
        bool prog = AlLe(true); alIt.Clear(); alId.Clear(); if (prog) AlOp(0, "Continuar de onde parei"); AlOp(1, "Achar o lugar pelos meus toques"); if (mapA.pts.Count > 0) AlOp(2, "Partir do alinhamento que já existe"); if (mapA.pts.Count > 0) AlOp(3, FTem ? "Continuar o final livre" : mapA.livreSalvo ? "Refazer o final livre, nota por nota" : "Acertar o final livre, nota por nota"); alSel = 0; al = Et.Menu; Yt.Pause(); if (alId.Count == 1) AlAchar();
    }
    static void AlOp(int id, string s) { alId.Add(id); alIt.Add(s); }
    static double[] On(Note[] n) { List<double> o = new List<double>(); foreach (Note x in n) if (o.Count == 0 || x.t - o[o.Count - 1] > .001) o.Add(x.t); return o.ToArray(); }
    static List<double[]> Copia(List<double[]> p) { return p.ConvertAll(x => (double[])x.Clone()); }
    static double AlPrior { get { return double.IsNaN(mapA.inicio) ? 0 : mapA.inicio; } }

    // ---------- vídeo: toca de a até z; só vale depois que o relógio firmou ----------
    static void AlGo(double a, double z) { alA = Math.Max(0, a); alZ = z; alStab = T + 99; alJ = jumps; alPausa = false; Yt.Rate(al == Et.FToca || al == Et.FVer || al == Et.ApToca ? fVel : 1); YtRestart(0); fromZero = false; Yt.Seek(Math.Max(0, alA - 2)); Yt.Play(); alGoT = alPl = T; clock = Math.Max(0, alA - 2); frozen = true; frozenAt = T; alUlt = -9; }
    /// o player às vezes fica em pausa depois de "tocar" seguido de "pular": insiste só no começo do trecho, para não brigar com uma pausa de quem joga
    static double alGoT = -99, alPl; static void AlInsiste() { if (scr == Scr.Alinhar && !alPausa && Yt.Quer && Yt.State == 2 && T - alGoT < 6 && T - alPl > .7) { alPl = T; Yt.Play(); } }
    static bool AlFirme { get { return !frozen && !alPausa && T > alStab && clock > alA - 3 && clock < alZ + 3; } }

    static void StepAl()
    {
        if (YtBroken()) { AlSai(); return; } if (al == Et.ApLista) return; if (al == Et.Menu || al == Et.Modo || al == Et.Linha || al == Et.Fim || al == Et.Propoe || al == Et.FIni || al == Et.FRes || alPausa) { if (robo) AlRobo(false); return; }
        bool era = frozen, run = Yt.Vel == 1 ? StepYt() : StepVel(); if (!run) { alStab = T + 99; return; } if (era || alStab > T + 50 || jumps != alJ) { alJ = jumps; alStab = T + .9; }
        if (robo && al != Et.ApToca) { AlRobo(true); if (scr != Scr.Alinhar || !(al == Et.Achar || al == Et.Fino || al == Et.Toca || al == Et.Prova || al == Et.Onde || al == Et.FToca || al == Et.FVer)) return; }
        if (T > alStab && clock > alZ || Yt.State == 0 && T > frozenAt + 2) { if (al == Et.Achar) AlAchou(); else if (al == Et.Toca) AlTocou(); else if (al == Et.FToca) FTocou(); else { if (al == Et.ApToca) ApPassou(); AlGo(alA, alZ); } }
    }

    // ---------- 1. achar o lugar ----------
    static void AlAchar() { al = Et.Achar; alT1.Clear(); double s = alOnde[alTent % alOnde.Count] + AlPrior; AlGo(s, s + 19); }
    static void AlAchou()
    {
        if (alT1.Count < 8) { Say("Ouvi poucos toques. Vamos de novo"); alFalhas++; AlAchar(); return; }
        Lugar g = Casa.Achar(alT1, alAlvos, AlPrior, alTent == 0 ? 6 : 12); if (!g.Certo && !g.Duvida) { alTent++; alFalhas++; Say("Não reconheci com certeza. Vamos tentar em outro trecho"); AlAchar(); return; }
        alOp.Clear(); alOp.Add(new[] { g.d, g.score }); if (!g.Certo) { alOp.Add(new[] { g.d2, g.score2 }); if (g.score3 > g.score * .8) alOp.Add(new[] { g.d3, g.score3 }); }
        double s = alT1[alT1.Count / 2]; alOpI = 0; alPr.Clear(); alTp.Clear(); alCv = new List<double[]> { new[] { s, g.d } }; AlMapa(); alVolta = Et.Modo; AlFino(s);
    }
    /// leva a curva para o mapa
    static void AlMapa() { AlPts(); mapA.rate = 1; mapA.BuildTab(); ch = mapA.charts[diff]; }
    static double AlMax { get { return Math.Min(Yt.Duration > 0 ? Yt.Duration - .3 : 1e9, alN[alN.Length - 1] + Casa.Em(alCv, 1e9) + 2); } }
    static void AlCurva()
    {
        if (alTp.Count >= 30) { double d0 = alPr.Count > 0 ? alPr[0][1] : alCv[0][1]; alCv = Casa.Curva(alTp, alNq, alBq, d0, 2.5, AlMax + 2, alPr); }
        AlMapa(); alTr = Casa.Notas(alTp, alNq, alBq, alCv, Math.Max(0, mapA.Map(alN[0])), AlMax, alPr);
    }

    // ---------- 2. ajuste fino, em laço ----------
    static void AlFino(double centro) { al = Et.Fino; alCen = centro; alDv = 0; alG.Clear(); alAviso = false; arr = false; AlGo(centro - 5, centro + 5); }
    static void AlFinoOk()
    {
        double d = Casa.Em(alCv, alCen) + alDv; if (!alAviso && AlDestoa()) { AlOnde(); return; }
        if (alPr.Count == 0) { foreach (double[] p in alCv) p[1] += alDv; alPr.Clear(); alPr.Add(new[] { alCen, d }); AlMapa(); AlGrava(); alIt.Clear(); alId.Clear(); AlOp(10, "Tocar a música inteira de ouvido"); AlOp(11, "Conferir em 6 pontos"); AlOp(12, "Salvar só com este ponto"); alSel = 0; al = Et.Modo; Yt.Pause(); return; }
        alPr.RemoveAll(p => Math.Abs(p[0] - alCen) < 6); alPr.Add(new[] { alCen, d }); alCv.RemoveAll(p => alCv.Count > 1 && Math.Abs(p[0] - alCen) < 6); if (alTp.Count < 30) { if (alCv.Count == 1 && Math.Abs(alCv[0][0] - alCen) < 6) alCv.Clear(); alCv.Add(new[] { alCen, d }); alCv.Sort((x, y) => x[0].CompareTo(y[0])); } AlCurva(); AlGrava();
        if (alVolta == Et.Modo) AlPonto(); else if (alVolta == Et.Prova) { alPi++; AlProva(); } else { al = Et.Linha; Yt.Pause(); }
    }

    // ---------- 3a. poucos pontos ----------
    static List<double> AlLugares(double[] fr) { List<double> o = new List<double>(); double a = alN[0], b = alN[alN.Length - 1]; foreach (double f in fr) { double c = a + (b - a) * f, best = c, bs = -1; for (double x = c - 12; x <= c + 12; x += 1) { int n = 0; foreach (double q in alN) if (q > x - 4 && q < x + 4) n++; double s = n > 28 ? 28 - (n - 28) * .7 : n; s -= Math.Abs(x - c) * .1; if (s > bs && x > a + 2 && x < b) { bs = s; best = x; } } o.Add(best); } return o; }
    static void AlPonto()
    {
        if (alPi >= alPts.Count) { alPi = 0; alPts = AlLugares(new[] { .13, .32, .5, .67, .86 }); AlProva(); return; }
        double v = mapA.Map(alPts[alPi++]); if (alPr.Count >= 2) { List<double[]> q = Copia(alPr); q.Sort((x, y) => x[0].CompareTo(y[0])); double[] a = q[0], b = q[q.Count - 1]; if (b[0] - a[0] > 40 && v > b[0]) { alCv.Add(new[] { v, b[1] + (v - b[0]) * (b[1] - a[1]) / (b[0] - a[0]) }); AlMapa(); } }   // os pontos anteriores prevêem o próximo
        alVolta = Et.Modo; AlFino(v);
    }
    // ---------- 3b. a música inteira ----------
    static void AlToca(double de, double ate, bool livre) { alLivre = livre; al = Et.Toca; AlGo(de, ate); }
    static void AlTocou()
    {
        Yt.Pause(); alParou = -1; if (alTp.Count < 30 && alPr.Count == 0) { al = Et.Modo; return; } if (alTp.Count < 30) { Say("Ouvi poucos toques nesta passada"); al = Et.Modo; return; }
        AlCurva(); AlGrava(); al = Et.Linha; alSel = Math.Max(0, alTr.FindIndex(x => x.cor == 0)); if (alTr.TrueForAll(x => x.cor > 0)) alSel = Math.Max(0, alTr.FindIndex(x => x.cor == 1));
    }
    static void AlToque(bool beat)
    {
        if (!AlFirme) return; double t = AlNow; if (t - alUlt < .05) return; alUlt = t; lastTap = T;
        if (al == Et.Achar) { if (t >= alA - 1) alT1.Add(t); } else if (al == Et.Toca) { if (alLivre || t >= alA) alTp.Add(new Toque { t = t, beat = beat, pass = alPass }); }
        else if (al == Et.FToca) FToque(t); else if (al == Et.Fino) { double e = -Casa.Near(beat ? alBq : alNq, t - Casa.Em(alCv, t) - alDv); if (Math.Abs(e) < .2) alG.Add(e); }
    }
    static double AlPede { get { return alG.Count < 8 ? 0 : Casa.Med(new List<double>(alG)); } }

    // ---------- 4. prova ----------
    static void AlProva() { if (alPi == 0) alConf = 0; if (alPi >= alPts.Count) { AlSalva(); return; } al = Et.Prova; double v = mapA.Map(alPts[alPi]); AlGo(v - 4, v + 4); alCen = v; alDv = 0; }
    static void AlSalva()
    {
        Yt.Pause(); mapA.travado = true; mapA.ouvido = alTp.Count >= 30; mapA.offAt = offMs; map = mapA; string f = P(YF(Vid + ".alinhamento.txt"));
        Guarda(YF(Vid + ".alinhamento.txt"), "anteriores");
        SaveAlign(true); alSalvo = true; try { if (File.Exists(P(AlFile))) { AlGrava(); Guarda(AlFile, "toques"); File.Delete(P(AlFile)); } } catch (Exception e) { Log(e.ToString()); } al = Et.Fim; Audio.Sfx(Audio.sOk);
    }
    static void AlSai() { if (al == Et.ApToca) { ApSaiLaco(); return; } if (al == Et.Toca && alTp.Count > 0) { alParou = clock; AlGrava(); } if (!alSalvo) { mapA.pts = alOld; mapA.rate = alOldRate; if (mapA.pts.Count > 0) mapA.BuildTab(); } map = null; Yt.Pause(); Yt.Rate(1); if (scr == Scr.Alinhar) scr = Scr.YtMenu; ySel = 6; }

    // ---------- andamento do assistente, para sair no meio sem perder ----------
    static void AlGrava()
    {
        System.Text.StringBuilder s = new System.Text.StringBuilder("BRASA alinhando\n"); if (alParou >= 0) s.AppendFormat(Ci, "parou {0:F3} {1}\n", alParou, alPass);
        foreach (double[] p in alPr) s.AppendFormat(Ci, "ponto {0:F4} {1:F4}\n", p[0], p[1]); foreach (double[] q in alBr) s.AppendFormat(Ci, "quebra {0:F4} {1:F4} {2:F4}\n", q[0], q[1], q[2]); foreach (Toque t in alTp) s.AppendFormat(Ci, "toque {0:F4} {1} {2}\n", t.t, t.beat ? 1 : 0, t.pass); Write(AlFile, s.ToString());
    }
    static bool AlLe(bool ver)
    {
        try
        {
            if (!File.Exists(P(AlFile))) return false; if (ver) return true; alTp.Clear(); alPr.Clear(); alBr.Clear(); alParou = -1; alPass = 0;
            foreach (string l in File.ReadAllLines(P(AlFile))) { string[] a = l.Split(' '); if (a[0] == "parou") { alParou = double.Parse(a[1], Ci); alPass = int.Parse(a[2]); } else if (a[0] == "ponto") alPr.Add(new[] { double.Parse(a[1], Ci), double.Parse(a[2], Ci) }); else if (a[0] == "quebra") alBr.Add(new[] { double.Parse(a[1], Ci), double.Parse(a[2], Ci), double.Parse(a[3], Ci) }); else if (a[0] == "toque") alTp.Add(new Toque { t = double.Parse(a[1], Ci), beat = a[2] == "1", pass = int.Parse(a[3]) }); }
            if (alPr.Count == 0) return false; AlQuebra(); alCv = Copia(alPr); alCv.Sort((x, y) => x[0].CompareTo(y[0])); AlCurva(); return true;
        }
        catch (Exception e) { Log(e.ToString()); return false; }
    }

    // ---------- teclas ----------
    static void AlTecla(int vk, bool dn_, bool rep)
    {
        if (vk == 0x10) { shift = dn_; return; } if (vk == 0x11) { ctrl = dn_; return; } int l = Array.IndexOf(keys, vk); if (al == Et.ApToca && !alPausa && l >= 0) { down[l] = dn_; if (dn_ && !rep) ApToque(l); return; }
        if ((al == Et.Achar || al == Et.Toca || al == Et.Fino || al == Et.FToca) && !alPausa && (l >= 0 || vk == 0x20)) { if (l >= 0) down[l] = dn_; if (dn_ && !rep) { AlToque(vk == 0x20 && al != Et.Achar); press[l >= 0 ? l : 2] = 1; } return; }
        if (!dn_) return; if ((al == Et.Onde || al >= Et.Propoe) && !alPausa) { FTecla(vk, rep); return; } bool ent = vk == 13 && !rep, esc = vk == 27 && !rep;
        if (alPausa) { if (ent) { alPausa = false; if (al == Et.Toca) { double c = Math.Max(alLivre ? 0 : alA, clock - 2); alTp.RemoveAll(x => x.pass == alPass && x.t > c && x.t < alZ); double z = alZ, a0 = alA; AlGo(c, z); if (!alLivre) alA = a0; } else { FLimpa(); AlGo(alA, alZ); } } else if (esc) AlSai(); return; }
        switch (al)
        {
            case Et.Menu: case Et.Modo:
                if (vk == 0x26) { alSel = (alSel + alIt.Count - 1) % alIt.Count; Audio.Sfx(Audio.sMove); } else if (vk == 0x28) { alSel = (alSel + 1) % alIt.Count; Audio.Sfx(Audio.sMove); } else if (esc) AlSai(); else if (ent) { Audio.Sfx(Audio.sOk); AlEsc(alId[alSel]); }
                break;
            case Et.Achar: if (esc) { Yt.Pause(); alPausa = true; } else if (vk == 8 && !rep) AlAchar(); else if (ent && alT1.Count >= 12 && clock > alA + 9) AlAchou(); else if (vk == 'M' && !rep && alFalhas > 0) { double s = alOnde[0] + AlPrior + 8; alOp.Clear(); alPr.Clear(); alTp.Clear(); alCv = new List<double[]> { new[] { s, AlPrior } }; AlMapa(); alVolta = Et.Modo; AlFino(s); } break;
            case Et.Fino:
                if (vk == 0x25 || vk == 0x27) { alDv += (vk == 0x25 ? -1 : 1) * (shift ? .05 : ctrl ? .001 : .01); alAviso = false; }
                else if (vk == 0x21 || vk == 0x22) { alDv += (vk == 0x21 ? -1 : 1) * (alB[1] - alB[0]); alAviso = false; }
                else if (vk >= '1' && vk <= '3' && !rep) { int i = vk - '1'; if (alPr.Count == 0 && i < alOp.Count) { alOpI = i; alDv = 0; alCv = new List<double[]> { new[] { alCen, alOp[i][0] } }; AlMapa(); alG.Clear(); } }
                else if (vk == 'G' && !rep && alG.Count >= 8) { alDv += AlPede; alG.Clear(); lastTap = T - 9; } else if (ent) AlFinoOk(); else if (vk == 8 && !rep) { if (alPr.Count == 0) { alTent++; AlAchar(); } else alDv = 0; } else if (esc) { Yt.Pause(); if (alPr.Count == 0) alPausa = true; else if (alVolta == Et.Linha) al = Et.Linha; else alPausa = true; }
                break;
            case Et.Toca:
                if (esc) { Yt.Pause(); alPausa = true; } else if (vk == 0x25 && !rep) { double c = Math.Max(alLivre ? 0 : alA, clock - 10), z = alZ, a0 = alA; alTp.RemoveAll(x => x.pass == alPass && x.t > c && x.t < alZ); AlGo(c, z); if (!alLivre) alA = a0; } else if (vk == 'F' && !rep) AlTocou();
                break;
            case Et.Linha:
                if (vk == 0x25) alSel = Math.Max(0, alSel - 1); else if (vk == 0x27) alSel = Math.Min(alTr.Count - 1, alSel + 1); else if (ent) { alVolta = Et.Linha; AlFino((alTr[alSel].a + alTr[alSel].b) / 2); }
                else if (vk == 'T' && !rep) { Trecho x = alTr[alSel]; alTp.RemoveAll(q => q.t >= x.a - 1 && q.t <= x.b + 1); alPass = 0; AlToca(x.a - 1, x.b + 1, false); } else if (vk == '2' && !rep) { alPass = 0; foreach (Toque q in alTp) alPass = Math.Max(alPass, q.pass); alPass++; AlToca(Math.Max(0, mapA.Map(alN[0]) - 3), AlMax, true); }
                else if (vk == 'C' && !rep) { alPi = 0; alPts = AlLugares(new[] { .01, .26, .5, .72, .93 }); AlProva(); } else if (esc) AlSai();
                break;
            case Et.Prova: if (ent) { alConf++; alPi++; Audio.Sfx(Audio.sOk); AlProva(); } else if (vk == 0x25 || vk == 0x27) { alVolta = Et.Prova; AlFino(alCen); } else if (esc) { Yt.Pause(); alPausa = true; } break;
            case Et.Fim: if (ent) PlayMap(mapA); else if (vk == 'D' && !rep) Undo(mapA); else if (vk == 'F' && !rep && !fSalvou && !double.IsInfinity(mapA.livre)) { map = null; alOld = Copia(mapA.pts); alOldRate = mapA.rate; FAbre(); } else if (esc) { scr = Scr.YtMenu; ySel = 6; } break;
        }
    }
    static void AlEsc(int id)
    {
        if (id == 0) { if (!AlLe(false)) { Say("Não consegui ler o que estava salvo. Vamos começar de novo"); AlAchar(); return; } if (alParou >= 0) AlToca(Math.Max(0, alParou - 3), AlMax, true); else if (alTp.Count >= 30) al = Et.Linha; else { alVolta = Et.Modo; alIt.Clear(); alId.Clear(); AlOp(10, "Tocar a música inteira de ouvido"); AlOp(11, "Conferir em 6 pontos"); AlOp(12, "Salvar só com este ponto"); alSel = 0; al = Et.Modo; } }
        else if (id == 3) FAbre(); else if (id == 1) { Guarda(AlFile, "toques"); AlAchar(); }
        else if (id == 2) { alOp.Clear(); alPr.Clear(); alTp.Clear(); Guarda(AlFile, "toques"); alBr.Clear(); AlQuebra(); alCv = new List<double[]>(); foreach (double[] p in alOld) { double v = p[1]; if (p[0] < mapA.livre || alOld.Count == 1) alCv.Add(new[] { v, v - p[0] }); } if (alCv.Count == 0) alCv.Add(new[] { alOld[0][1], alOld[0][1] - alOld[0][0] }); double s = alOnde[0] + Casa.Em(alCv, alOnde[0]) + 8; AlMapa(); alVolta = Et.Modo; AlFino(s); }
        else if (id == 10) { alPass = 0; alTp.Clear(); AlToca(Math.Max(0, mapA.Map(alN[0]) - 3), AlMax, true); }
        else if (id == 11) { alCv = Copia(alPr); alCv.Sort((x, y) => x[0].CompareTo(y[0])); AlMapa(); alPi = 0; alPts = AlLugares(new[] { .01, .2, .4, .58, .76, .95 }); AlPonto(); }
        else { alPi = 0; alPts = AlLugares(new[] { .2, .5, .85 }); AlProva(); }
    }
    /// arrastar a pista com o mouse: a nota acompanha o ponteiro
    public static void Mouse(int k, int px, int py) { if (scr != Scr.Alinhar || al != Et.Fino) { arr = false; return; } float y = py / G.sc, x = px / G.sc; double d = YT_(y); if (k == 1 && Math.Abs(x - TrackX()) < LW * 3) { arr = true; arrY = d; arrD = alDv; } else if (k == 0 && arr) { alDv = arrD + (d - arrY); alAviso = false; } else if (k == 2) arr = false; }
    static double YT_(float y) { double z = (hitY - hz) / Math.Max(40, y - hz); return (z - 1) / 4.2 * approach; }

    // ---------- telas ----------
    static void AlNotas(bool some)
    {
        double t = AlNow - alDv; for (int l = 0; l < 5; l++) press[l] *= .9f; DrawBoard(t, ch.beats); if (some) { G.Text(G.small, "Notas escondidas enquanto você toca", cx, G.VH * .42f, 1, G.C(cHot, 1), 1); return; } Note[] n = ch.notes; int i1 = 0; while (i1 < n.Length && n[i1].t < t + approach) i1++;
        for (int i = i1 - 1; i >= 0 && n[i].t > t - 12; i--) { double e = n[i].t + n[i].dur; if (n[i].dur <= 0 || e < t - .3) continue; float z0 = Math.Max(ZT(n[i].t - t), n[i].t < t ? 1 : 0), z1 = Math.Min(5.2f, ZT(e - t)); if (z1 > z0) G.Line(LX(n[i].lane, z1), ZY(z1), LX(n[i].lane, z0), ZY(z0), 14 / z1, 14 / z0, G.C(G.lane[n[i].lane], .8f * Fade(z1)), G.C(G.lane[n[i].lane], .8f * Fade(z0))); }
        for (int i = i1 - 1; i >= 0 && n[i].t > t - .3; i--) { float z = ZT(n[i].t - t); if (z <= ZN) continue; float x = LX(n[i].lane, z), y = ZY(z), w = LW * .98f / z; G.Spr(ref G.gem[n[i].lane], x, y - 4 / z, w, w * .5625f, G.C(new Col(1, 1, 1), n[i].t < t ? .35f : Fade(z))); if (Math.Abs(n[i].t - t) < .05) G.Spr(ref G.glow, LX(n[i].lane, 1), hitY - 6, 190, 140, G.C(G.lane[n[i].lane], .8f, 1)); }
    }
    static void AlTopo(string et, string tit) { G.TextFit(G.small, songs[cur].title, 90, 34, 1, G.C(cDim, 1), Vx - 130); G.Text(G.small, et, 90, 78, 1, G.C(cOr, 1)); G.TextFit(G.med, tit, 90, 108, .85f, G.C(cHot, 1), Vx - 130); }
    static void AlLn(string s, float y, bool forte = false) { G.TextFit(G.small, s, 90, y, 1, G.C(forte ? cHot : cW, .95f), Vx - 130); }
    static void AlBar(float x, float y, float w, double f) { G.Rect(x, y, w, 10, G.C(cDim, .25f)); G.RectH(x, y, (float)(w * Math.Max(0, Math.Min(1, f))), 10, G.C(cOr, 1), G.C(cHot, 1)); }
    static void AlLista(float y) { float w = Vx - 130; Panel(90, y - 14, w, alIt.Count * 64 + 14); for (int i = 0; i < alIt.Count; i++) { bool z = i == alSel; if (z) G.RectH(94, y - 8, w - 4, 56, G.C(cOr, .55f), G.C(cOr, .06f)); G.TextFit(G.small, alIt[i], 120, y + 6, 1.1f, G.C(z ? cW : cDim, 1), w - 60); y += 64; } }
    static string Ms(double d) { double m = Math.Round(Math.Abs(d) * 1000); return m == 0 ? "sem mudança" : m + (d < 0 ? " ms mais cedo" : " ms mais tarde"); }
    static readonly Col cVe = Col.Hex(0x4CD07A), cAm = Col.Hex(0xFFC83D);
    static void DrawAl()
    {
        float x = 90, hy = G.VH - 84, w = Vx - 130; if (al == Et.Onde || al >= Et.Propoe) DrawF(); else
        if (al == Et.Fino || al == Et.Prova)
        {
            bool some = al == Et.Fino && T - lastTap < 2; AlNotas(some); float vx = Vx + 60, y = Vy + Vh + 28, vw = Vw - 60; G.TextFit(G.small, songs[cur].title, 56, 34, 1, G.C(cW, .95f), G.VW - 620);
            if (al == Et.Fino)
            {
                G.Text(G.small, alVolta == Et.Prova ? "CONFERIR" : alPr.Count == 0 ? "ETAPA 2 DE 4" : "AJUSTE DESTE TRECHO", vx, y, 1, G.C(cOr, 1)); G.TextFit(G.med, "A nota chega na linha junto com o som?", vx, y + 30, .62f, G.C(cHot, 1), vw);
                string[] tx = { "← mais cedo   → mais tarde   (10 ms)", "Shift: 50 ms   Ctrl: 1 ms   PageUp/Down: uma batida", "Ou arraste a pista com o mouse." }; for (int i = 0; i < 3; i++) G.TextFit(G.small, tx[i], vx, y + 84 + i * 32, 1, G.C(cW, .95f), vw);
                G.TextFit(G.med, "Notas: " + Ms(alDv), vx, y + 188, .62f, G.C(cW, 1), vw); if (alPr.Count == 0 && alOp.Count > 1) G.TextFit(G.small, "Não tive certeza. Teclas 1 a " + alOp.Count + " trocam de lugar. Agora: " + (alOpI + 1), vx, y + 236, 1, G.C(cHot, 1), vw);
                else if (alG.Count > 0) G.TextFit(G.small, alG.Count < 8 ? "Toque o que ouve: " + alG.Count + " de 8" : "Seus toques pedem " + Ms(AlPede) + ". G aplica", vx, y + 236, 1, G.C(cHot, 1), vw); else G.TextFit(G.small, "Se preferir, toque o trecho e eu sugiro o valor.", vx, y + 236, 1, G.C(cDim, 1), vw);
                x = Vx + 125; Hint("Enter", "está certo", ref x, hy); Hint("Backspace", alPr.Count == 0 ? "achar de novo" : "zerar", ref x, hy);
            }
            else
            {
                G.Text(G.small, "ETAPA 4 DE 4  ·  CONFERIR " + (alPi + 1) + " DE " + alPts.Count, vx, y, 1, G.C(cOr, 1)); G.TextFit(G.med, "As notas estão junto com o som?", vx, y + 30, .62f, G.C(cHot, 1), vw); G.TextFit(G.small, "Enter: está certo", vx, y + 90, 1.05f, G.C(cW, 1), vw); G.TextFit(G.small, "←  as notas vêm atrasadas, ajustar", vx, y + 126, 1.05f, G.C(cW, 1), vw); G.TextFit(G.small, "→  as notas vêm adiantadas, ajustar", vx, y + 162, 1.05f, G.C(cW, 1), vw); AlBar(vx, y + 214, vw, (double)alPi / alPts.Count);
                x = Vx + 125; Hint("Enter", "certo", ref x, hy); Hint("Esc", "pausar", ref x, hy);
            }
            if (frozen && !alPausa) G.Text(G.med, Waiting(), cx, G.VH * .42f, .7f, G.C(cHot, .95f), 1); else if (!AlFirme && !alPausa) G.Text(G.small, "Firmando o relógio do vídeo…", cx, 190, 1, G.C(cDim, 1), 1);
        }
        else if (al == Et.Menu) { AlTopo("ALINHAR MÚSICA", "Uma vez por vídeo, e fica salvo"); AlLn("Você toca de ouvido e o jogo descobre onde estão as notas.", 180); AlLn("Leva uns " + Math.Ceiling(mapA.end / 60 + 3) + " minutos, com a música inteira. Dá para parar no meio.", 214); AlLista(280); Hint("↑↓", "escolher", ref x, hy); Hint("Enter", "começar", ref x, hy); Hint("Esc", "voltar", ref x, hy); }
        else if (al == Et.Achar)
        {
            AlTopo("ETAPA 1 DE 4", "Toque junto com a guitarra"); AlLn("Bata Espaço ou A S J K L em cada nota da guitarra que ouvir.", 180); AlLn("Não importa a tecla nem errar. O jogo reconhece o ritmo.", 214); G.Text(G.small, "TOQUES", 90, 290, 1, G.C(cDim, 1)); G.Text(G.big, tb.Z().I(alT1.Count), 90, 316, 1, G.C(cW, 1)); if (T - lastTap < .2) G.Spr(ref G.glow, 160, 380, 340, 260, G.C(cOr, (float)(1 - (T - lastTap) / .2) * .7f, 1));
            AlBar(90, 470, w, (clock - alA) / (alZ - alA)); AlLn(frozen ? Waiting() : !AlFirme ? "Espere um instante, o vídeo está firmando…" : "Pode tocar agora", 500, true); if (alFalhas > 0) AlLn("Difícil? M pula esta etapa e ajusta à mão, olhando as notas.", 540); if (alT1.Count >= 12 && clock > alA + 9) Hint("Enter", "já basta", ref x, hy); Hint("Backspace", "recomeçar", ref x, hy); Hint("Esc", "pausar", ref x, hy);
        }
        else if (al == Et.Modo)
        {
            AlTopo("ETAPA 3 DE 4", "Agora, a música toda"); AlLista(190); float y = 190 + alIt.Count * 64 + 24; int id = alId[alSel];
            AlLn(id == 10 ? "Recomendado. A música toca uma vez e você bate junto." : id == 11 ? "Uns 3 minutos. O jogo mostra 6 trechos e você confirma cada um." : "O mais rápido, mas a música pode sair do tempo depois.", y); if (id == 10) AlLn("O jogo descobre se o andamento varia e corrige trecho por trecho.", y + 34); Hint("↑↓", "escolher", ref x, hy); Hint("Enter", "continuar", ref x, hy); Hint("Esc", "sair", ref x, hy);
        }
        else if (al == Et.Toca)
        {
            AlTopo(alLivre ? "ETAPA 3 DE 4" + (alPass > 0 ? "  ·  SEGUNDA PASSADA" : "") : "REFAZENDO O TRECHO", "Bata junto, de ouvido"); AlLn("Espaço: na batida da música. É o mais preciso.", 180); AlLn("A S J K L: nas notas da guitarra. Pode misturar os dois.", 214); AlLn("Errou ou se perdeu? Pare e volte a bater quando quiser.", 248); int n = 0, m = 0; foreach (Toque q in alTp) if (q.pass == alPass) if (q.beat) n++; else m++;
            G.Text(G.small, "BATIDAS", 90, 310, 1, G.C(cDim, 1)); G.Text(G.big, tb.Z().I(n), 90, 336, .8f, G.C(cW, 1)); G.Text(G.small, "NOTAS", 420, 310, 1, G.C(cDim, 1)); G.Text(G.big, tb.Z().I(m), 420, 336, .8f, G.C(cW, 1)); if (T - lastTap < .2) G.Spr(ref G.glow, 160, 390, 340, 260, G.C(cOr, (float)(1 - (T - lastTap) / .2) * .7f, 1));
            AlBar(90, 480, w, alLivre ? clock / alZ : (clock - alA) / (alZ - alA)); int c = (int)Math.Max(0, clock), z = (int)alZ; G.Text(G.small, tb.Z().I(c / 60).C(':').I2(c % 60).S(" de ").I(z / 60).C(':').I2(z % 60), 90, 504, 1, G.C(cW, 1)); if (!AlFirme) AlLn(frozen ? Waiting() : "Espere um instante, o vídeo está firmando…", 540, true); Hint("←", "voltar 10 s", ref x, hy); Hint("F", "terminar aqui", ref x, hy); Hint("Esc", "pausar", ref x, hy);
        }
        else if (al == Et.Linha)
        {
            int v = alTr.FindAll(q => q.cor == 2).Count, a = alTr.FindAll(q => q.cor == 1).Count, r = alTr.Count - v - a; AlTopo("ETAPA 3 DE 4", r + a == 0 ? "Tudo firme" : "Quase lá"); AlLn("Verde: firme.  Amarelo: razoável.  Vermelho: faltou toque.", 180); AlLn("Verdes: " + v + ".  Amarelos: " + a + ".  Vermelhos: " + r + ".", 214, true);
            Trecho s = alTr[alSel]; AlLn("Trecho " + Clk(s.a) + " a " + Clk(s.b) + ": " + s.n + " toques" + (s.n > 0 ? ", incerteza de " + Math.Round(Math.Min(.999, s.err) * 1000) + " ms" : ""), 290); if (!double.IsNaN(s.dif)) AlLn("As duas passadas diferem " + Math.Round(Math.Abs(s.dif) * 1000) + " ms aqui.", 324); double d0 = Casa.Em(alCv, 0), mn = 9, mx = -9; foreach (double[] p in alCv) { mn = Math.Min(mn, p[1]); mx = Math.Max(mx, p[1]); } AlLn("O tempo do vídeo varia " + Math.Round((mx - mn) * 1000) + " ms ao longo da música, já corrigidos.", 358);
            float X = 90, W_ = G.VW - 180, y = G.VH - 250; double t0 = alTr[0].a, t1 = alTr[alTr.Count - 1].b; for (int i = 0; i < alTr.Count; i++) { Trecho q = alTr[i]; float xa = X + (float)((q.a - t0) / (t1 - t0)) * W_, xb = X + (float)((q.b - t0) / (t1 - t0)) * W_; Col c = q.cor == 2 ? cVe : q.cor == 1 ? cAm : cRed; if (i == alSel) G.Rect(xa - 1, y - 12, xb - xa, 74, G.C(cW, .9f)); G.Rect(xa + 1, y - 6, xb - xa - 4, 62, G.C(c, i == alSel ? 1 : .75f)); }
            G.Text(G.small, Clk(t0), X, y + 74, 1, G.C(cDim, 1)); G.Text(G.small, Clk(t1), X + W_, y + 74, 1, G.C(cDim, 1), 2); Hint("←→", "trecho", ref x, hy); Hint("Enter", "ajustar vendo as notas", ref x, hy); Hint("T", "tocar de novo", ref x, hy); Hint("2", "segunda passada", ref x, hy); Hint("C", "conferir e salvar", ref x, hy);
        }
        else { AlTopo("PRONTO", "Alinhamento salvo e travado"); AlLn("Agora a partida começa direto, sem pedir batidas.", 180); AlLn(fSalvou ? "O final segue agora as notas que você tocou." : alConf + " de " + (alPts == null ? 0 : alPts.Count) + " trechos conferidos estavam certos de primeira.", 214); if (!fSalvou && !double.IsInfinity(mapA.livre)) AlLn(mapA.livreSalvo ? "O final livre continua como você deixou." : "O final livre ainda falta: a batida dele não é constante. F acerta.", 282, true); AlLn("Na partida, ↑ ↓ movem a música inteira se precisar.", 248); Hint("Enter", "jogar", ref x, hy); Hint("D", "desfazer", ref x, hy); Hint("Esc", "voltar", ref x, hy); }
        if (alPausa) { G.Rect(0, 0, G.VW, G.VH, G.C(cBlk, .72f)); G.Text(G.big, "PAUSA", TrackX(), G.VH * .3f, .8f, G.C(cHot, 1), 1); G.Text(G.med, "Enter continua", TrackX(), G.VH * .5f, .7f, G.C(cW, 1), 1); G.Text(G.small, alPr.Count > 0 ? "Esc sai. O que você já fez fica guardado." : "Esc sai.", TrackX(), G.VH * .58f, 1.05f, G.C(cW, 1), 1); }
    }

    // ---------- na partida ----------
    static List<double[]> plPts; static double plRate;
    static void TabUndo() { if (plPts == null) return; map.pts = Copia(plPts); map.rate = plRate; if (plDe == plPts) { map.offAt = plAt; plDe = null; } TabRemap(); SaveAlign(false); LogAdd('B', 0, 0, -1); Say("Ajuste desfeito: voltou ao que era no início da partida"); }
    static double sug; static bool sugOk; static readonly List<string> sugT = new List<string>();
    /// Fim da partida: se os toques ficaram todos para o mesmo lado, oferece mover a música inteira. O costume da pessoa é medido numa música local, onde o som não tem dúvida.
    static void Sugere()
    {
        sugOk = false; sugT.Clear(); if (!TabMap || auto_) return; List<double> e = new List<double>(); Dictionary<int, List<double>> g = new Dictionary<int, List<double>>(); for (int i = 0; i < lgN; i++) if (lg_[i].k == 'A') { e.Add(lg_[i].a); int w = (int)(Math.Max(0, lg_[i].c) / 60); if (!g.ContainsKey(w)) g[w] = new List<double>(); g[w].Add(lg_[i].a); } if (e.Count < 80) return;
        double hb; bool tem = Costume(out hb), firme = true; if (map.ouvido) { hb = 0; tem = true; }   // alinhado de ouvido, o costume da pessoa já está dentro do alinhamento
        double m = Casa.Med(e) - hb; foreach (int w in g.Keys) if (g[w].Count >= 12) { double q = Casa.Med(g[w]) - hb; sugT.Add(w + ":00  " + (Math.Abs(q) < 8 ? "certo" : Math.Round(Math.Abs(q)) + (q < 0 ? " ms adiantado" : " ms atrasado"))); if (Math.Abs(q - m) > 25) firme = false; } sugOk = false;     // mover a música por uma partida só não prova nada: a mão segue a tela
    }
    static bool Costume(out double hb)
    {
        hb = 0; try { if (!Directory.Exists(P("dados/partidas"))) return false; string[] fs = Directory.GetFiles(P("dados/partidas"), "*.txt"); Array.Sort(fs); for (int i = fs.Length - 1; i >= 0; i--) { string[] l = File.ReadAllLines(fs[i]); if (l.Length < 4 || l[2] != "mapa arquivo local" || !l[3].StartsWith("atraso salvo " + offLocal + " ms")) continue; List<double> e = new List<double>(); foreach (string x in l) if (x.StartsWith("A;")) e.Add(double.Parse(x.Split(';')[2], Ci)); if (e.Count < 80) continue; hb = Math.Max(-60, Math.Min(60, Casa.Med(e))); return true; } } catch (Exception e) { Log(e.ToString()); } return false;
    }
    static void SugAplica() { ApAbre(); }     // tecla C no resultado
    static void DrawSug(float x, float y) { if (!TabMap || auto_) return; if (sugT.Count > 0) G.TextFit(G.small, "Seus toques por minuto:  " + string.Join("  ·  ", sugT.ToArray()), x, y, 1, G.C(cDim, 1), G.VW - 180); if (map.file == null) G.Text(G.small, "C: o que o jogo aprendeu com as suas partidas", x, y + 34, 1, G.C(cHot, 1)); }

    // ---------- tocador simulado: ouve a música verdadeira, com o atraso do fone, e erra como gente ----------
    public static double ondaA, ondaP = 60; public static int alModo = 10, alPassadas = 1; public static double alMao = 30; static Random aR; static int aK = -1; static double aNext, aEsp; static Et aE; static double aPesA; static bool aFeito; static string alLog = "";
    static double Verd(double s) { s = Torto(s); return simStart + simRate * s + ondaA * Math.Sin(s / ondaP * 6.2831853); }
    static double Fone { get { return double.IsNaN(roboLate) ? 0 : roboLate / 1000; } }
    static double AGa(double ms) { return ms / 1000 * Math.Sqrt(-2 * Math.Log(1 - aR.NextDouble())) * Math.Cos(6.2831853 * aR.NextDouble()); }
    static double AlErro(double s) { return mapA.Map(s) + alDv + offF / 1000 - Verd(s) - Fone; }     // positivo: a nota passa na linha depois do som
    static void AlRobo(bool run)
    {
        if (aR == null) aR = new Random(hum != null ? (int)hum[5] : 1); if (al != aE || alA != aPesA) { aE = al; aPesA = alA; aK = -1; aEsp = T + .3; aFeito = false; } if (T < aEsp) return; if (al == Et.Onde || al >= Et.Propoe) { FRobo(run); return; }
        if (al == Et.Achar || al == Et.Toca)
        {
            bool bt = al == Et.Toca && alModo != 13; double[] q = bt ? alB : alN; if (!run || !AlFirme) { aK = -1; return; } if (aK < 0) { aK = 0; while (aK < q.Length && Verd(q[aK]) + Fone < clock + .1) aK++; aNext = aK < q.Length ? Verd(q[aK]) + Fone + AGa(alMao) - .015 : 1e9; }
            while (aK < q.Length && clock >= aNext) { bool pula = aR.NextDouble() < .12 || !bt && aK > 0 && q[aK] - q[aK - 1] < .13; if (!pula) { OnKey(bt ? 32 : keys[aK % 5], true, false); if (!bt) OnKey(keys[aK % 5], false, false); } if (aR.NextDouble() < .06) alUlt = -9; aK++; if (aK < q.Length) aNext = Verd(q[aK]) + Fone + AGa(alMao) - .015; }
        }
        else if (al == Et.Fino)
        {
            if (!run || !AlFirme || aFeito) return; double e = AlErro(mapA.Inv(alCen)) + AGa(12); if (Math.Abs(e) > .12 && alPr.Count == 0 && alOpI + 1 < alOp.Count) { OnKey('1' + alOpI + 1, true, false); aEsp = T + 1; return; }
            int n = 0; while (Math.Abs(e) > .008 && n++ < 400) { bool s = Math.Abs(e) > .05; if (s) OnKey(0x10, true, false); OnKey(e > 0 ? 0x25 : 0x27, true, true); if (s) OnKey(0x10, false, false); e -= Math.Sign(e) * (s ? .05 : .01); if (Math.Abs(e) < .006) break; } aFeito = true; if (alPr.Count == 0) alLog += string.Format(Ci, "\nassistente: lugar achado em {0} tentativa(s) a mais, {1} opcao(oes), mudanca a mao {2:F0} ms, erro apos ajuste {3:F0} ms", alFalhas, alOp.Count, alDv * 1000, AlErro(mapA.Inv(alCen)) * 1000); OnKey(13, true, false); if (scr == Scr.Alinhar && al == Et.Fino && alAviso) OnKey(13, true, false);
        }
        else if (al == Et.Menu) { int q = alId.IndexOf(alModo == 20 ? 3 : 1); if (alSel != q) OnKey(0x28, true, false); else OnKey(13, true, false); aEsp = T + .1; }
        else if (al == Et.Modo) { int id = alModo == 13 ? 10 : alModo; if (alId[alSel] != id) OnKey(0x28, true, false); else OnKey(13, true, false); aEsp = T + .2; }
        else if (al == Et.Linha)
        {
            int ps = 0; foreach (Toque q in alTp) ps = Math.Max(ps, q.pass + 1); if (ps == 1 && alTr.Count > 0 && !alLog.Contains("1a passada")) alLog += AlResumo("1a passada"); if (ps < alPassadas) { OnKey('2', true, false); return; } if (ps > 1 && !alLog.Contains("2a passada")) alLog += AlResumo("2a passada");
            int r = alTr.FindIndex(q => q.cor == 0); if (r >= 0) { alSel = r; OnKey(13, true, false); } else { alLog += AlResumo("depois de corrigir os vermelhos"); OnKey('C', true, false); }
        }
        else if (al == Et.Prova) { if (!run || !AlFirme) return; double e = AlErro(mapA.Inv(alCen)) + AGa(12); OnKey(Math.Abs(e) < .035 ? 13 : e > 0 ? 0x25 : 0x27, true, false); }
        else if (al == Et.Fim) { alLog += AlResumo("salvo"); roboFim = T; OnKey(13, true, false); }
    }
    static double roboFim;
    static string AlResumo(string nome)
    {
        alDv = al == Et.Fino ? alDv : 0; double[] mx = new double[3]; List<double> e = new List<double>(); double a = alN[0], b = alN[alN.Length - 1]; foreach (double s in alN) { double z = AlErro(s) * 1000; int k = Math.Min(2, (int)((s - a) / (b - a) * 3)); mx[k] = Math.Max(mx[k], Math.Abs(z)); e.Add(Math.Abs(z)); } e.Sort();
        int v = alTr.FindAll(q => q.cor == 2).Count, am = alTr.FindAll(q => q.cor == 1).Count; return string.Format(Ci, "\nassistente {0}: erro das notas mediano {1:F0} p95 {2:F0} ms; maior no comeco {3:F0} meio {4:F0} fim {5:F0} ms; toques {6} pontos a mao {7}; verde/amarelo/vermelho {8}/{9}/{10}; tempo {11:F0} s", nome, e[e.Count / 2], e[(int)(e.Count * .95)], mx[0], mx[1], mx[2], alTp.Count, alPr.Count, v, am, alTr.Count - v - am, T);
    }
}
