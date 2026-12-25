// "O que o jogo aprendeu": tela opcional do resultado. Lê os registros das partidas, mostra onde treinar e, com prova repetida, sugere mudar o mapa.
// Durante a partida nada disto roda. Os mapas originais nunca são escritos: o que a pessoa aceita fica em dados/youtube/<vídeo>.aprendido.txt.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

class Mud { public string data, est; public char tipo; public double s, d; public int lane, nova, k, n; public override string ToString() { return string.Format(CultureInfo.InvariantCulture, "{0};{1};{2};{3:F5};{4};{5};{6:F4};{7};{8}", data, est, tipo, s, lane, nova, d, k, n); } }

partial class YtMap
{
    /// ativa = vale no mapa; mantida = vale e a pessoa já confirmou depois da medida; desfeita e recusada ficam só no histórico
    public static List<Mud> Mudancas(string f) { List<Mud> o = new List<Mud>(); if (f != null && File.Exists(f)) foreach (string l in File.ReadAllLines(f)) { string[] a = l.Split(';'); if (a.Length < 9) continue; o.Add(new Mud { data = a[0], est = a[1], tipo = a[2][0], s = double.Parse(a[3], I), lane = int.Parse(a[4]), nova = int.Parse(a[5]), d = double.Parse(a[6], I), k = int.Parse(a[7]), n = int.Parse(a[8]) }); } return o; }
    void Aprendido(string align)
    {
        if (string.IsNullOrEmpty(align) || !align.EndsWith(".alinhamento.txt")) return; bool mexeu = false;
        foreach (Mud m in Mudancas(align.Replace(".alinhamento.txt", ".aprendido.txt")))
        {
            if (m.est != "ativa" && m.est != "mantida") continue; int i = raw.FindIndex(x => Math.Abs(x.t - m.s) < .001 && x.lane == m.lane); if (i < 0) continue; Note n = raw[i];
            if (m.tipo == 'C') { if (raw.Exists(x => Math.Abs(x.t - m.s) < .001 && x.lane == m.nova)) continue; n.lane = m.nova; } else if (m.tipo == 'M') n.t = m.s + m.d; else continue; raw[i] = n; mexeu = true;
        }
        if (!mexeu) return; int[] o = new int[raw.Count]; for (int i = 0; i < o.Length; i++) o[i] = i; Array.Sort(o, (x, y) => raw[x].t != raw[y].t ? raw[x].t.CompareTo(raw[y].t) : raw[x].lane != raw[y].lane ? raw[x].lane.CompareTo(raw[y].lane) : x.CompareTo(y)); List<Note> r = new List<Note>(); List<double> w = new List<double>(); foreach (int i in o) { r.Add(raw[i]); w.Add(wt[i]); } raw = r; wt = w;
    }
}

static unsafe partial class Game
{
    class ApIt { public char t; public string a, b; public ESug s; public Mud m; }     // t: T treinar, C/M sugestão, S setas, A convite para alinhar, V medida depois da mudança, H histórico
    static readonly List<ApIt> apL = new List<ApIt>(); static int apSel, apN, apVolta, apOk, apTot, apMelhor; static string apTit = "", apBem = "", apFim = ""; static ApIt apX; static Chart apCh, apAlt, apOrig; static bool apVer; static readonly HashSet<int> apHit = new HashSet<int>();
    const string FL = "ASJKL"; static string ApFile { get { return YF(Vid + ".aprendido.txt"); } }
    static string ApDia(string f) { return f.Length > 15 ? f.Substring(0, 15) : f; }     // yyyyMMdd_HHmmss
    static string Vz(int k, int n) { return k + " de " + n + (n == 1 ? " partida" : " partidas"); }

    static void ApAbre()
    {
        if (!TabMap || map.file != null || auto_) return; mapA = map; alSalvo = true; alPausa = false; apOrig = ch; fVel = 1; try { ApCalc(); } catch (Exception e) { Log(e.ToString()); Say("Não consegui ler as partidas"); return; } apSel = 0; al = Et.ApLista; scr = Scr.Alinhar; Audio.Sfx(Audio.sOk);
    }
    static void ApCalc()
    {
        apL.Clear(); apBem = apFim = ""; Note[] nn = mapA.nom[diff].notes; int n = nn.Length; double[] s = new double[n]; int[] la = new int[n]; for (int i = 0; i < n; i++) { s[i] = nn[i].t; la[i] = nn[i].lane; }
        List<Mud> mu = YtMap.Mudancas(P(ApFile)); List<EPart> todas = new List<EPart>(), int_ = new List<EPart>(); string[] fs_ = Directory.Exists(P("dados/partidas")) ? Directory.GetFiles(P("dados/partidas"), "*_yt_" + Vid + ".txt") : new string[0]; Array.Sort(fs_, StringComparer.Ordinal);
        for (int q = Math.Max(0, fs_.Length - 40); q < fs_.Length; q++)
        {
            EPart p = Estudo.Le(Path.GetFileName(fs_[q]), File.ReadAllLines(fs_[q]), s, la); if (p.dif != diff || p.julg < 30) continue; todas.Add(p); if (p.julg >= .6 * n) int_.Add(p);
        }
        apN = int_.Count; EPart u = int_.Count > 0 ? int_[int_.Count - 1] : null; if (u != null) { double md = 0; for (int i = 0; i < int_.Count - 1; i++) md += int_[i].Pct; apTit = Vz(apN, apN).Replace(apN + " de ", "") + " em " + dn[diff] + ". A última: " + u.Pct.ToString("F1", CultureInfo.GetCultureInfo("pt-BR")) + "%" + (apN > 1 ? ". Média das outras: " + (md / (apN - 1)).ToString("F1", CultureInfo.GetCultureInfo("pt-BR")) + "%." : "."); double a0 = -1, z0 = -1; int j = 0, er = 0; for (int i = 0; i < n; i++) { if (u.r[i] == 2) er++; while (er * 50 > i - j + 1 && j <= i) { if (u.r[j] == 2) er--; j++; } if (j <= i && u.r[i] != 0 && s[i] - s[j] > z0 - a0) { a0 = s[j]; z0 = s[i]; } } if (z0 - a0 > 12) apBem = "Foi bem: de " + Clk(mapA.Map(a0)) + " a " + Clk(Math.Min(mapA.Map(z0), mapA.dur > 0 ? mapA.dur : 1e9)) + " você quase não errou."; } else apTit = "Ainda não há partida inteira em " + dn[diff] + ".";
        // o que já foi mudado: a nota só conta com partidas de depois
        List<ApIt> sug_ = new List<ApIt>(); foreach (Mud m in mu)
        {
            if (m.tipo == 'S') continue; double st = m.est == "ativa" || m.est == "mantida" ? m.tipo == 'M' ? m.s + m.d : m.s : m.s; int ln = (m.est == "ativa" || m.est == "mantida") && m.tipo == 'C' ? m.nova : m.lane, i = -1; for (int k = 0; k < n; k++) if (Math.Abs(s[k] - st) < .002 && la[k] == ln) i = k; if (i < 0) continue; int nj = 0, np = 0;
            foreach (EPart p in todas) if (string.CompareOrdinal(ApDia(p.nome), m.data) > 0) { if (p.r[i] > 0) nj++; if (p.r[i] == 2) np++; } else p.r[i] = 0;
            if (m.est == "ativa" && nj >= 3 && np * m.n >= m.k * nj) sug_.Add(new ApIt { t = 'V', m = m, a = "A mudança em " + Clk(mapA.Map(st)) + " não ajudou. Voltar atrás?", b = "Antes você perdia " + Vz(m.k, m.n) + ". Depois, " + Vz(np, nj) + "." });
        }
        if (diff == 3) foreach (ESug e in Estudo.Notas(s, la, todas))
            {
                if (e.tipo == 'C' && Array.Exists(nn, x => Math.Abs(x.t - e.s) < .001 && x.lane == e.nova)) continue; string em = Clk(mapA.Map(e.s)); if (sug_.Count >= 3) break;
                sug_.Add(new ApIt { t = e.tipo, s = e, a = e.tipo == 'C' ? em + ": trocar a nota " + FL[e.lane] + " por " + FL[e.nova] + "?" : em + ": a nota " + FL[e.lane] + " " + Ms(e.d) + "?", b = "Você " + (e.tipo == 'C' ? "apertou " + FL[e.nova] + " no lugar dela" : "apertou nesse outro tempo") + " em " + Vz(e.k, e.n) + "." });
            }
        ESug ar = Estudo.Setas(todas.FindAll(p => string.CompareOrdinal(ApDia(p.nome), ApUltS(mu)) > 0 && ApMesmo(p)), v => mapA.Inv(v)); if (ar != null && sug_.Count < 3) { string em = Clk(mapA.Map(ar.s)); if (Math.Abs(ar.d) <= .05) sug_.Add(new ApIt { t = 'S', s = ar, a = "Mudar o tempo a partir de " + em + "?", b = "Você moveu as notas para " + Ms(ar.d) + " ali em " + Vz(ar.k, ar.n) + ". O começo volta ao que era." }); else sug_.Add(new ApIt { t = 'A', s = ar, a = em + ": aqui vale refazer o alinhamento", b = "Suas setas mudaram " + Math.Round(Math.Abs(ar.d) * 1000) + " ms ali em " + Vz(ar.k, ar.n) + ". É muito para eu mexer sozinho." }); }
        apL.AddRange(sug_); foreach (ESug t in Estudo.Trechos(s, int_.FindAll(p => int_.IndexOf(p) >= int_.Count - 5), 3)) apL.Add(new ApIt { t = 'T', s = t, a = "Treinar de " + Clk(mapA.Map(t.a)) + " a " + Clk(mapA.Map(t.z)), b = "Você perdeu " + Math.Round(100.0 * t.k / t.n) + "% das notas daqui. Toca em laço, mais devagar." });
        for (int i = mu.Count - 1; i >= 0 && apL.Count < 7; i--) if (mu[i].est == "ativa" || mu[i].est == "mantida") apL.Add(new ApIt { t = 'H', m = mu[i], a = "Mudança feita: " + ApDesc(mu[i]), b = "Z desfaz." });
        if (sug_.Count == 0) { int falta = 4 - todas.Count; apFim = falta > 0 && diff == 3 ? "Nada a mudar no mapa por enquanto. Com mais " + falta + (falta == 1 ? " partida" : " partidas") + " eu consigo avaliar as notas." : mu.Count > 0 ? "Nenhuma outra mudança a sugerir agora." : "Nada a mudar no mapa: seus erros não se repetem do mesmo jeito em nenhuma nota."; }
    }
    /// a partida foi jogada com este alinhamento, a menos de a música inteira ter andado? Só então as setas dela dizem algo sobre ele
    static bool ApMesmo(EPart p) { List<double[]> a = p.pts, b = mapA.pts; if (a.Count != b.Count || a.Count == 0) return false; double d = b[0][1] - a[0][1]; for (int i = 0; i < a.Count; i++) if (Math.Abs(a[i][0] - b[i][0]) > .002 || Math.Abs(b[i][1] - a[i][1] - d) > .002) return false; return true; }
    static string ApUltS(List<Mud> mu) { string x = ""; foreach (Mud m in mu) if (m.tipo == 'S' && string.CompareOrdinal(m.data, x) > 0) x = m.data; return x; }
    static string ApDesc(Mud m) { string em = Clk(mapA.Map(m.s)); return m.tipo == 'C' ? em + ", nota " + FL[m.lane] + " virou " + FL[m.nova] : m.tipo == 'M' ? em + ", nota " + FL[m.lane] + " " + Ms(m.d) : "tempo a partir de " + em; }

    // ---------- aceitar, recusar, desfazer ----------
    static void ApGrava(List<Mud> l) { Guarda(ApFile, "anteriores"); Write(ApFile, string.Join("\n", l.ConvertAll(x => x.ToString()).ToArray()) + "\n"); }
    static string ApVersao(List<Mud> l) { string t = ""; foreach (Mud m in l) if ((m.est == "ativa" || m.est == "mantida") && m.tipo != 'S') t += m.tipo + m.s.ToString("F4", Ci) + m.lane + m.nova + m.d.ToString("F3", Ci); return t == "" ? "original" : Marca_(t); }
    /// cada versão do mapa tem o seu recorde: o da versão que sai fica guardado com o nome dela, e volta se ela voltar
    static void ApRecorde(string de, string para)
    {
        if (de == para) return; for (int d = 0; d < 4; d++) { string b = songs[cur].id + ":guitarra", k = b + "|" + d, g = b + "@" + de + "|" + d, v = b + "@" + para + "|" + d; Rec r; if (recs.TryGetValue(k, out r)) { recs[g] = r; recs.Remove(k); } if (recs.TryGetValue(v, out r)) { recs[k] = r; recs.Remove(v); } } SaveRecs();
    }
    static void ApResp(ApIt x, bool sim)
    {
        List<Mud> l = YtMap.Mudancas(P(ApFile)); string v0 = ApVersao(l), agora = DateTime.Now.ToString("yyyyMMdd_HHmmss", Ci);
        if (x.t == 'V') { Mud m = l.Find(q => q.data == x.m.data && q.tipo == x.m.tipo && q.s == x.m.s); if (m == null) return; m.est = sim ? "desfeita" : "mantida"; if (sim) m.data = agora; Say(sim ? "Voltou ao que era" : "Certo, a mudança fica"); }
        else if (x.t == 'C' || x.t == 'M' || x.t == 'S')
        {
            l.Add(new Mud { data = agora, est = sim ? "ativa" : "recusada", tipo = x.t, s = x.s.s, lane = x.s.lane, nova = x.s.nova, d = x.s.d, k = x.s.k, n = x.s.n }); if (sim && x.t == 'S') { try { File.Copy(P(AFile(mapA)), P(YF(Vid + ".aprendido_" + agora + ".txt")), true); } catch (Exception e) { Log(e.ToString()); Say("Não consegui guardar a cópia. Nada mudou"); return; } mapA.Shift(-x.s.d); mapA.Anchor(x.s.s, x.s.d, true); mapA.BuildTab(); map = mapA; SaveAlign(true); }
            Say(sim ? "Feito. Vale a partir da próxima partida. Z desfaz" : "Ficou como estava. Só volto a isso com partidas novas");
        }
        else return; ApGrava(l); ApRecarrega(v0, l);
    }
    static void ApDesfaz(Mud x)
    {
        List<Mud> l = YtMap.Mudancas(P(ApFile)); string v0 = ApVersao(l); Mud m = l.Find(q => q.data == x.data && q.tipo == x.tipo && q.s == x.s); if (m == null) return;
        if (m.tipo == 'S') { string c = P(YF(Vid + ".aprendido_" + m.data + ".txt")); if (!File.Exists(c)) { Say("A cópia não está mais aqui"); return; } YtMap k = new YtMap(); k.nom = mapA.nom; k.end = mapA.end; k.ReadAlign(c); k.Shift(-m.d); k.Anchor(m.s, m.d, true); bool igual = k.pts.Count == mapA.pts.Count; for (int i = 0; igual && i < k.pts.Count; i++) igual = Math.Abs(k.pts[i][1] - mapA.pts[i][1]) < .001; if (!igual) { Say("O alinhamento mudou depois disso. Use Desfazer no menu do vídeo"); return; } Guarda(AFile(mapA), "anteriores"); Write(AFile(mapA), File.ReadAllText(c)); }
        m.est = "desfeita"; m.data = DateTime.Now.ToString("yyyyMMdd_HHmmss", Ci); ApGrava(l); Say("Desfeito"); ApRecarrega(v0, l);
    }
    /// o mapa novo entra na próxima partida; o resultado que está na tela continua sendo o da partida jogada
    static void ApRecarrega(string v0, List<Mud> l) { ApRecorde(v0, ApVersao(l)); YtMap m = TryTab(); if (m != null) { mapT = mapA = map = m; charts = m.charts; } int q = apSel; ApCalc(); apSel = Math.Max(0, Math.Min(q, apL.Count - 1)); Audio.Sfx(Audio.sOk); }

    // ---------- laço ----------
    static void ApLaco(ApIt x)
    {
        apX = x; fVel = x.t == 'T' ? .75 : 1; double a = x.t == 'T' ? x.s.a : x.s.s - 3, z = x.t == 'T' ? x.s.z : x.s.s + 2.5; Chart c = mapA.charts[diff]; apCh = new Chart(); apCh.notes = (Note[])c.notes.Clone(); apCh.beats = c.beats; apAlt = null;
        if (x.t == 'C' || x.t == 'M') { apAlt = new Chart(); apAlt.notes = (Note[])c.notes.Clone(); apAlt.beats = c.beats; double v = mapA.Map(x.s.s); int i = Array.FindIndex(apAlt.notes, q => Math.Abs(q.t - v) < .002 && q.lane == x.s.lane); if (i < 0) { Say("Não achei essa nota"); return; } if (x.t == 'C') apAlt.notes[i].lane = x.s.nova; else { apAlt.notes[i].t = mapA.Map(x.s.s + x.s.d); Array.Sort(apAlt.notes, (p, q) => p.t.CompareTo(q.t)); } }
        apVer = apAlt != null; ch = apVer ? apAlt : apCh; apVolta = 1; apMelhor = 0; apHit.Clear(); apOk = 0; double va = mapA.Map(a), vz = mapA.Map(z); apTot = 0; foreach (Note q in ch.notes) if (q.t >= va && q.t <= vz) apTot++; Yt.Volume(Audio.mute ? 0 : Audio.songVol); al = Et.ApToca; AlGo(va, vz + .3);
    }
    static void ApPassou() { apMelhor = Math.Max(apMelhor, apOk); apOk = 0; apHit.Clear(); apVolta++; }
    static void ApToque(int l)
    {
        press[l] = 1; double t = AlNow, b = Win; int k = -1; for (int i = 0; i < ch.notes.Length; i++) { Note q = ch.notes[i]; if (q.lane != l || q.t < alA || q.t > alZ || apHit.Contains(i)) continue; double d = Math.Abs(q.t - t); if (d < b) { b = d; k = i; } } if (k < 0) return; apHit.Add(k); apOk++; flash[l] = 1;
    }
    static void ApSaiLaco() { Yt.Pause(); Yt.Rate(1); alPausa = false; ch = apOrig; for (int i = 0; i < 5; i++) down[i] = false; al = Et.ApLista; }

    // ---------- teclas e desenho ----------
    static void ApTecla(int vk, bool rep)
    {
        bool ent = vk == 13 && !rep, esc = vk == 27 && !rep;
        if (al == Et.ApToca)
        {
            if (esc) ApSaiLaco(); else if (vk == 'V' && !rep) { FVel(); apHit.Clear(); apOk = 0; AlGo(alA, alZ); } else if (apAlt != null && vk == 0x20 && !rep) { apVer = !apVer; ch = apVer ? apAlt : apCh; apHit.Clear(); apOk = 0; } else if (apAlt != null && (ent || vk == 'N' && !rep)) { ApIt y = apX; ApSaiLaco(); ApResp(y, ent); }
            return;
        }
        ApIt x = apL.Count > 0 ? apL[apSel] : null; if (esc) { Audio.Sfx(Audio.sBack); scr = Scr.Result; return; } if (x == null) return;
        if (vk == 0x26) { apSel = (apSel + apL.Count - 1) % apL.Count; Audio.Sfx(Audio.sMove); } else if (vk == 0x28) { apSel = (apSel + 1) % apL.Count; Audio.Sfx(Audio.sMove); }
        else if (ent) { if (x.t == 'T' || x.t == 'C' || x.t == 'M') ApLaco(x); else if (x.t == 'S' || x.t == 'V') ApResp(x, true); else if (x.t == 'A') { map = null; mapT = mapA; AlAbre(); } }
        else if (vk == 'N' && !rep && "CMSV".IndexOf(x.t) >= 0) ApResp(x, false); else if (vk == 'Z' && !rep && x.t == 'H') ApDesfaz(x.m);
    }
    static void DrawAp()
    {
        float x = 90, hy = G.VH - 84, w = Vx - 130;
        if (al == Et.ApToca)
        {
            AlNotas(false); float vx = Vx + 60, y = Vy + Vh + 28, vw = Vw - 60; G.TextFit(G.small, songs[cur].title, 56, 34, 1, G.C(cW, .95f), G.VW - 620); G.Text(G.small, apX.t == 'T' ? "TREINO EM LAÇO" : "OUÇA E VEJA ANTES DE DECIDIR", vx, y, 1, G.C(cOr, 1)); G.TextFit(G.med, apX.a, vx, y + 30, .62f, G.C(cHot, 1), vw);
            if (apX.t == 'T') { G.Text(G.med, tb.Z().S("Acertou ").I(apOk).S(" de ").I(apTot), vx, y + 92, .62f, G.C(cW, 1)); G.Text(G.small, tb.Z().S("Volta ").I(apVolta).S(".  Melhor: ").I(Math.Max(apMelhor, apOk)), vx, y + 140, 1, G.C(cDim, 1)); }
            else { G.TextFit(G.small, apX.b, vx, y + 84, 1, G.C(cW, .95f), vw); G.TextFit(G.small, apVer ? "Na pista: com a mudança." : "Na pista: como está hoje.", vx, y + 118, 1, G.C(cHot, 1), vw); G.TextFit(G.small, "Se a nota de hoje bate com o som, recuse.", vx, y + 152, 1, G.C(cW, .95f), vw); }
            G.TextFit(G.small, "Velocidade: " + FVelT + (frozen ? ".  " + Waiting() : "."), vx, y + 188, 1, G.C(cDim, 1), vw); x = Vx + 96; if (apX.t != 'T') { Hint("Espaço", "comparar", ref x, hy - 50); Hint("V", "velocidade", ref x, hy - 50); x = Vx + 96; Hint("Enter", "aceitar", ref x, hy); Hint("N", "recusar", ref x, hy); } else Hint("V", "velocidade", ref x, hy); Hint("Esc", "voltar", ref x, hy); return;
        }
        w = G.VW - 180; G.TextFit(G.small, songs[cur].title, 90, 34, 1, G.C(cDim, 1), w); G.Text(G.med, "O que o jogo aprendeu", 90, 74, 1, G.C(cHot, 1)); G.TextFit(G.small, apTit, 90, 150, 1, G.C(cW, .95f), w); float yy = 186; if (apBem != "") { G.TextFit(G.small, apBem, 90, yy, 1, G.C(cW, .95f), w); yy += 36; } if (apFim != "") { G.TextFit(G.small, apFim, 90, yy, 1, G.C(cHot, 1), w); yy += 36; } yy += 18;
        if (apL.Count > 0) { Panel(90, yy, w, apL.Count * 88 + 16); for (int i = 0; i < apL.Count; i++) { bool z = i == apSel; float a = yy + 8 + i * 88; if (z) G.RectH(94, a, w - 4, 84, G.C(cOr, .5f), G.C(cOr, .05f)); G.TextFit(G.small, apL[i].a, 122, a + 10, 1.12f, G.C(z ? cW : Col.Mix(cDim, cW, .5f), 1), w - 64); G.TextFit(G.small, apL[i].b, 122, a + 46, .95f, G.C(z ? cHot : cDim, 1), w - 64); } }
        if (apL.Count > 0) { char t = apL[apSel].t; if (apL.Count > 1) Hint("↑↓", "escolher", ref x, hy); if (t == 'T') Hint("Enter", "treinar", ref x, hy); else if (t == 'C' || t == 'M') { Hint("Enter", "ouvir e ver", ref x, hy); Hint("N", "recusar", ref x, hy); } else if (t == 'S') { Hint("Enter", "aceitar", ref x, hy); Hint("N", "recusar", ref x, hy); } else if (t == 'V') { Hint("Enter", "voltar atrás", ref x, hy); Hint("N", "deixar a mudança", ref x, hy); } else if (t == 'A') Hint("Enter", "alinhar música", ref x, hy); else if (t == 'H') Hint("Z", "desfazer", ref x, hy); } Hint("Esc", "voltar ao resultado", ref x, hy);
    }
}
