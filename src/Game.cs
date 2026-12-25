// Regras da partida e todas as telas.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Runtime;
using System.Threading;

class SongInfo { public string title, path, id, vid; }
struct Rec { public long score; public float pct; public int combo; }

class FpsStat
{
    readonly int[] h = new int[10001]; public int n; public double sum, worst, worstAt;
    public void Reset() { Array.Clear(h, 0, h.Length); n = 0; sum = 0; worst = 0; }
    public void Add(double dt) { int b = (int)(dt * 100000); h[b < 0 ? 0 : b > 10000 ? 10000 : b]++; n++; sum += dt; if (dt > worst) { worst = dt; worstAt = Game.Clock; } }
    public double Avg { get { return sum > 0 ? n / sum : 0; } }
    /// fps médio do 1% de quadros mais lentos
    public double Low1()
    {
        if (n == 0) return 0; int want = Math.Max(1, n / 100), c = 0; double s = 0;
        for (int b = 10000; b >= 0 && c < want; b--) { int k = Math.Min(h[b], want - c); c += k; s += k * (b + .5) / 100000; }
        return c / s;
    }
}

/// Acontecimentos da partida, para desenho e som. v de Acerto: 1 perfeito, 2 frase ou especial, 4 nota longa, 8 adiantado. Marco e Quebra: tamanho da sequência. Mult: novo multiplicador. Fim: notas perdidas.
enum Ev { Comeca, Acerto, Perdida, Fora, Quebra, Mult, Marco, FraseOk, FrasePerdida, EspecialPronto, EspecialLiga, EspecialFim, LongaFim, LongaSolta, Fim }
enum Scr { Menu, Loading, Play, Pause, Result, Options, Calib, YtMenu, Tap, Rec, Pick, Alinhar, Fone }

static partial class Game
{
    public static string dir; public static Scr scr = Scr.Menu; public static string marca = ""; public static bool quit, robo, auto_, hidden, toggleFull; public static int autoSkip;
    public static List<SongInfo> songs = new List<SongInfo>(); static int cur; static int diff = 1; static float scroll;
    static Dictionary<string, Rec> recs = new Dictionary<string, Rec>();
    static readonly string[] dn = { "Fácil", "Médio", "Difícil", "Expert" };
    static readonly int[] keys = { 'A', 'S', 'J', 'K', 'L' }; static readonly string[] kn = { "A", "S", "J", "K", "L" };
    static readonly TB tb = new TB();
    // opções
    public static int fpsLim = 0; public static float approach = 1.7f; public static bool full = true, showFps = true;
    public static readonly int[] lims = { 0, -1, 144, 240, 360 };
    // cores
    static readonly Col cW = new Col(1, .96f, .90f), cDim = new Col(.72f, .62f, .56f), cOr = Col.Hex(0xFF8A1E), cHot = Col.Hex(0xFFC45A), cBlk = new Col(.02f, .012f, .016f), cRed = Col.Hex(0xFF4A3A), cSp = Col.Hex(0x8FE9FF);
    static void Evt(Ev e, int l, int v) { FxEv(e, l, v); PistaEv(e, l, v); HudEv(e, l, v); SensEv(e, l, v); }
    public static int efeitos = 2; public static bool tremor = true;   // efeitos: 0 poucos, 1 médios, 2 todos
    static double T, dt; static string msg = ""; static double msgT = -9, escT = -9;

    // ---------- arquivos ----------
    static string AutoKey(SongInfo s) { return s.path == null ? "" : "#m2"; }   // o gerador mudou: recordes do mapa antigo ficam guardados, separados
    static string P(string f) { if (hidden && f.StartsWith("dados")) f = "build/teste_" + marca + f; else if (hidden && f == "musicas") f = "build/musicas_teste"; return Path.Combine(dir, f); }   // testes não tocam nos recordes
    public static void LoadAll()
    {
        Directory.CreateDirectory(P("musicas")); Directory.CreateDirectory(P("dados"));
        bool seenYt = false, seen2 = false, oldAuto = false;
        try
        {
            LoadVids();
            if (File.Exists(P("dados/config.txt"))) foreach (string l in Linhas("dados/config.txt"))
                {
                    int e = l.IndexOf('='); if (e < 0) continue; string k = l.Substring(0, e), v = l.Substring(e + 1); float f; if (!float.TryParse(v, NumberStyles.Float, CultureInfo.InvariantCulture, out f) || float.IsNaN(f)) continue;
                    switch (k)
                    {
                        case "atraso_ms": offLocal = (int)Math.Max(-200, Math.Min(500, f)); break;
                        case "atraso_youtube_ms": offYt = (int)Math.Max(-200, Math.Min(500, f)); seenYt = true; break;
                        case "ajuste_automatico": oldAuto = f != 0; break;   // chave antiga: vinha ligado de fábrica
                        case "ajuste_automatico_2": autoCal = f != 0; seen2 = true; break;
                        case "tempo_de_queda": approach = Math.Max(.7f, Math.Min(3.5f, f)); break;
                        case "volume_musica": Audio.songVol = Math.Max(0, Math.Min(1, f)); break;
                        case "volume_efeitos": Audio.sfxVol = Math.Max(0, Math.Min(1, f)); break;
                        case "limite_fps": fpsLim = Array.IndexOf(lims, (int)f) >= 0 ? (int)f : 0; break;
                        case "tela_cheia": full = f != 0; break;
                        case "mostrar_fps": showFps = f != 0; break;
                        case "efeitos": efeitos = (int)Math.Max(0, Math.Min(2, f)); break;
                        case "tremor": tremor = f != 0; break;
                        case "dificuldade": diff = (int)Math.Max(0, Math.Min(3, f)); break;
                    }
                }
            if (File.Exists(P("dados/recordes.txt"))) foreach (string l in Linhas("dados/recordes.txt"))
                {
                    string[] a = l.Split('\t'); Rec r; if (a.Length == 4 && long.TryParse(a[1], out r.score) && float.TryParse(a[2], NumberStyles.Float, CultureInfo.InvariantCulture, out r.pct) && int.TryParse(a[3], out r.combo)) recs[a[0]] = r;
                }
        }
        catch (Exception e) { Log(e.ToString()); }
        if (!seenYt) offYt = offLocal;   // ponto de partida: o mesmo fone
        if (!seen2 && seenYt) try { int o = offYt; if (oldAuto) offYt = offLocal; Migrate((o - offYt) / 1000.0); SaveCfg(); } catch (Exception e) { Log(e.ToString()); }   // volta ao valor calibrado; o alinhamento compensa a diferença
        Scan();
    }
    public static void SaveCfg()
    {
        CultureInfo I = CultureInfo.InvariantCulture;
        Write("dados/config.txt", "atraso_ms=" + offLocal + "\natraso_youtube_ms=" + offYt + "\najuste_automatico_2=" + (autoCal ? 1 : 0) + "\ntempo_de_queda=" + approach.ToString(I) + "\nvolume_musica=" + Audio.songVol.ToString(I) + "\nvolume_efeitos=" + Audio.sfxVol.ToString(I) + "\nlimite_fps=" + fpsLim + "\ntela_cheia=" + (full ? 1 : 0) + "\nmostrar_fps=" + (showFps ? 1 : 0) + "\ndificuldade=" + diff + "\nefeitos=" + efeitos + "\ntremor=" + (tremor ? 1 : 0) + "\n");
    }
    static void SaveRecs()
    {
        List<string> l = new List<string>(); foreach (KeyValuePair<string, Rec> k in recs) l.Add(k.Key + "\t" + k.Value.score + "\t" + k.Value.pct.ToString(CultureInfo.InvariantCulture) + "\t" + k.Value.combo);
        Write("dados/recordes.txt", string.Join("\n", l.ToArray()) + "\n");
    }
    /// Grava por arquivo temporário. Outro programa (antivírus, indexador) às vezes segura o arquivo por um instante logo depois de uma gravação: tenta de novo antes de desistir.
    static void Write(string f, string s)
    {
        string t = P(f + ".tmp"), d = P(f);
        for (int k = 0; ; k++) try { File.WriteAllText(t, s); if (File.Exists(d)) File.Replace(t, d, null); else File.Move(t, d); return; }
            catch (Exception e) { if (k < 6 && (e is IOException || e is UnauthorizedAccessException)) { System.Threading.Thread.Sleep(15 + 15 * k); continue; } try { File.WriteAllText(d, s); if (File.Exists(t)) File.Delete(t); return; } catch { } Log(e.ToString()); Say("Não consegui salvar em dados"); return; }
    }
    /// lê um arquivo de dados; se outro programa estiver com ele aberto, espera um pouco e tenta de novo (senão o jogo abriria com tudo zerado)
    static string[] Linhas(string f) { for (int k = 0; ; k++) try { return File.ReadAllLines(P(f)); } catch (IOException) { if (k >= 6) throw; System.Threading.Thread.Sleep(15 + 15 * k); } }
    public static void Log(string s) { try { File.AppendAllText(P("dados/erros.log"), DateTime.Now + " " + s + "\r\n"); } catch { } }
    static void Say(string s) { msg = s; msgT = T; }

    static readonly string[] exts = { ".mp3", ".m4a", ".aac", ".flac", ".wav", ".wma", ".ogg", ".opus" };
    public static void Scan()
    {
        string sel = songs.Count > 0 ? songs[cur].id : null; songs.Clear(); songs.Add(new SongInfo { title = Demo.Title, id = "demo" }); AddVids();
        try
        {
            string root = P("musicas"); List<string> fs = new List<string>(Directory.GetFiles(root, "*", SearchOption.AllDirectories)); fs.Sort(StringComparer.CurrentCultureIgnoreCase);
            foreach (string f in fs) if (Array.IndexOf(exts, Path.GetExtension(f).ToLowerInvariant()) >= 0) songs.Add(new SongInfo { title = Path.GetFileNameWithoutExtension(f), path = f, id = f.Substring(root.Length + 1) });
        }
        catch (Exception e) { Log(e.ToString()); Say("Não consegui ler a pasta musicas"); }
        cur = Math.Max(0, songs.FindIndex(s => s.id == sel));
    }
    public static HashSet<char> Chars() { HashSet<char> h = new HashSet<char>(); foreach (SongInfo s in songs) foreach (char c in s.title) h.Add(c); return h; }
    public static bool Select(string id, int d) { int i = songs.FindIndex(s => s.id == id); if (i < 0) return false; cur = i; diff = d; return true; }

    // ---------- carregamento ----------
    static string loadedId; static short[] pcm; static Chart[] charts; static volatile bool ldDone, ldCancel; static volatile string ldErr; static volatile float ldP; static int ldGen;
    static void StartLoad()
    {
        if (yt) { OpenYt(); return; }
        SongInfo s = songs[cur]; if (loadedId == s.id && pcm != null) { Begin(); return; }
        scr = Scr.Loading; ldDone = false; ldCancel = false; ldErr = null; ldP = 0; pcm = null; charts = null; loadedId = null; int g = ++ldGen;
        Thread th = new Thread(() =>
        {
            short[] p = null; Chart[] c = null; string er = null;
            try
            {
                if (s.path == null) p = Demo.Render(out c);
                else { p = Decode.File(s.path, () => ldCancel || g != ldGen); if (p != null) { ldP = .4f; c = Gen.Make(p, x => { if (g == ldGen) ldP = .4f + x * .6f; }); if (c[3].notes.Length < 8) er = "Não encontrei ritmo suficiente nesta música"; } }
            }
            catch (Exception e) { er = e.Message; Log(s.title + ": " + e); }
            if (g != ldGen) return; pcm = p; charts = c; ldErr = er; if (er == null && p != null) loadedId = s.id; ldDone = true;
        });
        th.IsBackground = true; th.SetApartmentState(ApartmentState.MTA); th.Start();
    }

    // ---------- partida ----------
    static Chart ch; static Note[] N; static byte[] st; static bool[] broken; static int[] phHit; static readonly int[] hold = { -1, -1, -1, -1, -1 }; static readonly bool[] down = new bool[5]; static readonly bool[] autoDown = new bool[5];
    static int first, autoI, combo, maxCombo, hits, perfect, misses, ghosts; public static double Clock { get { return clock; } } static double score, clock, resumeT, endT, devSum, lastNoteEnd; static float energy; static bool sp; static double devAbs;
    static readonly float[] flash = new float[5]; static readonly float[] press = new float[5]; static float shake, spGlow, multPop; static int lastMult, popKind; static double popT = -9; static bool newRec; static int pauseSel;
    public static readonly FpsStat fps = new FpsStat(); static readonly FpsStat inst = new FpsStat(); static double fA, fL, fI, fT; public static int gc0, gcEnd;
    static int Mult { get { return 1 + Math.Min(3, combo / 10); } }

    static void Begin()
    {
        ch = charts[diff]; if (TabMap) map.Remap(ch, diff); N = ch.notes; st = new byte[N.Length]; broken = new bool[ch.phrases]; phHit = new int[ch.phrases];
        for (int i = 0; i < 5; i++) { hold[i] = -1; down[i] = autoDown[i] = false; flash[i] = press[i] = 0; }
        first = autoI = combo = maxCombo = hits = perfect = misses = ghosts = 0; score = devSum = devAbs = 0; energy = 0; sp = false; shake = spGlow = multPop = 0; lastMult = 1; popT = -9; newRec = false; skipped = 0; retap = false; LogEnd(); lgSync = 0; OffBegin(); plPts = TabMap ? Copia(map.pts) : null; plRate = TabMap ? map.rate : 1; sugOk = false; sugT.Clear(); if (TabMap) for (int i = 0; i < N.Length; i++) if (N[i].t < .2 || map.dur > 0 && N[i].t > map.dur - .5) { st[i] = 1; skipped++; if (N[i].phrase >= 0) broken[N[i].phrase] = true; }
        lastNoteEnd = 0; foreach (Note n in N) lastNoteEnd = Math.Max(lastNoteEnd, n.t + n.dur);
        endT = yt ? Math.Min(map.dur > 0 ? map.dur - .2 : 1e9, lastNoteEnd + 5) : Math.Min((double)pcm.Length / 2 / Audio.RATE, lastNoteEnd + 6) + .3;
        double from = Math.Min(-1.5, N[0].t - 3.2); resumeT = -99; Evt(Ev.Comeca, -1, 0);
        GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect(); try { GCSettings.LatencyMode = GCLatencyMode.SustainedLowLatency; } catch { }
        gc0 = GC.CollectionCount(0); under0 = Audio.underruns; fps.Reset(); inst.Reset(); fA = fL = fI = 0; skipFps = 3;
        W.SetThreadExecutionState(0x80000003);
        scr = Scr.Play; if (yt) { Yt.Load(Vid, 0); Yt.Volume(Audio.mute ? 0 : Audio.songVol); YtRestart(Math.Min(0, N[0].t - 2.5)); return; }
        frozen = false; Audio.Play(pcm, from); clock = Audio.SongTime();
    }
    public static double missA = -1, missB; static int skipped, skipFps, under0, underM;
    static double Win { get { return diff == 0 ? .11 : diff == 1 ? .10 : .085; } }
    static double Now_ { get { return clock - offF / 1000.0; } }

    static void Break() { int c = combo; combo = 0; if (c >= 10) Evt(Ev.Quebra, -1, c); }
    static void Miss(int i)
    {
        st[i] = 2; misses++; LogAdd('P', 0, N[i].t, N[i].lane); if (missA < 0) missA = clock; missB = clock; Break(); int p = N[i].phrase; if (p >= 0 && !broken[p]) { broken[p] = true; Evt(Ev.FrasePerdida, N[i].lane, 0); } popKind = 2; popT = T; Audio.Duck(); Evt(Ev.Perdida, N[i].lane, 0);
    }
    static void Press(int l, double t)
    {
        down[l] = true; press[l] = 1; if (frozen) return; if (retap) { AddTap(t); return; } double w = Win, bd = 9; int b = -1;
        for (int i = first; i < N.Length && N[i].t <= t + w; i++) if (st[i] == 0 && N[i].lane == l) { double d = Math.Abs(N[i].t - t); if (d <= w && d < bd) { bd = d; b = i; } }
        if (b < 0)
        {
            if (t < resumeT || t < N[0].t - .4 || t > lastNoteEnd) return;
            LogAdd('F', 0, 0, l); ghosts++; Break(); shake = 1; popKind = 2; popT = T; Audio.Duck(); Evt(Ev.Fora, l, 0); return;
        }
        double dv = t - N[b].t; devSum += dv; devAbs += Math.Abs(dv); LogAdd('A', dv * 1000, N[b].t, l); OffHit(b, t); hits++; combo++; if (combo > maxCombo) maxCombo = combo; st[b] = 1;
        bool pf = Math.Abs(dv) <= .035; if (pf) perfect++; popKind = pf ? 0 : 1; popT = T;
        score += 50 * Mult * (sp ? 2 : 1); if (Mult > lastMult) { multPop = 1; Evt(Ev.Mult, l, Mult); } lastMult = Mult; if (combo == 25 || combo % 50 == 0) Evt(Ev.Marco, l, combo);
        int ph = N[b].phrase; if (ph >= 0 && !broken[ph] && ++phHit[ph] == ch.phraseCount[ph]) { float e0 = energy; energy = Math.Min(1, energy + .25f); spGlow = 1; Evt(Ev.FraseOk, l, 0); if (!sp && e0 < .5f && energy >= .5f) Evt(Ev.EspecialPronto, l, 0); }
        if (N[b].dur > 0) hold[l] = b; flash[l] = 1; Evt(Ev.Acerto, l, (pf ? 1 : 0) | (ph >= 0 && !broken[ph] || sp ? 2 : 0) | (N[b].dur > 0 ? 4 : 0) | (dv < 0 ? 8 : 0));
    }
    static void Release(int l) { down[l] = false; if (hold[l] >= 0) Evt(Now_ >= N[hold[l]].t + N[hold[l]].dur - .12 ? Ev.LongaFim : Ev.LongaSolta, l, 0); hold[l] = -1; }   // solta um triz antes do fim: só o efeito é de nota completa
    static void Special() { if (!sp && energy >= .5f) { sp = true; spGlow = 1.5f; Audio.Sfx(Audio.sSpecial); Evt(Ev.EspecialLiga, -1, 0); } else if (!sp) SensSemEnergia(); }

    static void StepPlay()
    {
        if (yt)
        {
            if (YtBroken()) return; if (Yt.State == 0 && clock > 1) { Finish(); return; }
            bool run = StepYt(); if (retap) StepRetap(); if (!run) return;
        }
        else { clock += dt; double est = Audio.SongTime(), er = est - clock; if (Math.Abs(er) > .08) clock = est; else clock += er * Math.Min(1, dt * 6); }
        OffStep(); double t = Now_, sd = Math.Max(0, Math.Min(.1, t - prevT)); prevT = t;
        if (auto_)
        {
            for (int l = 0; l < 5; l++) if (autoDown[l] && (hold[l] < 0 || t >= N[hold[l]].t + N[hold[l]].dur)) { autoDown[l] = false; Release(l); }
            while (autoI < N.Length && N[autoI].t <= t) { if (autoSkip == 0 || (autoI + 1) % autoSkip != 0) { int l = N[autoI].lane; Press(l, t); autoDown[l] = true; } autoI++; }
            if (energy >= .5f) Special();
        }
        else if (robo)   // teste: joga pelo mesmo caminho das teclas de verdade
        {
            RoboPlay(t); if (scr != Scr.Play) return;
        }
        double w = Win; while (first < N.Length && (st[first] != 0 || N[first].t < t - w)) { if (st[first] == 0) { if (retap) { st[first] = 1; skipped++; } else Miss(first); } first++; }
        for (int l = 0; l < 5; l++)
        {
            int h = hold[l]; if (h < 0) continue; double e = N[h].t + N[h].dur; double a = Math.Min(t, e) - Math.Max(N[h].t, t - sd); if (a > 0) score += a * 100 * Mult * (sp ? 2 : 1);
            if (t >= e) { hold[l] = -1; flash[l] = .7f; Evt(Ev.LongaFim, l, 0); } else { flash[l] = Math.Max(flash[l], .55f); if (rng.NextDouble() < dt * 45) Spark(l, 1, false); }
        }
        if (Mult < lastMult) lastMult = Mult;
        if (sp) { energy -= (float)(dt / 16); if (energy <= 0) { energy = 0; sp = false; Evt(Ev.EspecialFim, -1, 0); } }
        if (clock > endT) Finish();
        else if (!yt && clock > endT - 1.6) Audio.FadeOut();
    }
    static void Finish()
    {
        gcEnd = GC.CollectionCount(0); underM = Audio.underruns - under0; Audio.StopSong(); if (yt) Yt.Pause(); retap = false; OffSave(); Sugere(); LogEnd(); W.SetThreadExecutionState(0x80000000); fA = fps.Avg; fL = fps.Low1(); scr = Scr.Result; Evt(Ev.Fim, -1, misses);
        if (auto_) return; string k = songs[cur].id + (!yt ? AutoKey(songs[cur]) : map.file != null ? ":arquivo" : map.tab ? ":guitarra" : map.quick ? ":rapido" : ":gravado") + "|" + diff; Rec r; if (score >= 1 && (!recs.TryGetValue(k, out r) || (long)score > r.score)) { r.score = (long)score; r.pct = 100f * hits / Tot; r.combo = maxCombo; recs[k] = r; newRec = true; SaveRecs(); }
    }
    static int Tot { get { return Math.Max(1, N.Length - skipped); } }
    static Scr pausedFrom;
    static void DoPause()
    {
        if (scr != Scr.Play && scr != Scr.Tap && scr != Scr.Rec) return; pausedFrom = scr; pauseSel = 0; SensSolta(); Audio.Sfx(Audio.sBack, .8f);
        if (scr == Scr.Rec) for (int i = 0; i < 5; i++) if (recAt[i] >= 0) RecEnd(i, Now_);
        scr = Scr.Pause; if (yt) Yt.Pause(); else Audio.StopSong(); retap = false; OffSave(); for (int i = 0; i < 5; i++) { down[i] = false; hold[i] = -1; autoDown[i] = false; }
    }
    static void Resume()
    {
        double t = clock; skipFps = 3; scr = pausedFrom;
        if (yt)
        {
            frozen = true; frozenAt = T; if (!ytPlaying) { frozen = false; return; }
            if (scr == Scr.Play) { resumeT = Now_; Yt.Seek(t - 1.5); } Yt.Play(); return;     // ao gravar, continua do ponto exato
        }
        resumeT = Now_; Audio.Play(pcm, t - 1.5); clock = Audio.SongTime();
    }
    static void ToMenu() { Audio.StopSong(); OffSave(); if (pausedFrom == Scr.Play && scr == Scr.Pause) LogEnd(); W.SetThreadExecutionState(0x80000000); if (yt) { Yt.Pause(); scr = Scr.YtMenu; ySel = map != null && map.file != null || tabAlign && mapA.file != null ? 8 : mapT != null && (map == null || map.tab) ? 6 : map == null || map.quick && mapQ == null ? 2 : map.quick ? 1 : 0; } else scr = Scr.Menu; }

    public static string Report()
    {
        int left = 0; if (st != null) foreach (byte b in st) if (b == 0) left++; CultureInfo I = CultureInfo.InvariantCulture; int tot = N == null ? 0 : N.Length;
        return "video=" + (yt ? Yt.State : -9) + " " + string.Format(I, "musica={0} dif={1} tela={2} notas={3} acertos={4} perfeitos={5} erros={6} fora={7} pendentes={8} combo={9} pontos={10} desvioMedio={11:F2}ms energia={12:F2}\nfps={13:F0} low1={14:F0} pior={15:F2}ms quadros={16} gc={17} quads={18} buffer={19} faltasAudio={20} naPartida={24} (aberto ha {25:F3}s, musica em {26:F2}s) som={21} tamanho={22}x{23}",
            songs[cur].id, diff, scr, tot, hits, perfect, misses, ghosts, left, maxCombo, (long)score, hits > 0 ? devSum / hits * 1000 : 0, energy, fps.Avg, fps.Low1(), fps.worst * 1000, fps.n, gcEnd - gc0, G.drawn, Audio.bufferFrames, Audio.underruns, Audio.device, G.W_, G.H_, scr == Scr.Result ? underM : Audio.underruns - under0, Audio.underOpen, Audio.underSong);
    }

    // ---------- calibragem ----------
    static short[] ticks; const double TP = .75, T1 = 1.5; static readonly double[] taps = new double[16]; static int nTap; static int calRes; static double calVar; static bool calDone;
    static void StartCalib()
    {
        if (ticks == null) { ticks = new short[Audio.RATE * 60 * 2]; for (double t = T1; t < 59; t += TP) { int a = (int)(t * Audio.RATE); for (int i = 0; i < 2600; i++) { double x = (double)i / Audio.RATE; short v = (short)(Math.Sin(x * 6283.18 * 1.1) * Math.Exp(-x * 75) * 26000); ticks[(a + i) * 2] = ticks[(a + i) * 2 + 1] = v; } } }
        nTap = 0; calDone = false; scr = Scr.Calib; Audio.Play(ticks, 0);
    }
    static void Tap()
    {
        if (calDone) return; double t = Audio.SongTime() - T1; if (t < TP * 3 - .25) return; double k = Math.Floor((t + .25) / TP), d = t - k * TP;   // aceita de -250 a +500 ms
        taps[nTap++] = d; if (nTap < taps.Length) return;
        double[] s = (double[])taps.Clone(); Array.Sort(s); double md = (s[7] + s[8]) / 2; calRes = (int)Math.Round(md * 1000); calVar = (s[12] - s[3]) * 500; calDone = true; Audio.StopSong(); Audio.Sfx(Audio.sOk);
    }

    // ---------- entrada ----------
    static int optSel;
    public static void OnKey(int vk, bool dn_, bool rep)
    {
        if (vk == 0x7A && dn_ && !rep) { toggleFull = true; return; }
        if (scr == Scr.Alinhar) { AlTecla(vk, dn_, rep); return; }
        if (vk == 0x10) { shift = dn_; return; }
        int l = Array.IndexOf(keys, vk);
        if (scr == Scr.Play)
        {
            if (rep) return;
            if (l >= 0 && !auto_) { if (dn_) Press(l, Now_); else Release(l); }
            else if (vk == 'R') SensR(dn_);
            else if (dn_ && vk == 0x20 && !auto_) { if (retap) { if (!frozen) AddTap(Now_); } else Special(); }
            else if (dn_ && TabMap && vk >= 0x21 && vk <= 0x28 && vk != 0x23 && vk != 0x24) { if (!frozen && !retap) TabShift(vk == 0x21 ? -TabBeat : vk == 0x22 ? TabBeat : (vk < 0x27 ? -1 : 1) * (vk == 0x25 || vk == 0x27 ? .001 : shift ? .05 : .01), vk < 0x23); }
            else if (dn_ && TabMap && vk == 8) { if (!frozen && !retap) TabUndo(); }
            else if (dn_ && (vk == 0x25 || vk == 0x27)) OffManual(vk == 0x25 ? -5 : 5);
            else if (dn_ && vk == 'T' && !auto_) { if (TabMap && map.file == null) Say("Para refazer o alinhamento, use Alinhar música no menu do vídeo"); else StartRetap(); } else if (dn_ && vk == 0x1B) DoPause();
            return;
        }
        if (scr == Scr.Tap)
        {
            if (rep || !dn_) return; if (l >= 0 || vk == 0x20) { if (!frozen) AddTap(Now_); } else if (vk == 8) { tapL.Clear(); fit = null; } else if (vk == 13) EndTap(); else if (vk == 0x1B) DoPause();
            return;
        }
        if (scr == Scr.Rec) { if (rep) return; if (l >= 0) RecKey_(l, dn_); else if (dn_ && vk == 0x1B) DoPause(); return; }
        if (!dn_) return; bool ent = vk == 0x0D && !rep, esc = vk == 0x1B && !rep;
        switch (scr)
        {
            case Scr.Menu:
                if (vk == 0x26) { cur = (cur + songs.Count - 1) % songs.Count; Audio.Sfx(Audio.sMove); }
                else if (vk == 0x28) { cur = (cur + 1) % songs.Count; Audio.Sfx(Audio.sMove); }
                else if (vk == 0x21) { cur = Math.Max(0, cur - 8); Audio.Sfx(Audio.sMove); } else if (vk == 0x22) { cur = Math.Min(songs.Count - 1, cur + 8); Audio.Sfx(Audio.sMove); }
                else if (vk == 0x25) { diff = Math.Max(0, diff - 1); Audio.Sfx(Audio.sMove); }
                else if (vk == 0x27) { diff = Math.Min(3, diff + 1); Audio.Sfx(Audio.sMove); }
                else if (ent) { Audio.Sfx(Audio.sOk); Audio.Refresh(); SaveCfg(); StartLoad(); }
                else if (vk == 'O' && !rep) { optSel = 0; scr = Scr.Options; Audio.Sfx(Audio.sOk); }
                else if (vk == 0x74 && !rep) { Scan(); Say("Lista atualizada"); needAtlas = true; }
                else if (vk == 'V' && !rep) Paste();
                else if (vk == 'F' && !rep && !hidden) { try { System.Diagnostics.Process.Start(P("musicas")); } catch (Exception e) { Log(e.ToString()); } }
                else if (esc) { if (T - escT < 3) quit = true; else { escT = T; Say("Aperte Esc de novo para sair"); } }
                break;
            case Scr.Loading: if (esc) { ldCancel = true; ldGen++; scr = yt ? Scr.YtMenu : Scr.Menu; } break;
            case Scr.Pick: PickKey(vk, ent, esc); break;
            case Scr.Pause:
                if (vk == 0x26) { pauseSel = (pauseSel + 2) % 3; Audio.Sfx(Audio.sMove); } else if (vk == 0x28) { pauseSel = (pauseSel + 1) % 3; Audio.Sfx(Audio.sMove); }
                else if (esc || ent && pauseSel == 0) { Audio.Sfx(Audio.sOk); Resume(); }
                else if (ent && pausedFrom == Scr.Rec) { if (pauseSel == 1) EndRec(); else ToMenu(); }
                else if (ent && pausedFrom == Scr.Tap) { if (pauseSel == 1) { if (tabAlign) StartAlign(mapA); else StartTap(); } else ToMenu(); }
                else if (ent && pauseSel == 1) { Audio.Sfx(Audio.sOk); Begin(); } else if (ent) { Audio.Sfx(Audio.sBack); ToMenu(); }
                break;
            case Scr.YtMenu: YtKey(vk, ent, esc); break;
            case Scr.Fone: FoneTecla(vk, rep); break;
            case Scr.Result: if (vk == 'R' && !rep) { Audio.Sfx(Audio.sOk); Begin(); } else if (vk == 'C' && !rep) SugAplica(); else if (ent || esc) { Audio.Sfx(Audio.sBack); ToMenu(); } break;
            case Scr.Options:
                if (vk == 0x26) { optSel = (optSel + 12) % 13; Audio.Sfx(Audio.sMove); } else if (vk == 0x28) { optSel = (optSel + 1) % 13; Audio.Sfx(Audio.sMove); }
                else if (esc || ent && optSel == 12) { SaveCfg(); Audio.Sfx(Audio.sBack); scr = Scr.Menu; }
                else if (vk == 'Z' && !rep) FoneDesfaz(); else if (vk == 0x25 || vk == 0x27 || ent && optSel > 1) Opt(vk == 0x25 ? -1 : 1, ent);     // Enter em cima do atraso não muda o atraso
                break;
            case Scr.Calib:
                if (esc) { Audio.StopSong(); Audio.Sfx(Audio.sBack); scr = Scr.Options; }
                else if (calDone && ent) { int o = offLocal; offLocal = Math.Max(-200, Math.Min(500, calRes)); offYt = Math.Max(-200, Math.Min(500, offYt + offLocal - o)); SaveCfg(); Audio.Sfx(Audio.sOk); scr = Scr.Options; }
                else if (calDone && vk == 'R' && !rep) StartCalib();
                else if (!rep && (l >= 0 || vk == 0x20)) Tap();
                break;
        }
    }
    static void Opt(int d, bool ent)
    {
        switch (optSel)
        {
            case 0: offLocal = Math.Max(-200, Math.Min(500, offLocal + d * 5)); break;
            case 1: offYt = Math.Max(-200, Math.Min(500, offYt + d * 5)); break;
            case 2: autoCal = !autoCal; break;
            case 3: if (ent) StartCalib(); return;
            case 4: approach = (float)Math.Round(Math.Max(.7, Math.Min(3.5, approach - d * .1)), 1); break;
            case 5: Audio.songVol = (float)Math.Round(Math.Max(0, Math.Min(1, Audio.songVol + d * .05)), 2); break;
            case 6: Audio.sfxVol = (float)Math.Round(Math.Max(0, Math.Min(1, Audio.sfxVol + d * .05)), 2); break;
            case 7: { int i = Array.IndexOf(lims, fpsLim); fpsLim = lims[(i + d + lims.Length) % lims.Length]; G.SetVsync(fpsLim == -1); break; }
            case 8: toggleFull = true; break;
            case 9: showFps = !showFps; break;
            case 10: efeitos = (efeitos + d + 3) % 3; break;
            case 11: tremor = !tremor; break;
        }
        Audio.Sfx(Audio.sMove);
    }
    public static bool needAtlas;
    public static void FocusLost() { shift = ctrl = arr = false; SensSolta(); if (hidden || auto_) return; if (scr == Scr.Alinhar) AlFoco(); else DoPause(); }

    static void DrawPlay()
    {
        double t = Now_; FxTremor(); DrawBoard(t, ch.beats);
        DrawNotas(t); DrawFx(); DrawAviso(); G.dx = G.dy = 0; Hud(t); DrawSens(t);
    }

    // ---------- quadro ----------
    public static void Frame(double now, double d)
    {
        T = now; dt = Math.Min(d, .1);
        if (scr == Scr.Play)
        {
            if (skipFps > 0) skipFps--; else { fps.Add(d); inst.Add(d); }
            if (T - fT > .5) { fT = T; if (inst.n > 0) fI = inst.Avg; inst.Reset(); fA = fps.Avg; fL = fps.Low1(); }
            StepPlay();
        }
        else if (scr == Scr.Tap) StepTap(); else if (scr == Scr.Rec) StepRec(); else if (scr == Scr.Alinhar) StepAl(); else if (scr == Scr.Pause) RoboPause();
        if (scr == Scr.Menu) FoneVe(); if (ShowsVideo) FixTitle();
        if (scr == Scr.Loading && ldDone && yt) FileReady(); else if (scr == Scr.Loading && ldDone) { if (ldErr != null) { Say(ldErr); scr = Scr.Menu; } else Begin(); }
        if (scr != Scr.Menu) recK[0] = recK[1] = recK[2] = recK[3] = -1;
        float fd = (float)dt; if (scr != Scr.Pause) { for (int l = 0; l < 5; l++) { flash[l] = Math.Max(0, flash[l] - fd * 5.5f); press[l] = down[l] ? 1 : Math.Max(0, press[l] - fd * 12); } multPop = Math.Max(0, multPop - fd * 3); spGlow = Math.Max(0, spGlow - fd * 1.6f); }
        if (scr != Scr.Pause) { FxStep(fd); PistaStep(fd); HudStep(fd); SensStep(fd); } MenuStep(fd);
        if (Yt.fake) return; G.dx = G.dy = 0; G.Begin(); Embers(scr == Scr.Play || scr == Scr.Pause ? .55f : 1);
        switch (scr) { case Scr.Menu: DrawMenu(); break; case Scr.Loading: DrawLoading(); break; case Scr.Pick: DrawPick(); break; case Scr.Alinhar: DrawAl(); break; case Scr.Play: DrawPlay(); break; case Scr.Pause: if (pausedFrom == Scr.Play) DrawPlay(); else if (pausedFrom == Scr.Rec) DrawRec(); DrawPause(); break; case Scr.Result: DrawResult(); break; case Scr.Options: DrawOptions(); break; case Scr.Calib: DrawCalib(); break; case Scr.Fone: DrawFone(); break; case Scr.YtMenu: DrawYtMenu(); break; case Scr.Tap: DrawTap(); break; case Scr.Rec: DrawRec(); break; }
        float ma = (float)Math.Min(1, 3 - (T - msgT)); if (ma > 0 && msg.Length > 0 && scr == Scr.Alinhar && (al == Et.Fino || al == Et.Prova || al == Et.Onde || al == Et.FVer)) { G.Rect(0, 100, Vx - 20, 50, G.C(cBlk, .85f * ma)); G.Text(G.small, msg, cx, 110, 1, G.C(cHot, ma), 1); } else if (ma > 0 && msg.Length > 0) { G.Rect(0, G.VH - 160, G.VW, 50, G.C(cBlk, .85f * ma)); G.Text(G.small, msg, G.VW / 2, G.VH - 150, 1, G.C(cHot, ma), 1); }
        G.End();
    }
}
