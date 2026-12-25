// Entrada do programa: janela, laço principal e modo de teste oculto.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Threading;

static unsafe class Program
{
    static readonly W.WndProcD proc = WndProc;   // campo estático: o coletor de lixo não pode levar o delegate
    static readonly int[] ev = new int[256]; static int evR, evW; static bool active = true, resized, lost; static double lostAt; static IntPtr arrow;

    static IntPtr WndProc(IntPtr h, uint m, IntPtr w, IntPtr l)
    {
        switch (m)
        {
            case 0x100: Push((int)w | 1 << 16 | (((long)l >> 30 & 1) != 0 ? 1 << 17 : 0)); return IntPtr.Zero;
            case 0x101: Push((int)w); return IntPtr.Zero;
            case 0x200: case 0x201: case 0x202: if (m == 0x201) SetCapture(h); else if (m == 0x202) ReleaseCapture(); Game.Mouse((int)m - 0x200, (short)((long)l & 0xFFFF), (short)((long)l >> 16 & 0xFFFF)); return IntPtr.Zero;
            case 0x10: Game.quit = true; return IntPtr.Zero;
            case 0x05: if ((int)w != 1) resized = true; return IntPtr.Zero;
            case 0x08: active = false; lost = true; lostAt = W.Now(); break;
            case 0x07: active = true; lost = false; break;
            case 0x14: return (IntPtr)1;
            case 0x20: if (((long)l & 0xFFFF) == 1) { W.SetCursor(Game.full && !Game.ShowsVideo ? IntPtr.Zero : arrow); return (IntPtr)1; } break;
            case 0x112: if (((long)w & 0xFFF0) == 0xF100) return IntPtr.Zero; break;   // Alt não congela o jogo
        }
        return W.DefWindowProcW(h, m, w, l);
    }
    [DllImport("user32")] static extern IntPtr SetCapture(IntPtr h); [DllImport("user32")] static extern int ReleaseCapture();
    static void Push(int e) { int n = (evW + 1) & 255; if (n != evR) { ev[evW] = e; evW = n; } }

    static void ApplyFull(IntPtr h)
    {
        int sw = W.GetSystemMetrics(0), sh = W.GetSystemMetrics(1);
        if (Game.full) { W.SetWindowLongPtr(h, -16, unchecked((IntPtr)(int)0x90000000)); W.SetWindowPos(h, IntPtr.Zero, 0, 0, sw, sh, 0x20 | 0x40); }
        else { int w = sw * 3 / 4, hh = sh * 3 / 4; W.SetWindowLongPtr(h, -16, (IntPtr)0x10CF0000); W.SetWindowPos(h, IntPtr.Zero, (sw - w) / 2, (sh - hh) / 2, w, hh, 0x20 | 0x40); }
        resized = true;
    }
    static void Size(IntPtr h, out int w, out int hh) { W.RECT r; W.GetClientRect(h, &r); w = r.r; hh = r.b; }

    // roteiro de teste: "segundos:tecla" ou "segundos:foto=nome", separados por vírgula
    struct Act { public double t; public int vk; public string shot; public bool up; }
    static int Vk(string s) { switch (s) { case "Enter": return 13; case "Esc": return 27; case "Espaco": return 32; case "Cima": return 38; case "Baixo": return 40; case "Esq": return 37; case "Dir": return 39; case "F5": return 0x74; case "PageUp": return 33; case "PageDown": return 34; case "Apaga": return 8; case "Shift": return 16; case "Ctrl": return 17; default: return s[0]; } }

    [MTAThread]
    static int Main(string[] a)
    {
        Game.dir = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
        try { return Run(a); }
        catch (Exception e) { Game.Log(e.ToString()); if (!Game.hidden) W.MessageBoxW(IntPtr.Zero, "O BRASA encontrou um erro e precisou fechar.\n\n" + e.Message + "\n\nOs detalhes estão em dados\\erros.log.", "BRASA", 0x10); return 1; }
    }

    static int Run(string[] a)
    {
        string song = null, report = null, shots = null; int dif = 1; double limit = 0; List<Act> acts = new List<Act>(); CultureInfo I = CultureInfo.InvariantCulture; int fixedOff = int.MinValue, ytDo = -1, limArg = 0; string link = null, arq = null; bool manual = false, auto2 = false;
        for (int i = 0; i < a.Length; i++) switch (a[i])
            {
                case "--auto": Game.auto_ = true; break;
                case "--oculto": Game.hidden = true; Audio.mute = true; break;
                case "--robo": Game.robo = true; break;
                case "--atraso-robo": Game.roboLate = double.Parse(a[++i], I); break;
                case "--tremor": Game.roboJit = double.Parse(a[++i], I); break;
                case "--bate": { string[] b = a[++i].Split(';'); Game.tapBpm = double.Parse(b[0], I); Game.tapT0 = double.Parse(b[1], I); Game.tapJit = double.Parse(b[2], I); Game.tapN = int.Parse(b[3]); break; }
                case "--grava": { string[] b = a[++i].Split(';'); Game.recBpm = double.Parse(b[0], I); Game.recJit = double.Parse(b[1], I); break; }
                case "--salta": { string[] b = a[++i].Split(';'); Game.seekAt = double.Parse(b[0], I); Game.seekTo = double.Parse(b[1], I); break; }
                case "--pausa": Game.pauseAt = double.Parse(a[++i], I); break;
                case "--rebate": Game.retapAt = double.Parse(a[++i], I); break;
                case "--arquivo": arq = a[++i]; break;
                case "--yt": ytDo = int.Parse(a[++i]); break;
                case "--guitarra": { string[] b = a[++i].Split(';'); Game.simStart = double.Parse(b[0], I); Game.simRate = double.Parse(b[1], I); Game.tapBpm = 100 / Game.simRate; Game.tapJit = double.Parse(b[2], I); break; }
                case "--link": link = a[++i]; break;
                case "--limite": limArg = int.Parse(a[++i]); break;
                case "--marca": Game.marca = a[++i]; break;
                case "--manual": Game.autoCal = false; manual = true; break;
                case "--simulado": Yt.fake = true; break;
                case "--duracao": Yt.fakeDur = double.Parse(a[++i], I); break;
                case "--humano": { string[] b = a[++i].Split(';'); Game.hum = new double[b.Length]; for (int q = 0; q < b.Length; q++) Game.hum[q] = double.Parse(b[q], I); break; }
                case "--sem-webview": Yt.testNoRuntime = true; break;
                case "--autoajuste": auto2 = true; break;
                case "--onda": { string[] b = a[++i].Split(';'); Game.ondaA = double.Parse(b[0], I); Game.ondaP = double.Parse(b[1], I); break; }
                case "--alinha": { string[] b = a[++i].Split(';'); Game.alModo = int.Parse(b[0]); Game.alPassadas = int.Parse(b[1]); Game.alMao = double.Parse(b[2], I); break; }
                case "--traco": Game.trace = new List<double[]>(); break;
                case "--mudo": Audio.mute = true; break;
                case "--ouvir": { string[] b = a[++i].Split(';'); return Ouvir(b[0], b[1], b.Length > 2 ? double.Parse(b[2], I) : 0, b.Length > 3 ? double.Parse(b[3], I) : 0); }
                case "--erra": Game.autoSkip = int.Parse(a[++i]); break;
                case "--musica": song = a[++i]; break;
                case "--dif": dif = int.Parse(a[++i]); break;
                case "--seg": limit = double.Parse(a[++i], I); break;
                case "--relatorio": report = a[++i]; break;
                case "--fotos": shots = a[++i]; break;
                case "--atraso": fixedOff = int.Parse(a[++i]); break;
                case "--roteiro": foreach (string s in a[++i].Split(',')) { int c = s.IndexOf(':'); Act x = new Act(); x.t = double.Parse(s.Substring(0, c), I); string k = s.Substring(c + 1); if (k.StartsWith("foto=")) x.shot = k.Substring(5); else { if (k[0] == '-') { x.up = true; k = k.Substring(1); } x.vk = Vk(k); } acts.Add(x); } break;
            }
        W.SetProcessDPIAware(); W.timeBeginPeriod(1);
        Game.LoadAll(); if (fixedOff != int.MinValue) Game.offLocal = Game.offYt = fixedOff; if (Game.hidden) { Game.fpsLim = limArg; Game.autoCal = auto2 && !manual; }
        W.WNDCLASSEX c2 = new W.WNDCLASSEX(); c2.cbSize = Marshal.SizeOf(typeof(W.WNDCLASSEX)); c2.style = 0x20; c2.lpfnWndProc = Marshal.GetFunctionPointerForDelegate(proc); c2.hInstance = W.GetModuleHandleW(IntPtr.Zero); arrow = c2.hCursor = W.LoadCursorW(IntPtr.Zero, (IntPtr)32512); c2.lpszClassName = "BrasaJanela"; W.RegisterClassExW(ref c2);
        int sw = W.GetSystemMetrics(0), sh = W.GetSystemMetrics(1);
        IntPtr h = W.CreateWindowExW(0, "BrasaJanela", "BRASA", 0x80000000, 0, 0, sw, sh, IntPtr.Zero, IntPtr.Zero, c2.hInstance, IntPtr.Zero); if (h == IntPtr.Zero) throw new Exception("Não foi possível criar a janela");
        G.InitGL(h); int w = sw, hh = sh;
        if (Game.hidden) G.Offscreen(sw, sh);           // nunca mostra a janela; desenha em memória de vídeo
        else { ApplyFull(h); W.SetForegroundWindow(h); Size(h, out w, out hh); G.SetVsync(Game.fpsLim == -1); }
        G.Build(w, hh, Game.Chars()); resized = false; Audio.Start(); Prejit(); try { Thread.CurrentThread.Priority = ThreadPriority.AboveNormal; } catch { }

        double t0 = W.Now(), last = t0, next = t0; int ai = 0; W.MSG m; bool started = false; int fgN = 0, frN = 0; double resAt = 0;
        while (!Game.quit)
        {
            while (W.PeekMessageW(&m, IntPtr.Zero, 0, 0, 1) != 0) { W.TranslateMessage(&m); W.DispatchMessageW(&m); }
            if (Game.toggleFull) { Game.toggleFull = false; if (!Game.hidden) { Game.full = !Game.full; ApplyFull(h); Game.SaveCfg(); } }
            if ((resized || Game.needAtlas) && !Game.hidden) { Size(h, out w, out hh); if (w > 0 && hh > 0) { if (w != G.W_ || hh != G.H_ || Game.needAtlas) { G.Build(w, hh, Game.Chars()); last = W.Now(); } resized = Game.needAtlas = false; } }
            if (lost && !Game.hidden)
            {
                // clicar no vídeo (pular anúncio, por exemplo) não pausa: o foco volta para o jogo
                IntPtr fg = W.GetForegroundWindow(); double q = W.Now() - lostAt; bool own = fg == h || Yt.Hwnd != IntPtr.Zero && fg == Yt.Hwnd;
                if (own) { if (q > .35) { W.SetForegroundWindow(h); W.SetFocus(h); lostAt = W.Now(); } } else if (q > .06) { lost = false; Game.FocusLost(); }
            }
            if (!Game.hidden) { W.POINT o; o.x = o.y = 0; W.ClientToScreen(h, &o); Game.PlaceVideo(o.x, o.y, active || lost); } else Game.PlaceVideo(0, 0, true);
            if (!active && !lost && !Game.hidden && Game.scr != Scr.Play) Thread.Sleep(15);     // em segundo plano, não gasta a máquina
            int lim = Game.fpsLim > 0 ? Game.fpsLim : Game.scr == Scr.Play || Game.hidden ? 0 : 240;   // menus não precisam de mais que 240
            if (lim > 0) { next = Math.Max(next + 1.0 / lim, W.Now() - .002); double r; while ((r = next - W.Now()) > 0) if (r > .002) Thread.Sleep(1); else Thread.SpinWait(40); }
            double now = Yt.fake ? last + .004 : W.Now(), dt = now - last; last = now; if (Yt.fake) Yt.FakeStep(dt);
            while (evR != evW) { int e = ev[evR]; evR = (evR + 1) & 255; Game.OnKey(e & 0xFFFF, (e & 1 << 16) != 0, (e & 1 << 17) != 0); }
            if (song != null && !started) { started = true; if (!Game.Select(song, dif)) throw new Exception("Música de teste não encontrada: " + song); Game.OnKey(13, true, false); }
            if (link != null && !started) { started = true; Game.SetDif(dif); Game.AddLink(link); }
            if (ytDo >= 0 && Game.scr == Scr.YtMenu && Yt.Duration > 0) { int k = ytDo; ytDo = -1; if (arq != null) Game.PickFile(arq); Game.YtDo(k); }
            string shot = null; while (ai < acts.Count && now - t0 >= acts[ai].t) { if (acts[ai].shot != null) shot = acts[ai].shot; else Game.OnKey(acts[ai].vk, !acts[ai].up, false); ai++; if (shot != null) break; }
            Game.Frame(now - t0, dt);
            if (Game.scr == Scr.Play) { frN++; if (active) fgN++; }
            if (shot != null) G.Shot(Path.Combine(shots, shot + ".png"));
            if (Game.hidden) { if (!Yt.fake) GL.glFinish(); } else G.Swap();
            if (Game.scr == Scr.Result && resAt == 0) resAt = now; if (Game.scr != Scr.Result) resAt = 0;
            if (limit > 0 && now - t0 > limit) { Game.FinishRec(); break; }
            if (report != null && acts.Count == ai && resAt > 0 && now - resAt > .5) { if (shots != null) { Game.Frame(now - t0, dt); G.Shot(Path.Combine(shots, "resultado.png")); } break; }
        }
        if (report != null) File.WriteAllText(report, Game.Report() + "\n" + Game.YtReport() + "\n" + G.glInfo + " | janela " + (Game.hidden ? "oculta" : "visível, em primeiro plano em " + fgN + " de " + frN + " quadros") + " glErro=" + GL.glGetError() + "\n");
        if (Game.trace != null && report != null) { string s = ""; foreach (double[] x in Game.trace) s += string.Format(I, "{0:F4} {1:F5} {2:F5} {3:F5}\n", x[0], x[1], x[2], x[3]); File.WriteAllText(report + ".traco", s); }
        Game.LogEnd(); Game.SaveCfg(); Yt.Close(); Audio.Stop(); W.SetThreadExecutionState(0x80000000); W.DestroyWindow(h); return 0;
    }

    /// Teste: toca o vídeo sem som e sem janela e grava em arquivo a energia por faixa de frequência, com o tempo do vídeo. Uso: --ouvir "ID;saida.txt[;segundos[;inicio]]"
    static int Ouvir(string id, string saida, double seg, double de)
    {
        CultureInfo I = CultureInfo.InvariantCulture; Game.hidden = true; Game.marca = "ouvir_" + id + "_"; Yt.tap = true; Yt.Start(Path.Combine(Game.dir, "build/teste_ouvir_" + id + "_dados/webview2"), true);
        double t0 = W.Now(); while (!Yt.Ready && Yt.Fail == null && W.Now() - t0 < 40) Thread.Sleep(50);
        if (!Yt.Ready) { File.WriteAllText(saida, "# erro: player " + Yt.Fail + "\n"); Yt.Close(); return 2; }
        Yt.Place(0, 0, 640, 360, true); Yt.Load(id, de); Yt.Volume(1); Yt.Play();
        using (StreamWriter w = new StreamWriter(saida, false))
        {
            double start = W.Now(), last = start; int st = -99; bool tocou = false;
            while (true)
            {
                Thread.Sleep(200); foreach (string s in Yt.TapDrain()) w.WriteLine(s);
                int s2 = Yt.State; double now = W.Now(); if (s2 == 1) tocou = true; if (s2 != st) { st = s2; w.WriteLine("# estado " + s2 + " " + (now - start).ToString("F2", I) + " duracao " + Yt.Duration.ToString("F3", I)); w.Flush(); }
                if (Yt.Err != 0 || Yt.Fail != null) { w.WriteLine("# erro " + Yt.Err + " " + Yt.Fail); break; }
                if (tocou && s2 == 0) break; if (seg > 0 && now - start > seg) break; if (now - start > 1200) break;
                if (s2 != 1 && s2 != 3 && now - last > 3) { last = now; Yt.Play(); }
            }
            Thread.Sleep(300); foreach (string s in Yt.TapDrain()) w.WriteLine(s); w.WriteLine("# fim duracao " + Yt.Duration.ToString("F3", I));
        }
        Yt.Close(); return 0;
    }

    // compila tudo antes da partida, para não travar no primeiro uso de cada função
    static void Prejit()
    {
        foreach (Type t in Assembly.GetExecutingAssembly().GetTypes()) if (!t.ContainsGenericParameters)
                foreach (MethodInfo mi in t.GetMethods(BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                    if (!mi.IsAbstract && !mi.ContainsGenericParameters && (mi.Attributes & MethodAttributes.PinvokeImpl) == 0) try { RuntimeHelpers.PrepareMethod(mi.MethodHandle); } catch { }
    }
}
