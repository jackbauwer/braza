// Mapa que segue a guitarra: notas em tempo de partitura, levadas ao tempo do vídeo por pontos de ajuste.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

partial class YtMap
{
    public bool tab; public string file, vid; public bool twin; public double end; public int markBeat = 32; public string markText = "a guitarra pesada entra"; public double inicio = double.NaN, bpm; public List<double[]> pts = new List<double[]>(); public double rate = 1; public bool travado, ouvido, livreSalvo; public double livre = double.PositiveInfinity; public List<double[]> outro = new List<double[]>(); public int offAt; public double[] nomBeats, stops; public Chart[] nom; List<double> wt = new List<double>();
    static readonly double[] tabGap = { .58, .29, .14, .07 };

    public static YtMap LoadTab(string file, string align)
    {
        if (!File.Exists(file)) return null; YtMap m = new YtMap(); m.tab = true; List<double> b = new List<double>();
        foreach (string l in File.ReadAllLines(file))
        {
            string[] a = l.Split(' '); if (a[0] == "fim") m.end = double.Parse(a[1], I); else if (a[0] == "marco") { m.markBeat = int.Parse(a[1], I); if (a.Length > 2) m.markText = l.Substring(l.IndexOf(' ', 6) + 1); } else if (a[0] == "inicio") m.inicio = double.Parse(a[1], I); else if (a[0] == "bpm") m.bpm = double.Parse(a[1], I); else if (a[0] == "ajustes") { m.stops = new double[a.Length - 1]; for (int q = 1; q < a.Length; q++) m.stops[q - 1] = double.Parse(a[q], I); } else if (a[0] == "batida") b.Add(double.Parse(a[1], I));
            else if (a[0] == "nota") { m.raw.Add(new Note { t = double.Parse(a[1], I), dur = float.Parse(a[2], I), lane = int.Parse(a[3], I), phrase = -1 }); m.wt.Add(double.Parse(a[4], I)); }
        }
        m.Aprendido(align); string tr = file.Replace(".guitarra.txt", ".trechos.txt"); if (tr != file && File.Exists(tr)) foreach (string l in File.ReadAllLines(tr)) { string[] a = l.Split(' '); if (a[0] == "livre") m.livre = double.Parse(a[1], I); else if (a[0] == "outro") m.outro.Add(new[] { double.Parse(a[1], I), double.Parse(a[2], I) }); }
        m.nomBeats = b.ToArray(); m.nom = new Chart[4]; for (int d = 0; d < 4; d++) m.nom[d] = m.TabLevel(d);
        m.ReadAlign(align); if (m.pts.Count == 0 && !double.IsNaN(m.inicio)) m.pts.Add(new[] { 0, m.inicio });   // o mapa já diz em que segundo do vídeo ele começa
        if (m.pts.Count > 0) m.BuildTab(); return m;
    }
    public void ReadAlign(string align)
    {
        YtMap m = this; m.travado = m.ouvido = m.livreSalvo = false; if (File.Exists(align)) foreach (string l in File.ReadAllLines(align)) { string[] a = l.Split(' '); if (a[0] == "ponto") m.pts.Add(new[] { double.Parse(a[1], I), double.Parse(a[2], I) }); else if (a[0] == "ritmo") m.rate = double.Parse(a[1], I); else if (a[0] == "duracao") m.dur = double.Parse(a[1], I); else if (a[0] == "travado") m.travado = true; else if (a[0] == "ouvido") m.ouvido = true; else if (a[0] == "livre") { m.livre = double.Parse(a[1], I); m.livreSalvo = true; } else if (a[0] == "atraso") m.offAt = int.Parse(a[1], I); }
    }
    /// Música em arquivo: as batidas do jogador encaixam no ritmo das notas; na dúvida, o vídeo começa junto com o arquivo.
    public bool AlignFile(List<double> tp)
    {
        Note[] a = nom[1].notes, b = nom[3].notes; double best = 0, second = 0, at = 0; List<double[]> all = new List<double[]>();
        for (double d = -30; d <= 30; d += .01)
        {
            double s = 0; foreach (double t in tp) s += Math.Max(Hit(a, t - d), .6 * Hit(b, t - d)); s *= 1 - .05 * Math.Min(1, Math.Abs(d)) - .005 * Math.Abs(d); all.Add(new[] { d, s }); if (s > best) { best = s; at = d; }
        }
        if (best < tp.Count * .45) return false; foreach (double[] x in all) if (Math.Abs(x[0] - at) > .15 && x[1] > second) second = x[1]; twin = second > best * .9;
        List<double> e = new List<double>(); foreach (double t in tp) { double q = 9; foreach (Note n in b) { double z = t - at - n.t; if (Math.Abs(z) < Math.Abs(q)) q = z; } if (Math.Abs(q) < .09) e.Add(q); }
        if (e.Count > 3) { e.Sort(); at += e[e.Count / 2]; } rate = 1; pts.Clear(); double m = tp[tp.Count / 2] - at; pts.Add(new[] { m, m + at }); return true;
    }
    static double Hit(Note[] n, double t) { int lo = 0, hi = n.Length; while (lo < hi) { int m = (lo + hi) / 2; if (n[m].t < t) lo = m + 1; else hi = m; } double d = 9; if (lo < n.Length) d = n[lo].t - t; if (lo > 0) d = Math.Min(d, t - n[lo - 1].t); d /= .04; return Math.Exp(-.5 * d * d); }
    public string AlignText() { string s = "BRASA alinhamento\nversao 2\n" + (file != null ? "arquivo " + file + "\n" : "") + "duracao " + dur.ToString("F3", I) + "\nritmo " + rate.ToString("F6", I) + "\n" + (travado ? "travado 1\natraso " + offAt + "\n" : "") + (ouvido ? "ouvido 1\n" : "") + (livreSalvo ? "livre " + livre.ToString("F4", I) + "\n" : ""); foreach (double[] p in pts) s += "ponto " + p[0].ToString("F4", I) + " " + p[1].ToString("F4", I) + "\n"; return s; }

    /// partitura -> vídeo
    public double Map(double s)
    {
        int n = pts.Count; if (n == 0) return s; if (n == 1 || s <= pts[0][0]) return pts[0][1] + (s - pts[0][0]) * rate; int i = 1; while (i < n - 1 && s > pts[i][0]) i++; double[] a = pts[i - 1], b = pts[i];
        double sl = (b[1] - a[1]) / (b[0] - a[0]); if (s > b[0]) sl = rate; return b[1] + (s - b[0]) * sl;
    }
    public double Inv(double v) { double lo = -60, hi = end + 60; for (int i = 0; i < 48; i++) { double m = (lo + hi) / 2; if (Map(m) < v) lo = m; else hi = m; } return (lo + hi) / 2; }
    public void Shift(double d) { foreach (double[] p in pts) p[1] += d; }
    /// desloca o mapa em d segundos da altura s em diante (frente) ou só ali; antes disso a mudança entra aos poucos, sem salto
    public void Anchor(double s, double d, bool frente)
    {
        double v = Map(s) + d; if (frente) foreach (double[] p in pts) if (p[0] > s) p[1] += d; pts.RemoveAll(p => Math.Abs(p[0] - s) < 8); pts.Add(new[] { s, v }); pts.Sort((x, y) => x[0].CompareTo(y[0]));
        for (int i = 1; i < pts.Count; i++) if (pts[i][1] - pts[i - 1][1] < .5 * (pts[i][0] - pts[i - 1][0])) { pts.RemoveAt(pts[i][0] == s ? i - 1 : i); i = 0; }
    }
    /// novas batidas no meio da música: acerta a fase pela batida mais próxima
    public bool AlignHere(List<double> tp)
    {
        List<double> e = new List<double>(); foreach (double t in tp) { double b = 9; foreach (double x in nomBeats) { double q = t - Map(x); if (Math.Abs(q) < Math.Abs(b)) b = q; } if (Math.Abs(b) < .3) e.Add(b); }
        if (e.Count < 6) return false; e.Sort(); double m = e[e.Count / 2]; if (e[e.Count * 3 / 4] - e[e.Count / 4] > .09) return false; Anchor(Inv(tp[tp.Count / 2]), m, true); return true;
    }
    public void BuildTab() { charts = new Chart[4]; for (int d = 0; d < 4; d++) { Chart c = new Chart(); c.notes = (Note[])nom[d].notes.Clone(); c.beats = new double[nomBeats.Length]; c.phrases = nom[d].phrases; c.phraseCount = nom[d].phraseCount; charts[d] = c; Remap(c, d); } }
    public void Remap(Chart c, int d) { Note[] o = nom[d].notes; for (int i = 0; i < o.Length; i++) { double t = Map(o[i].t); c.notes[i].t = t; c.notes[i].dur = o[i].dur > 0 ? (float)(Map(o[i].t + o[i].dur) - t) : 0; } for (int i = 0; i < nomBeats.Length; i++) c.beats[i] = Map(nomBeats[i]); }
    Chart TabLevel(int d)
    {
        List<int> on = new List<int>(); for (int i = 0; i < raw.Count; i++) if (i == 0 || raw[i].t - raw[i - 1].t > .001) on.Add(i); int n = on.Count; bool[] keep = new bool[n]; int[] ord = new int[n]; double[] w = new double[n];
        for (int i = 0; i < n; i++) { ord[i] = i; double g = i > 0 ? raw[on[i]].t - raw[on[i - 1]].t : 2; w[i] = wt[on[i]] + Math.Min(1, raw[on[i]].dur) * .8 + (g > .4 ? .7 : 0); }
        Array.Sort(ord, (x, y) => w[x] != w[y] ? w[y].CompareTo(w[x]) : x.CompareTo(y));
        foreach (int i in ord) { if (d == 2 && w[i] <= 0) continue; double t = raw[on[i]].t; bool ok = true; for (int j = i - 1; j >= 0 && t - raw[on[j]].t < tabGap[d]; j--) if (keep[j]) ok = false; for (int j = i + 1; j < n && raw[on[j]].t - t < tabGap[d]; j++) if (keep[j]) ok = false; keep[i] = ok; }
        List<Note> o = new List<Note>(); for (int i = 0; i < n; i++) { if (!keep[i]) continue; int e = i + 1 < n ? on[i + 1] : raw.Count, c = 0, used = 0, max = d == 0 ? 1 : 2; for (int k = on[i]; k < e && c < max; k++) { Note q = raw[d == 0 ? e - 1 - (k - on[i]) : k]; if (d < 2) q.lane = (int)Math.Round(q.lane * (nl[d] - 1) / 4.0); if ((used & 1 << q.lane) != 0) continue; used |= 1 << q.lane; o.Add(q); c++; } }
        Chart ch = new Chart(); ch.notes = o.ToArray(); ch.beats = nomBeats; ch.Finish(); return ch;
    }
}

static unsafe partial class Game
{
    static YtMap mapT, mapF, mapA; static string fileRel; static int pickI; static bool tabAlign; public static double simStart = double.NaN, simRate = 1; static int simK;
    static bool TabMap { get { return yt && map != null && map.tab; } }
    static string TabFile { get { return Path.Combine(dir, "mapas/" + Vid + ".guitarra.txt"); } } static string AlignFile { get { return YF(Vid + (map != null && map.file != null ? ".arquivo.txt" : ".alinhamento.txt")); } }
    static YtMap TryTab() { try { return YtMap.LoadTab(TabFile, P(YF(Vid + ".alinhamento.txt"))); } catch (Exception e) { Log(e.ToString()); Say("O mapa da guitarra está com defeito"); return null; } }
    static double bakAt = -999;
    /// o .bak guarda como estava antes do último ajuste; toques seguidos em ↑ ↓ contam como um só
    static void SaveAlign(bool novo) { try { if (File.Exists(P(AlignFile)) && (novo || T - bakAt > 60)) { bakAt = T;  File.Copy(P(AlignFile), P(AlignFile + ".bak"), true); } } catch (Exception e) { Log(e.ToString()); } if (Yt.Duration > 0) map.dur = Yt.Duration; Write(AlignFile, map.AlignText()); }
    static void StartAlign(YtMap m) { mapA = m; StartTap(); tabAlign = true; simK = 0; }
    static void Mark() { if (frozen) return; if (tapL.Count < 12) { Say("Antes, bata Espaço no tempo por 12 vezes ou mais"); return; } if (!mapA.AlignFile(tapL)) { Say("Não consegui alinhar com essas batidas. Tente de novo"); StartAlign(mapA); return; } map = mapA; map.dur = Yt.Duration; map.BuildTab(); SaveAlign(true); tabAlign = false; PlayMap(map); double df = map.end - Yt.Duration; Say(Math.Abs(df) > 5 ? "O arquivo tem " + Math.Round(Math.Abs(df)) + (df > 0 ? " s a mais" : " s a menos") + " que o vídeo. Pode ser outra versão" : "Alinhado. Uma batida fora? PageUp ou PageDown"); }
    /// muda o mapa durante a partida sem mexer no que já foi tocado
    static void TabRemap()
    {
        double t = Now_; Note[] old = (Note[])N.Clone(); map.Remap(ch, diff); for (int i = 0; i < N.Length; i++) if (st[i] != 0) N[i] = old[i]; else if (N[i].t < t - .02) { st[i] = 1; skipped++; if (N[i].phrase >= 0) broken[N[i].phrase] = true; }
        first = 0; autoI = 0; while (autoI < N.Length && st[autoI] != 0) autoI++; for (int d = 0; d < 4; d++) if (d != diff) map.Remap(map.charts[d], d); nDev = iDev = 0; lastNoteEnd = N[N.Length - 1].t + N[N.Length - 1].dur; endT = Math.Min(map.dur > 0 ? map.dur - .2 : 1e9, lastNoteEnd + 5);
    }
    static int plAt; static List<double[]> plDe;     // o atraso de referência no começo da partida, para o Backspace
    static void TabShift(double s, bool bat) { map.Shift(s); if (map.travado && Math.Abs(map.offAt - offMs) > FONEMIN) { plAt = map.offAt; plDe = plPts; map.offAt = offMs; }     /* acertada com as setas no atraso de agora: a pergunta do fone não pode mover de novo */ LogAdd(bat ? 'B' : 'M', s * 1000, 0, -1); TabRemap(); SaveAlign(false); double tot = plPts != null && plPts.Count > 0 ? map.pts[0][1] - plPts[0][1] : s; Say("Música inteira " + Ms(tot) + (Math.Abs(tot) > .0005 ? ". Salvo. Backspace desfaz" : "")); }
    static double TabBeat { get { return (map.nomBeats.Length > 1 ? map.nomBeats[1] - map.nomBeats[0] : .6) * map.rate; } }

    static string Clk(double v) { int s = (int)v; return s / 60 + ":" + (s % 60).ToString("00"); }
    static string AFile(YtMap m) { return YF(Vid + (m.file != null ? ".arquivo.txt" : ".alinhamento.txt")); }
    static bool CanUndo { get { return mapT != null && File.Exists(P(AFile(mapT) + ".bak")); } }
    static double undoT = -99; static string undoTxt = "";
    /// copia o alinhamento atual para dados/youtube/anteriores
    static void Guarda(string rel, string pasta) { try { string f = P(rel); if (!File.Exists(f)) return; Directory.CreateDirectory(P(YF(pasta))); string n = Path.GetFileNameWithoutExtension(f), d = P(YF(pasta + "/" + n + "_" + DateTime.Now.ToString("yyyyMMdd_HHmmss"))); int k = 0; while (File.Exists(d + (k > 0 ? "_" + k : "") + ".txt")) k++; File.Copy(f, d + (k > 0 ? "_" + k : "") + ".txt"); } catch (Exception e) { Log(e.ToString()); } }
    /// em uma frase, o que muda nas notas ao ir de a para b
    static string Muda(YtMap a, YtMap b)
    {
        double mx = 0, mn = 0, de = -1, ate = 0, soma = 0; int n = 0; foreach (Note q in a.nom[3].notes) { double v = a.Map(q.t), d = b.Map(q.t) - v; soma += d; n++; if (Math.Abs(d) < .015) continue; if (de < 0) de = v; ate = v; mx = Math.Max(mx, d); mn = Math.Min(mn, d); }
        if (de < 0) return "nenhuma nota muda de lugar"; if (mx - mn < .005 || mn > 0 && mx - mn < .02 || mx < 0 && mx - mn < .02) return "a música inteira fica " + Ms(soma / n); return "de " + Clk(de) + " a " + Clk(ate) + ", as notas mudam até " + Ms(mx > -mn ? mx : mn);
    }
    static string UndoTxt() { try { YtMap m = new YtMap(); m.nom = mapT.nom; m.end = mapT.end; m.ReadAlign(P(AFile(mapT) + ".bak")); return m.pts.Count == 0 ? "Volta ao alinhamento anterior." : "Desfazer: " + Muda(mapT, m) + "."; } catch (Exception e) { Log(e.ToString()); return "Volta ao alinhamento anterior."; } }
    /// volta ao alinhamento anterior, uma vez só: apertar de novo não refaz. O que estava valendo fica em anteriores.
    static void Undo(YtMap m)
    {
        try { string f = P(AFile(m)), b = f + ".bak"; if (!File.Exists(b)) { Say("Não há ajuste para desfazer"); return; } if (T - undoT > 6) { undoT = T; YtMap k = mapT; mapT = m; Say(UndoTxt() + " Aperte de novo para confirmar"); mapT = k; return; } undoT = -99; Guarda(AFile(m), "anteriores"); Write(AFile(m), File.ReadAllText(b)); File.Delete(b); bakAt = -999; m.livre = YtMap.LoadTab(TabFile, "").livre; m.pts.Clear(); m.rate = 1; m.ReadAlign(f); if (m.pts.Count > 0) m.BuildTab(); Say("Ajuste desfeito. O que estava valendo ficou guardado"); }
        catch (Exception e) { Log(e.ToString()); Say("Não consegui desfazer"); } scr = Scr.YtMenu; ySel = m.file != null ? 8 : 6;
    }
    /// Versão antiga: o andamento vinha de poucas batidas e o atraso do YouTube era mudado sozinho. Mantém o começo como estava e zera o resto.
    static void Migrate(double dOff)
    {
        foreach (string pat in new[] { "*.alinhamento.txt", "*.arquivo.txt" }) foreach (string f in Directory.GetFiles(P("dados/youtube"), pat))
            {
                string x = File.ReadAllText(f); if (x.Contains("versao 2")) continue; YtMap m = new YtMap(); m.ReadAlign(f); if (m.pts.Count == 0) continue; File.Copy(f, f + ".antigo", true); if (File.Exists(f + ".bak")) { File.Copy(f + ".bak", f + ".bak.antigo", true); File.Delete(f + ".bak"); }   // desfazer não pode trazer o andamento errado de volta
                foreach (string l in x.Split('\n')) if (l.StartsWith("arquivo ")) m.file = l.Substring(8).Trim();
                double s0 = m.pts[0][0], h = s0 / 2, v = m.Map(h) + dOff; m.pts.Clear(); m.rate = 1; m.pts.Add(new[] { s0, v + s0 - h }); File.WriteAllText(f, m.AlignText());
            }
    }

    // ---------- registro da partida, para diagnóstico ----------
    struct LogE { public char k; public float a, b; public double c, n; public sbyte l; }
    static readonly LogE[] lg_ = new LogE[9000]; static int lgN; static double lgSync;
    static void LogAdd(char k, double a, double n, int lane) { if (lgN < lg_.Length) lg_[lgN++] = new LogE { k = k, a = (float)a, b = (float)offF, c = clock, n = n, l = (sbyte)lane }; }
    public static void LogEnd()
    {
        int n = lgN; lgN = 0; if (n < 20 || auto_) return; CultureInfo I = CultureInfo.InvariantCulture;
        try
        {
            System.Text.StringBuilder o = new System.Text.StringBuilder(); o.Append("BRASA partida " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "\nmusica " + songs[cur].id + " dificuldade " + diff + "\nmapa " + (!yt ? "arquivo local" : TabMap ? map.file != null ? "arquivo com video" : "guitarra" : QuickMap ? "rapido" : "gravado") + "\natraso salvo " + offMs + " ms, ajuste automatico " + (autoCal ? "ligado" : "desligado") + "\n"); if (TabMap) o.Append(map.AlignText());
            o.Append("\nresumo a cada 30 s: segundos;acertos;perdidas;fora de hora;erro mediano ms;atraso ms;relogio menos video ms\n");
            for (int w = 0; w < 40; w++) { List<float> e = new List<float>(), y = new List<float>(); int mi = 0, g = 0; float of = 0; for (int i = 0; i < n; i++) { LogE q = lg_[i]; if ((int)Math.Floor(Math.Max(0, q.c) / 30) != w) continue; of = q.b; if (q.k == 'A') e.Add(q.a); else if (q.k == 'P') mi++; else if (q.k == 'F') g++; else if (q.k == 'R') y.Add(q.a); } if (e.Count + mi + g + y.Count == 0) continue; e.Sort(); y.Sort(); o.AppendFormat(I, "{0};{1};{2};{3};{4};{5:F0};{6}\n", w * 30, e.Count, mi, g, e.Count > 0 ? e[e.Count / 2].ToString("F0", I) : "-", of, y.Count > 0 ? y[y.Count / 2].ToString("F1", I) : "-"); }
            o.Append("\neventos: tipo;relogio s;valor ms;atraso ms;nota s;trilha\nA acerto (valor = erro, positivo atrasado); P perdida; F fora de hora; M ajuste a mao; B uma batida; T batidas de novo; R relogio do jogo menos o do video\n");
            for (int i = 0; i < n; i++) { LogE q = lg_[i]; o.AppendFormat(I, "{0};{1:F3};{2:F1};{3:F0};{4:F3};{5}\n", q.k, q.c, q.a, q.b, q.n, q.l + 1); }
            Directory.CreateDirectory(P("dados/partidas")); string id = songs[cur].id; foreach (char c in Path.GetInvalidFileNameChars()) id = id.Replace(c, '_'); File.WriteAllText(P("dados/partidas/" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + "_" + (id.Length > 40 ? id.Substring(0, 40) : id) + ".txt"), o.ToString());
        }
        catch (Exception e) { Log(e.ToString()); }
    }

    // ---------- arquivo de música + vídeo ----------
    static void ReadFile() { fileRel = null; string f = P(YF(Vid + ".arquivo.txt")); if (File.Exists(f)) foreach (string l in File.ReadAllLines(f)) if (l.StartsWith("arquivo ")) fileRel = l.Substring(8); if (mapF != null && (mapF.vid != Vid || mapF.file != fileRel)) mapF = null; }
    public static void PickFile(string rel) { string f = P(YF(Vid + ".arquivo.txt")); if (rel != fileRel) { try { if (File.Exists(f)) File.Copy(f, f + ".bak", true); } catch (Exception e) { Log(e.ToString()); } Write(YF(Vid + ".arquivo.txt"), "BRASA alinhamento\narquivo " + rel + "\n"); } ReadFile(); scr = Scr.YtMenu; ySel = 8; }
    static List<SongInfo> Files() { return songs.FindAll(s => s.path != null); }
    static void OpenPick() { Scan(); needAtlas = true; if (Files().Count == 0) { Say("Coloque o arquivo na pasta musicas e escolha de novo"); return; } pickI = 0; scr = Scr.Pick; }
    static void PickKey(int vk, bool ent, bool esc) { List<SongInfo> l = Files(); if (esc || l.Count == 0) { scr = Scr.YtMenu; Audio.Sfx(Audio.sBack); return; } if (vk == 0x26) pickI = (pickI + l.Count - 1) % l.Count; else if (vk == 0x28) pickI = (pickI + 1) % l.Count; else if (ent) { Audio.Sfx(Audio.sOk); PickFile(l[pickI].id); return; } else return; Audio.Sfx(Audio.sMove); }
    static void DrawPick()
    {
        G.Text(G.med, "Escolha o arquivo desta música", 90, 62, 1, G.C(cW, 1)); G.Text(G.small, "O mapa sai do arquivo. O som continua sendo o do vídeo.", 90, 124, 1.05f, G.C(cDim, 1)); List<SongInfo> l = Files(); int a = Math.Max(0, Math.Min(pickI - 5, l.Count - 11)); float y = 200, w = G.VW - 180;
        Panel(90, y - 14, w, Math.Min(11, l.Count) * 64 + 14); for (int i = a; i < l.Count && i < a + 11; i++) { bool z = i == pickI; if (z) G.RectH(94, y - 8, w - 4, 56, G.C(cOr, .55f), G.C(cOr, .06f)); G.TextFit(G.small, l[i].title, 120, y + 6, 1.15f, G.C(z ? cW : cDim, 1), w - 60); y += 64; }
        float x = 90; Hint("↑↓", "escolher", ref x, G.VH - 84); Hint("Enter", "usar este arquivo", ref x, G.VH - 84); Hint("Esc", "voltar", ref x, G.VH - 84);
    }
    static void PlayFile(bool align) { if (mapF == null) { StartFile(); return; } if (align || mapF.pts.Count == 0) StartAlign(mapF); else PlayMap(mapF); }
    static void StartFile()
    {
        string rel = fileRel, full = Path.Combine(P("musicas"), rel), id = Vid; if (!File.Exists(full)) { Say("Não achei esse arquivo na pasta musicas. Escolha de novo"); return; } Yt.Pause();
        scr = Scr.Loading; ldDone = false; ldCancel = false; ldErr = null; ldP = 0; pcm = null; charts = null; loadedId = null; int g = ++ldGen;
        System.Threading.Thread th = new System.Threading.Thread(() =>
        {
            string er = null; YtMap m = null;
            try { short[] p = Decode.File(full, () => ldCancel || g != ldGen); if (p != null) { ldP = .4f; Chart[] c = Gen.Make(p, x => { if (g == ldGen) ldP = .4f + x * .6f; }); if (c[3].notes.Length < 8) er = "Não encontrei ritmo suficiente nesta música"; else { m = new YtMap(); m.tab = true; m.file = rel; m.vid = id; m.nom = c; m.nomBeats = c[3].beats; m.end = (double)p.Length / 2 / Audio.RATE; } } }
            catch (Exception e) { er = e.Message; Log(rel + ": " + e); }
            if (g != ldGen) return; mapF = m; ldErr = er == null && m == null ? "Não consegui ler o arquivo" : er; ldDone = true;
        });
        th.IsBackground = true; th.SetApartmentState(System.Threading.ApartmentState.MTA); th.Start();
    }
    static void FileReady() { scr = Scr.YtMenu; if (ldErr != null) { Say(ldErr); return; } mapF.ReadAlign(P(YF(Vid + ".arquivo.txt"))); if (mapF.pts.Count > 0) mapF.BuildTab(); PlayFile(false); }
    static string TabReport()
    {
        YtMap mapT = map != null && map.tab ? map : Game.mapT; if (mapT == null || mapT.pts.Count == 0) return ""; CultureInfo I = CultureInfo.InvariantCulture; string s = string.Format(I, "\nerros entre {0:F1}s e {1:F1}s do video", missA, missB) + string.Format(I, "\nguitarra: pontos={0} ritmo={1:F5} notas={2}/{3}/{4}/{5} primeiro={6:F2}s", mapT.pts.Count, mapT.rate, mapT.nom[0].notes.Length, mapT.nom[1].notes.Length, mapT.nom[2].notes.Length, mapT.nom[3].notes.Length, mapT.Map(0));
        if (!double.IsNaN(simStart)) foreach (double x in new[] { 0.0, 30, 60, 130, 200, 249 }) if (x < mapT.end) s += string.Format(I, " erro em {0:F0}s={1:F0}ms", x, (mapT.Map(x) + offF / 1000 - Verd(x) - Fone) * 1000); return s;
    }
}
