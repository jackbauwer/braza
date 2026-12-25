// Parte do jogo que cuida do YouTube e do ajuste de atraso durante a partida.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;

static unsafe partial class Game
{
    static bool yt { get { return songs[cur].vid != null; } }
    static string Vid { get { return songs[cur].vid; } }

    // ---------- atraso: um valor por caminho de som, ajustado na partida ----------
    public static int offLocal, offYt; public static bool autoCal; static double offF, offT, offBase; const double AUTOMAX = 30; static double offShow = -9; static bool offDirty;
    public static int offMs { get { return yt ? offYt : offLocal; } set { value = Math.Max(-200, Math.Min(500, value)); if (yt) offYt = value; else offLocal = value; } }
    static readonly double[] dev = new double[20], devS = new double[20]; static int nDev, iDev; public static double offStart;
    static bool QuickMap { get { return yt && map != null && map.quick; } }
    static void OffBegin() { offF = offT = offBase = offStart = offMs + (QuickMap ? map.shift : 0); nDev = iDev = 0; offDirty = false; offShow = -9; }
    /// guarda o erro contra o relógio puro (sem o atraso atual): assim a correção não persegue a si mesma
    static void OffHit(int i, double judged)
    {
        if (!autoCal || TabMap) return; if (i > 0 && N[i].t - N[i - 1].t < .01 || i + 1 < N.Length && N[i + 1].t - N[i].t < .01) return;   // acordes não contam
        dev[iDev] = (judged - N[i].t) * 1000 + offF; iDev = (iDev + 1) % dev.Length; if (nDev < dev.Length) nDev++; if (nDev < 8) return;
        Array.Copy(dev, devS, nDev); Array.Sort(devS, 0, nDev); double m = nDev % 2 == 1 ? devS[nDev / 2] : (devS[nDev / 2 - 1] + devS[nDev / 2]) / 2;
        double e = m - offT; if (Math.Abs(e) < 3) return;    // folga: não fica tremendo por causa de 1 ou 2 ms
        offT = Math.Max(offBase - AUTOMAX, Math.Min(offBase + AUTOMAX, offT + Math.Max(-6, Math.Min(6, e * .25))));   // limite pequeno e nada é salvo
    }
    static void OffStep() { double d = offT - offF, mx = dt * (T - offShow < 1 ? 150 : 25); offF += Math.Max(-mx, Math.Min(mx, d)); }   // sem salto visível
    static void OffManual(int d)
    {
        offT = offBase = Math.Max(-200, Math.Min(500, Math.Round(offT) + d)); LogAdd('M', d, 0, -1); nDev = iDev = 0; offShow = T;
        if (QuickMap) { map.shift = (float)(offBase - offYt); SaveMap(); } else offDirty = true;
    }
    static void OffSave() { if (!offDirty || auto_) return; offDirty = false; if (QuickMap || TabMap) return; offMs = (int)Math.Round(offBase); SaveCfg(); }   // num mapa rápido o ajuste pode ser só desvio do andamento

    // ---------- relógio ----------
    public static List<double[]> trace;   // teste: leituras do player
    static bool frozen, ytPlaying, fromZero; static double frozenAt, prevT, runAt; static double sSum, sSgn, sMax; static int sN, sSeen; public static int jumps;
    static void YtRestart(double lead) { clock = lead; frozen = true; frozenAt = runAt = T; ytPlaying = false; fromZero = true; sSeen = Yt.samples; if (lead >= 0) { ytPlaying = true; Yt.Play(); } }
    static bool StepYt()
    {
        if (!ytPlaying) { clock += dt; if (clock < 0) { frozen = false; return true; } clock = 0; ytPlaying = true; Yt.Play(); }
        double v; bool okT = Yt.Time(out v); if (okT && fromZero) { if (v > 2 && T - runAt < 10) okT = false; else fromZero = false; }   // logo após recomeçar, a página ainda informa a posição antiga
        if (!okT) { if (!frozen) { frozen = true; frozenAt = T; } AlInsiste(); return false; }
        if (frozen) { frozen = false; runAt = T; if (Math.Abs(v - clock) > .05) clock = v; }
        clock += dt; double e = v - clock; if (Math.Abs(e) > .25) { clock = v; jumps++; } else clock += e * Math.Min(1, dt * 4);
        if (Yt.samples != sSeen) { sSeen = Yt.samples; if (trace != null) trace.Add(new[] { T, W.Now(), clock, Yt.LastOff }); if (T - runAt > .5) { double x = (clock - W.Now() - Yt.LastOff) * 1000; if (scr == Scr.Play && T - lgSync > 1) { lgSync = T; LogAdd('R', x, 0, -1); } sN++; sSgn += x; sSum += Math.Abs(x); if (Math.Abs(x) > sMax) sMax = Math.Abs(x); } }
        return true;
    }
    static string YtErr(int e)
    {
        if (e == 101 || e == 150) return "O dono deste vídeo não permite tocar fora do YouTube"; if (e == 100) return "Vídeo não encontrado, privado ou removido"; if (e == 2) return "Este link não é de um vídeo válido"; return "O YouTube recusou o vídeo (erro " + e + ")";
    }
    /// verdadeiro se houve erro e a tela já mudou
    static bool YtBroken() { if (Yt.Fail == null && Yt.Err == 0) return false; Say(Yt.Fail != null ? Yt.Fail : YtErr(Yt.Err)); Yt.Stop(); scr = Scr.YtMenu; return true; }
    static string Waiting() { int s = Yt.State; return !Yt.Ready || s == -9 ? "Abrindo o vídeo…" : s == 2 ? "Vídeo em pausa. Clique nele para continuar" : "Aguardando o vídeo…"; }

    // ---------- lista de vídeos ----------
    class YtItem { public string id, title; }
    static readonly List<YtItem> vids = new List<YtItem>(); static YtMap map, mapQ, mapR;
    static string YF(string f) { return "dados/youtube/" + f; }
    static void LoadVids()
    {
        vids.Clear(); Directory.CreateDirectory(P("dados/youtube"));
        if (!File.Exists(P(YF("lista.txt")))) { vids.Add(new YtItem { id = "9SriJAPXCNo", title = "An Endless Sporadic - Impulse - 2 - Ameliorate" }); SaveVids(); return; }
        foreach (string l in File.ReadAllLines(P(YF("lista.txt")))) { string[] a = l.Split('\t'); if (a.Length >= 2 && IsId(a[0])) vids.Add(new YtItem { id = a[0], title = a[1] }); }
    }
    static void SaveVids() { string s = ""; foreach (YtItem v in vids) s += v.id + "\t" + v.title.Replace('\t', ' ') + "\n"; Write(YF("lista.txt"), s); }
    static bool IsId(string s) { if (s.Length != 11) return false; foreach (char c in s) if (!(c >= 'a' && c <= 'z' || c >= 'A' && c <= 'Z' || c >= '0' && c <= '9' || c == '-' || c == '_')) return false; return true; }
    public static string ParseId(string s)
    {
        if (s == null) return null; s = s.Trim(); if (IsId(s)) return s; if (s.Length > 500 || s.IndexOf("youtu", StringComparison.OrdinalIgnoreCase) < 0) return null;
        foreach (string k in new[] { "?v=", "&v=", "youtu.be/", "/shorts/", "/embed/", "/live/" }) { int i = s.IndexOf(k); if (i >= 0 && s.Length >= i + k.Length + 11) { string id = s.Substring(i + k.Length, 11); if (IsId(id)) return id; } }
        return null;
    }
    [DllImport("user32")] static extern int OpenClipboard(IntPtr h); [DllImport("user32")] static extern int CloseClipboard(); [DllImport("user32")] static extern IntPtr GetClipboardData(uint f);
    [DllImport("kernel32")] static extern char* GlobalLock(IntPtr h); [DllImport("kernel32")] static extern int GlobalUnlock(IntPtr h);
    static string Clip() { if (hidden || OpenClipboard(IntPtr.Zero) == 0) return null; try { IntPtr h = GetClipboardData(13); if (h == IntPtr.Zero) return null; char* p = GlobalLock(h); string s = p == null ? null : new string(p); GlobalUnlock(h); return s; } finally { CloseClipboard(); } }
    static void Paste() { AddLink(Clip()); }
    public static void AddLink(string s)
    {
        string id = ParseId(s); if (id == null) { Say("Copie um link do YouTube e aperte V"); return; }
        if (!vids.Exists(v => v.id == id)) { vids.Add(new YtItem { id = id, title = "Vídeo " + id }); SaveVids(); }
        Scan(); cur = Math.Max(0, songs.FindIndex(x => x.vid == id)); Audio.Sfx(Audio.sOk); OpenYt();
    }
    static void AddVids() { foreach (YtItem v in vids) songs.Add(new SongInfo { title = v.title, vid = v.id, id = "yt:" + v.id }); }
    static void FixTitle() { string t = Yt.Title; if (t.Length == 0 || t == songs[cur].title) return; YtItem v = vids.Find(x => x.id == Vid); if (v == null) return; v.title = t; songs[cur].title = t; SaveVids(); needAtlas = true; }

    // ---------- menu do vídeo ----------
    static int ySel; static readonly string[] yo = { "Jogar o mapa gravado", "Jogar o mapa rápido", "Fazer um mapa rápido", "Criar mapa tocando", "Tirar da lista", "Voltar", "Jogar seguindo a guitarra", "Alinhar música", "Jogar pelo arquivo de música", "Escolher o arquivo de música", "", "Desfazer o último ajuste" };
    static readonly int[] yA = { 0, 1, 8, 2, 3, 9, 4, 5 }, yB = { 6, 7, 11, 0, 1, 8, 2, 3, 9, 4, 5 }; static int[] yOrd { get { return mapT != null ? yB : yA; } }
    static double delT = -9;
    static bool YOk(int i) { return i == 0 ? mapR != null : i == 1 ? mapQ != null : i < 6 || i == 9 || i == 11 && CanUndo || i != 10 && i != 11 && (i == 8 ? fileRel != null : mapT != null); }
    static void OpenYt()
    {
        map = null; mapQ = TryMap(true); mapR = TryMap(false); mapT = TryTab(); ReadFile(); scr = Scr.YtMenu; ySel = mapT != null ? 6 : mapR != null ? 0 : mapQ != null ? 1 : 2; Yt.Start(P("dados/webview2"), hidden); Yt.Load(Vid, 0); Yt.Volume(Audio.mute ? 0 : Audio.songVol); Propostas();
    }
    static YtMap TryMap(bool q) { try { return YtMap.Load(P(YF(Vid + (q ? ".rapido.txt" : ".gravado.txt"))), q, Vid); } catch (Exception e) { Log(e.ToString()); Say("Um mapa deste vídeo está com defeito"); return null; } }
    static void SaveMap() { string f = YF(Vid + (map.quick ? ".rapido.txt" : ".gravado.txt")); try { if (File.Exists(P(f))) File.Copy(P(f), P(f + ".bak"), true); } catch (Exception e) { Log(e.ToString()); } Write(f, map.Text()); }
    static void PlayMap(YtMap m) { map = m; charts = m.charts; if (charts[diff].notes.Length < 1) { Say("Este mapa ainda não tem notas"); return; } pcm = null; loadedId = null; Begin(); }
    static void YtKey(int vk, bool ent, bool esc)
    {
        if (vk == 0x26 || vk == 0x28) { int s = vk == 0x26 ? 5 : 1; int[] o = yOrd; int k = Array.IndexOf(o, ySel); s = vk == 0x26 ? o.Length - 1 : 1; do k = (k + s) % o.Length; while (!YOk(o[k])); ySel = o[k]; if (ySel == 11) undoTxt = UndoTxt(); Audio.Sfx(Audio.sMove); }
        else if (vk == 0x25) diff = Math.Max(0, diff - 1); else if (vk == 0x27) diff = Math.Min(3, diff + 1);
        else if (esc || ent && ySel == 5) { Audio.Sfx(Audio.sBack); Yt.Stop(); map = null; scr = Scr.Menu; }
        else if (ent)
        {
            if (ySel == 4) { if (T - delT > 3) { delT = T; Say("Aperte Enter de novo para tirar da lista. Os mapas ficam guardados"); return; } string id = Vid; vids.RemoveAll(v => v.id == id); SaveVids(); Yt.Stop(); Scan(); scr = Scr.Menu; return; }
            if (Yt.Err != 0) { Say(YtErr(Yt.Err)); return; } if (Yt.Fail != null) { Say(Yt.Fail); return; }
            Audio.Sfx(Audio.sOk); if (ySel == 0) PlayMap(mapR); else if (ySel == 1) PlayMap(mapQ); else if (ySel == 2) StartTap(); else if (ySel == 3) StartRec(); else if (ySel == 8) PlayFile(false); else if (ySel == 9) OpenPick(); else if (ySel == 11) Undo(mapT); else if (ySel == 7 || mapT.pts.Count == 0) AlAbre(); else PlayMap(mapT);
        }
    }

    // ---------- mapa rápido: bater no tempo ----------
    static readonly List<double> tapL = new List<double>(); static Fit fit; static bool retap; static double lastTap; public static double tapBpm, tapT0, tapJit; public static int tapN; static int tapI;
    static void StartTap() { tabAlign = false; tapL.Clear(); fit = null; tapI = 0; scr = Scr.Tap; map = null; OffBegin(); Yt.Load(Vid, 0); YtRestart(0); }
    static void AddTap(double t) { if (tapL.Count > 0 && t - tapL[tapL.Count - 1] < .15) return; tapL.Add(t); lastTap = T; flash[tapL.Count % 5] = 1; fit = YtMap.FitTaps(tapL, 0); }
    static void EndTap()
    {
        if (tabAlign) { Mark(); return; }
        if (fit == null || tapL.Count < 16) { Say("Continue: são pelo menos 16 batidas"); return; }
        YtMap m = new YtMap(); m.quick = true; m.dur = Yt.Duration; m.taps.AddRange(tapL); m.segs.Add(new Seg { from = fit.t0 - fit.per * .3, t0 = fit.t0, per = fit.per }); m.Build(Vid); map = mapQ = m; SaveMap(); PlayMap(m);
    }
    static void StepTap()
    {
        if (YtBroken()) return; bool run = StepYt(); if (Yt.State == 0) { if (tapL.Count >= 16 && !tabAlign) EndTap(); else { Say("O vídeo acabou antes das 16 batidas"); scr = Scr.YtMenu; } return; }
        if (robo && tabAlign && mapA.file != null && run) { double raw = clock - offF / 1000; Note[] q = mapA.nom[1].notes; while (simK < q.Length && raw >= simStart + simRate * q[simK].t + Jit(simK, tapJit)) { AddTap(raw); simK++; } if (tapL.Count >= 20) Mark(); return; }
        if (robo && tapBpm > 0 && run) { double raw = clock - offF / 1000, b = 60 / tapBpm; while (raw >= tapT0 + tapI * b + Jit(tapI, tapJit)) { if (raw < tapT0 + tapI * b + b / 2) AddTap(raw); tapI++; } if (tapL.Count >= tapN && tapN >= 16) EndTap(); }
    }
    // bater de novo no meio da partida
    static void StartRetap() { if (!QuickMap && !TabMap || retap) return; retap = true; tapL.Clear(); fit = null; for (int l = 0; l < 5; l++) Release(l); lastTap = T; }
    static void StepRetap()
    {
        if (frozen) { lastTap = T; return; }
        bool done = tapL.Count >= 24 || tapL.Count >= 8 && T - lastTap > 1.6; if (!done) { if (T - lastTap > 8) { retap = false; tapL.Clear(); } return; }
        if (TabMap) { retap = false; if (map.AlignHere(tapL)) { LogAdd('T', 0, 0, -1); TabRemap(); SaveAlign(true); Say("Notas alinhadas de novo"); } else Say("Não entendi o andamento. Aperte T e tente de novo"); return; }
        double t = Now_, cut = t + 1.1; if (!map.Retap(tapL, cut)) { Say("Não entendi o andamento. Aperte T e tente de novo"); retap = false; return; }
        map.Build(Vid); SaveMap(); charts = map.charts; List<Note> l = new List<Note>(); List<byte> s = new List<byte>(); for (int i = 0; i < N.Length; i++) if (N[i].t < cut) { l.Add(N[i]); if (st[i] == 0 && N[i].t < t) { s.Add(1); skipped++; } else s.Add(st[i]); } int past = l.Count;
        foreach (Note n in charts[diff].notes) if (n.t >= cut) l.Add(n); Chart c = new Chart(); c.notes = l.ToArray(); c.beats = charts[diff].beats; c.Finish(); byte[] z = new byte[c.notes.Length]; for (int i = 0; i < past; i++) z[i] = s[i];
        ch = c; N = c.notes; st = z; broken = new bool[c.phrases]; phHit = new int[c.phrases]; for (int i = 0; i < past; i++) { int p = N[i].phrase; if (p < 0) continue; if (z[i] == 1) phHit[p]++; else if (z[i] == 2) broken[p] = true; }
        lastNoteEnd = 0; foreach (Note n in N) lastNoteEnd = Math.Max(lastNoteEnd, n.t + n.dur); first = 0; autoI = past; while (autoI > 0 && z[autoI - 1] == 0) autoI--; for (int k = 0; k < 5; k++) hold[k] = -1; retap = false; nDev = iDev = 0; Say("Mapa realinhado à nova batida");
    }

    // ---------- criar mapa tocando ----------
    static readonly List<Note> recN = new List<Note>(); static readonly double[] recAt = new double[5]; public static double recBpm, recJit; static int recI; static readonly bool[] recLong = new bool[5]; public static readonly List<double> recTruth = new List<double>();
    static void StartRec() { recN.Clear(); recI = 0; for (int i = 0; i < 5; i++) { recAt[i] = -1; down[i] = false; } scr = Scr.Rec; map = null; OffBegin(); Yt.Load(Vid, 0); YtRestart(0); }
    public static void FinishRec() { if (scr == Scr.Rec) EndRec(); }
    public static void SetDif(int d) { diff = d; }
    public static void YtDo(int i) { ySel = i; YtKey(13, true, false); }
    static void RecKey_(int l, bool dn_) { if (frozen) return; double t = Now_; if (dn_) { recAt[l] = t; down[l] = true; press[l] = 1; flash[l] = 1; Burst(l, false); } else { down[l] = false; if (recAt[l] >= 0) RecEnd(l, t); } }
    static void RecEnd(int l, double t) { double d = t - recAt[l]; if (recAt[l] >= 0) recN.Add(new Note { t = recAt[l], dur = d >= .32 ? (float)d : 0, lane = l, phrase = -1 }); recAt[l] = -1; }
    static void EndRec()
    {
        for (int l = 0; l < 5; l++) { if (recAt[l] >= 0) RecEnd(l, Now_); down[l] = false; } Yt.Pause(); if (recN.Count < 4) { Say("Nenhum mapa salvo: poucas notas"); scr = Scr.YtMenu; return; }
        YtMap m = new YtMap(); m.dur = Yt.Duration; m.raw = YtMap.Clean(recN); m.Build(Vid); map = mapR = m; SaveMap(); Say("Mapa salvo com " + m.raw.Count + " notas"); scr = Scr.YtMenu; ySel = 0;
    }
    static void StepRec()
    {
        if (YtBroken()) return; bool run = StepYt(); if (Yt.State == 0) { EndRec(); return; } if (!robo || recBpm <= 0 || !run) return;
        // robô: colcheias, uma longa a cada 8 e um acorde a cada 16
        double e = 30 / recBpm, raw = clock - offF / 1000; for (int l = 0; l < 5; l++) if (down[l] && raw >= recAt[l] + (recLong[l] ? e * 1.7 : .08)) RecKey_(l, false);
        while (raw >= 2 + recI * e + Jit(recI, recJit)) { if (recI % 8 != 1 || recI < 2) { int l = recI * 2 % 5; if (down[l]) RecKey_(l, false); RecKey_(l, true); recLong[l] = recI % 8 == 0; recTruth.Add(2 + recI * e); if (recI % 16 == 4) { recLong[(l + 1) % 5] = false; RecKey_((l + 1) % 5, true); } } recI++; }
    }

    // ---------- onde fica o vídeo: ao lado da pista, nada por cima ----------
    static float Vx { get { return TrackX() + 290; } }
    static float Vw { get { return Math.Min(760, G.VW - 40 - Vx); } }
    static float Vh { get { return Vw * 9 / 16; } }
    const float Vy = 120;
    static float TrackX() { return yt ? G.VW * .40f : G.VW / 2; }
    static int lx = -1, ly, lw, lh; static bool ls;
    public static bool ShowsVideo { get { return yt && (scr == Scr.Play || scr == Scr.Tap || scr == Scr.Rec || scr == Scr.YtMenu || scr == Scr.Pause || scr == Scr.Alinhar); } }
    public static void PlaceVideo(int ox, int oy, bool front)
    {
        if (Yt.Hwnd == IntPtr.Zero) return; bool s = ShowsVideo && front; int x = ox + (int)(Vx * G.sc), y = oy + (int)(Vy * G.sc), w = Math.Max(200, (int)(Vw * G.sc)), h = Math.Max(200, (int)(Vh * G.sc)); if (!ShowsVideo && lx != -1) { x = lx; y = ly; w = lw; h = lh; }
        if (s == ls && x == lx && y == ly && w == lw && h == lh) return; ls = s; lx = x; ly = y; lw = w; lh = h; Yt.Place(x, y, w, h, s);
    }

    // ---------- robô de teste ----------
    public static double roboLate = double.NaN, roboJit, seekAt = -1, seekTo, pauseAt = -1, retapAt = -1; static double pausedT; static int seekN;
    static double Jit(int i, double ms) { uint h = (uint)(i + 1) * 2654435761u; h ^= h >> 15; h *= 2246822519u; h ^= h >> 13; return ((h & 0xFFFF) / 65535.0 * 2 - 1) * ms / 1000; }
    // jogador humano: {desvio ms; tendência ms; toques a mais %; notas puladas %; quanto segue a tela 0..1; semente}
    public static double[] hum; static byte[] hDone; static double[] hErr; static Random hR; static double hNext; static string hLog = "";
    static double HTruth(int i) { return (double.IsNaN(simStart) ? N[i].t : Verd(map.nom[diff].notes[i].t)) + (double.IsNaN(roboLate) ? 0 : roboLate / 1000); }
    static void Human()
    {
        if (hDone == null || hDone.Length != N.Length) { hDone = new byte[N.Length]; hErr = new double[N.Length]; hR = new Random((int)hum[5]); for (int i = 0; i < N.Length; i++) { if (i > 0 && N[i].t - N[i - 1].t < .001) { hErr[i] = hErr[i - 1]; hDone[i] = hDone[i - 1]; continue; } hErr[i] = (hum[1] + hum[0] * Math.Sqrt(-2 * Math.Log(1 - hR.NextDouble())) * Math.Cos(6.2831853 * hR.NextDouble())) / 1000; if (hR.NextDouble() * 100 < hum[3]) hDone[i] = 1; } hNext = 0; hLog = ""; }
        int last = -1; for (int i = 0; i < N.Length; i++)
        {
            double tr = HTruth(i); if (tr < clock - 2) { last = i; continue; } if (tr > clock + 2) break; if (tr < clock) last = i; if (hDone[i] != 0) continue;
            double tg = (1 - hum[4]) * tr + hum[4] * (N[i].t + offF / 1000) + hErr[i]; if (clock < tg) continue; hDone[i] = 1; int l = N[i].lane; OnKey(keys[l], true, false); autoDown[l] = true; if (hR.NextDouble() * 100 < hum[2]) { int x = hR.Next(5); if (x != l) { OnKey(keys[x], true, false); autoDown[x] = true; } }
        }
        if (clock >= hNext && last >= 0) { hLog += string.Format(CultureInfo.InvariantCulture, "\n  {0,3:F0}s atraso={1,6:F0} notas fora do som={2,6:F0} ms acertos={3} perdidas={4}", clock, offF, (N[last].t - HTruth(last)) * 1000 + offF, hits, misses); hNext = Math.Floor(clock / 30) * 30 + 30; }
    }
    static void RoboPlay(double t)
    {
        if (hum != null) { for (int l = 0; l < 5; l++) if (autoDown[l] && (hold[l] < 0 || t >= N[hold[l]].t + N[hold[l]].dur)) { autoDown[l] = false; OnKey(keys[l], false, false); } Human(); if (energy >= .5f && !sp && !retap) OnKey(0x20, true, false); return; }
        double r = double.IsNaN(roboLate) ? t : clock - roboLate / 1000; bool sim = TabMap && !double.IsNaN(simStart);
        for (int l = 0; l < 5; l++) if (autoDown[l] && (hold[l] < 0 || t >= N[hold[l]].t + N[hold[l]].dur)) { autoDown[l] = false; OnKey(keys[l], false, false); }
        while (!retap && autoI < N.Length && (sim ? Verd(map.nom[diff].notes[autoI].t) : N[autoI].t) + Jit(autoI, roboJit) <= r) { if (N[autoI].t < r - .4) { autoI++; continue; } int l = N[autoI].lane; OnKey(keys[l], true, false); autoDown[l] = true; autoI++; }
        if (energy >= .5f && !sp && !retap) OnKey(0x20, true, false);
        if (seekAt >= 0 && clock > seekAt) { seekAt = -1; Yt.Seek(seekTo); } if (pauseAt >= 0 && clock > pauseAt) { pauseAt = -1; DoPause(); pausedT = T; }
        if (retapAt >= 0 && clock > retapAt) { retapAt = -1; tapI = 0; OnKey('T', true, false); }
        if (retap && tapBpm > 0) { double b = 60 / tapBpm; if (TabMap) tapT0 = simStart; double k = Math.Ceiling((clock - offF / 1000 - tapT0) / b); if (tapI == 0) { tapI = (int)k; seekN = 0; } while (seekN < 16 && clock - offF / 1000 >= tapT0 + tapI * b + Jit(tapI, tapJit)) { OnKey(0x20, true, false); tapI++; seekN++; } }
    }
    public static void RoboPause() { if (robo && scr == Scr.Pause && pausedT > 0 && T - pausedT > 2) { pausedT = 0; OnKey(27, true, false); } }
    public static string YtReport()
    {
        CultureInfo I = CultureInfo.InvariantCulture; string s = string.Format(I, "atraso: inicio={0:F0} fim={1:F1} salvoLocal={2} salvoYt={3}", offStart, offT, offLocal, offYt);
        if (sN > 0) s += string.Format(I, "\nsincronia jogo x getCurrentTime: media={0:F2}ms vies={1:F2}ms max={2:F2}ms leituras={3} saltos={4} | leituras da pagina: intervalo medio={5:F1}ms maior={6:F0}ms", sSum / sN, sSgn / sN, sMax, sN, jumps, Yt.TickAvg * 1000, Yt.TickMax * 1000);
        if (map != null && map.quick) { Seg g = map.segs[map.segs.Count - 1]; s += string.Format(I, "\nmapa rapido: trechos={0} bpm={1:F3}", map.segs.Count, 60 / g.per); if (tapBpm > 0) { double b = 60 / tapBpm; foreach (double at in new[] { 30.0, 150, 265 }) { Seg q = map.segs[0]; foreach (Seg z in map.segs) if (z.from <= at) q = z; double tt = q.t0 + Math.Round((at - q.t0) / q.per) * q.per, e = (tt - tapT0) / b; s += string.Format(I, " erro em {0:F0}s={1:F0}ms", at, (e - Math.Round(e)) * b * 1000); } } }
        if (recTruth.Count > 0 && mapR != null) { double e = 0, e0 = 0; int k = 0; foreach (Note n in mapR.raw) { double b = 9; foreach (double t in recTruth) if (Math.Abs(t - n.t) < Math.Abs(b)) b = t - n.t; e += Math.Abs(b); k++; } foreach (Note n in recN) { double b = 9; foreach (double t in recTruth) if (Math.Abs(t - n.t) < Math.Abs(b)) b = t - n.t; e0 += Math.Abs(b); } int lg = 0; foreach (Note n in mapR.raw) if (n.dur > 0) lg++; s += string.Format(I, "\nmapa gravado: tocadas={0} salvas={1} longas={2} alinhadas={3} erro antes={4:F1}ms depois={5:F1}ms notas por dificuldade={6}/{7}/{8}/{9}", recN.Count, mapR.raw.Count, lg, YtMap.snapped, e0 / recN.Count * 1000, e / k * 1000, mapR.charts[0].notes.Length, mapR.charts[1].notes.Length, mapR.charts[2].notes.Length, mapR.charts[3].notes.Length); }
        s += string.Format(I, "\npior quadro aos {0:F1}s da musica", fps.worstAt); s += TabReport(); s += alLog; s += hLog; if (Yt.Fail != null) s += "\nplayer: " + Yt.Fail; if (Yt.Err != 0) s += "\nerro do YouTube: " + Yt.Err; return s;
    }
}
