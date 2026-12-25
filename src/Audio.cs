// Saída de áudio WASAPI. O relógio da partida sai daqui: posição tocada de verdade pela placa de som.
using System;
using System.Runtime.InteropServices;
using System.Threading;

static unsafe class Audio
{
    public const int RATE = 44100;
    static readonly object lk = new object();
    static Thread th; static volatile bool quit, reopen;
    public static volatile bool mute; public static volatile string device = "";
    public static float songVol = .85f, sfxVol = .6f;
    public static int bufferFrames; public static int underruns; public static double underOpen = -1, underSong = -99;   // quando foi a última falha: desde a abertura do dispositivo e na música

    // relógio global, em quadros de áudio
    static long written; static double playedAt, playedFrames;
    // música
    static short[] song; static int songLen; static long mapOff; static bool playing; static float gain, gainTarget = 1, duck = 1, duckT = 1;
    // efeitos
    struct Voice { public float[] d; public int p; public float g; }
    static Voice[] v = new Voice[16];
    public static float[] sMiss, sMove, sOk, sSpecial, sReady, sBack, sMarco, sFim, sFimOk;

    public static void Start()
    {
        MakeSfx();
        th = new Thread(Run); th.IsBackground = true; th.Priority = ThreadPriority.Highest; th.SetApartmentState(ApartmentState.MTA); th.Start();
    }
    public static void Stop() { quit = true; if (th != null) th.Join(1000); }
    /// reabre o dispositivo padrão (caso o fone tenha sido trocado)
    public static void Refresh() { reopen = true; }

    public static void Play(short[] pcm, double fromSec)
    {
        lock (lk) { song = pcm; songLen = pcm.Length / 2; mapOff = written - (long)(fromSec * RATE); playing = true; gain = 0; gainTarget = 1; duck = duckT = 1; }
    }
    public static void StopSong() { lock (lk) { playing = false; } }
    public static void FadeOut() { lock (lk) { gainTarget = 0; } }
    public static void Duck() { lock (lk) { duck = .45f; duckT = 1; } }
    /// segundo da música que está saindo na placa neste instante
    public static double SongTime()
    {
        lock (lk)
        {
            double e = playedFrames + (W.Now() - playedAt) * RATE; if (e > written) e = written;
            return (e - mapOff) / RATE;
        }
    }
    public static void Sfx(float[] d, float g = 1)
    {
        lock (lk) { int b = 0; for (int i = 0; i < v.Length; i++) { if (v[i].d == null) { b = i; break; } if (v[i].p > v[b].p) b = i; } v[b].d = d; v[b].p = 0; v[b].g = g; }
    }

    static void Mix(float* o, int n)
    {
        lock (lk)
        {
            for (int i = 0; i < n * 2; i++) o[i] = 0;
            if (playing)
            {
                long p = written - mapOff;
                fixed (short* s = song)
                    for (int i = 0; i < n; i++, p++)
                    {
                        gain += (gainTarget - gain) * .0006f; duck += (duckT - duck) * .00025f;
                        if (p < 0 || p >= songLen) continue;
                        float g = gain * duck * songVol / 32768f; o[i * 2] = s[p * 2] * g; o[i * 2 + 1] = s[p * 2 + 1] * g;
                    }
            }
            for (int k = 0; k < v.Length; k++)
            {
                if (v[k].d == null) continue; float[] d = v[k].d; int p = v[k].p; float g = v[k].g * sfxVol;
                for (int i = 0; i < n && p < d.Length; i++, p++) { o[i * 2] += d[p] * g; o[i * 2 + 1] += d[p] * g; }
                v[k].p = p; if (p >= d.Length) v[k].d = null;
            }
            if (mute) for (int i = 0; i < n * 2; i++) o[i] = 0;
            else for (int i = 0; i < n * 2; i++) { float x = o[i]; if (x > 1) o[i] = 1; else if (x < -1) o[i] = -1; }
            written += n;
        }
    }

    static int Rel(void* p) { if (p == null) return 0; return ((delegate* unmanaged[Stdcall]<void*, uint>)(*(void***)p)[2])(p) == 0 ? 0 : 1; }
    static void* Vt(void* p, int i) { return (*(void***)p)[i]; }

    static void Run()
    {
        W.CoInitializeEx(IntPtr.Zero, 0); uint ti = 0; W.AvSetMmThreadCharacteristicsW("Pro Audio", &ti);
        IntPtr ev = W.CreateEventW(IntPtr.Zero, 0, 0, IntPtr.Zero);
        while (!quit)
        {
            reopen = false;
            if (!Session(ev)) Silent(1.0);   // sem placa de som: relógio de software até ela voltar
        }
        W.CloseHandle(ev);
    }

    static bool Session(IntPtr ev)
    {
        void* en = null, dev = null, cl = null, rn = null, ck = null; bool ok = false;
        Guid cE = new Guid("BCDE0395-E52F-467C-8E3D-C4579291692E"), iE = new Guid("A95664D2-9614-4F35-A746-DE8DB63617E6");
        Guid iC = new Guid("1CB9AD4C-DBFA-4C32-B178-C2F568A703B2"), iR = new Guid("F294ACFC-3146-4483-A7BF-ADDCA7C260E2"), iK = new Guid("CD63314F-3FBA-4A1B-812C-EF96358728E7");
        try
        {
            if (W.CoCreateInstance(&cE, IntPtr.Zero, 23, &iE, &en) < 0) return false;
            if (((delegate* unmanaged[Stdcall]<void*, int, int, void**, int>)Vt(en, 4))(en, 0, 0, &dev) < 0) return false;
            if (((delegate* unmanaged[Stdcall]<void*, Guid*, uint, void*, void**, int>)Vt(dev, 3))(dev, &iC, 23, null, &cl) < 0) return false;
            byte* f = stackalloc byte[18]; *(ushort*)f = 3; *(ushort*)(f + 2) = 2; *(uint*)(f + 4) = RATE; *(uint*)(f + 8) = RATE * 8; *(ushort*)(f + 12) = 8; *(ushort*)(f + 14) = 32; *(ushort*)(f + 16) = 0;
            if (((delegate* unmanaged[Stdcall]<void*, int, uint, long, long, void*, void*, int>)Vt(cl, 3))(cl, 0, 0x40000u | 0x80000000u | 0x08000000u, 300000, 0, f, null) < 0) return false;
            uint size; ((delegate* unmanaged[Stdcall]<void*, uint*, int>)Vt(cl, 4))(cl, &size); bufferFrames = (int)size;
            if (((delegate* unmanaged[Stdcall]<void*, IntPtr, int>)Vt(cl, 13))(cl, ev) < 0) return false;
            if (((delegate* unmanaged[Stdcall]<void*, Guid*, void**, int>)Vt(cl, 14))(cl, &iR, &rn) < 0) return false;
            if (((delegate* unmanaged[Stdcall]<void*, Guid*, void**, int>)Vt(cl, 14))(cl, &iK, &ck) < 0) return false;
            ulong freq; ((delegate* unmanaged[Stdcall]<void*, ulong*, int>)Vt(ck, 3))(ck, &freq);
            var getPad = (delegate* unmanaged[Stdcall]<void*, uint*, int>)Vt(cl, 6);
            var getBuf = (delegate* unmanaged[Stdcall]<void*, uint, float**, int>)Vt(rn, 3);
            var relBuf = (delegate* unmanaged[Stdcall]<void*, uint, uint, int>)Vt(rn, 4);
            var getPos = (delegate* unmanaged[Stdcall]<void*, ulong*, ulong*, int>)Vt(ck, 4);
            long baseF = written; bool started = false; ok = true; device = "WASAPI";
            while (!quit && !reopen)
            {
                uint pad; if (getPad(cl, &pad) < 0) break;
                if (started && pad == 0) { underruns++; underOpen = (double)(written - baseF) / RATE; underSong = playing ? (double)(written - mapOff) / RATE : -99; }
                uint av = size - pad;
                if (av > 0)
                {
                    float* b; if (getBuf(rn, av, &b) < 0) break;
                    Mix(b, (int)av); if (relBuf(rn, av, 0) < 0) break;
                }
                if (!started) { if (((delegate* unmanaged[Stdcall]<void*, int>)Vt(cl, 10))(cl) < 0) break; started = true; }
                ulong pos, q; if (getPos(ck, &pos, &q) < 0) break;
                lock (lk) { playedFrames = baseF + (double)pos / freq * RATE; playedAt = q * 1e-7; }
                W.WaitForSingleObject(ev, 200);
            }
            if (started) ((delegate* unmanaged[Stdcall]<void*, int>)Vt(cl, 11))(cl);
            return ok;
        }
        finally { Rel(ck); Rel(rn); Rel(cl); Rel(dev); Rel(en); }
    }

    static void Silent(double secs)
    {
        device = "sem placa de som"; float* tmp = stackalloc float[1024]; double t0 = W.Now(); long b = written;
        while (!quit && !reopen && W.Now() - t0 < secs)
        {
            while (written - b < (W.Now() - t0 + .02) * RATE) Mix(tmp, 512);
            lock (lk) { playedFrames = b + (W.Now() - t0) * RATE; playedAt = W.Now(); }
            Thread.Sleep(5);
        }
    }

    // ---------- efeitos: metal batido na bigorna ----------
    // Todos usam as notas lá, dó, mi, sol, para combinarem entre si, e saem com o pico exato pedido (.18 a .30, já baixo).
    delegate double Fn(double t);
    static float[] Mk(double secs, double pico, Fn f)
    {
        int n = (int)(secs * RATE); double[] x = new double[n]; double m = 1e-9; float[] d = new float[n];
        for (int i = 0; i < n; i++) { double t = (double)i / RATE; x[i] = f(t) * Math.Min(1, (secs - t) * 40); m = Math.Max(m, Math.Abs(x[i])); }
        for (int i = 0; i < n; i++) d[i] = (float)(x[i] / m * pico); return d;
    }
    /// barra de metal: som principal mais os harmônicos tortos de uma barra livre, que somem antes. atk: segundos até a força toda; brilho: 0 abafado, 1 claro
    static double Bar(double t, double hz, double cai, double atk, double brilho)
    {
        if (t <= 0) return 0; double w = Math.PI * 2 * hz * t, a = Math.Min(1, t / atk); a = a * a * (3 - 2 * a);
        return a * (Math.Sin(w) * Math.Exp(-cai * t) + brilho * (.34 * Math.Sin(w * 2.756) * Math.Exp(-cai * 2.4 * t) + .13 * Math.Sin(w * 5.404) * Math.Exp(-cai * 5 * t)));
    }
    static void MakeSfx()
    {
        Random r = new Random(7); double a = 0, b = 0, c = 0;
        const double LA = 220, DO = 261.63, MI = 329.63, SOL = 392;
        sMove = Mk(.07, .18, t => Bar(t, MI * 2, 62, .002, .5));
        sOk = Mk(.34, .26, t => Bar(t, LA * 2, 15, .003, .8) + .75 * Bar(t - .06, MI * 2, 13, .003, .7));
        sBack = Mk(.26, .22, t => .8 * Bar(t, MI * 2, 24, .003, .4) + Bar(t - .055, LA * 2, 20, .003, .3));
        // erro: pancada abafada e grave, sem agudo que canse
        sMiss = Mk(.13, .20, t => { a += (r.NextDouble() * 2 - 1 - a) * .06; b += (a - b) * .12; return (Math.Sin(Math.PI * 2 * LA / 2 * t) * Math.Exp(-t * 34) + 2.2 * b * Math.Exp(-t * 45)) * Math.Min(1, t * 250); });
        // presos a uma nota: entram macios, porque no fone sem fio chegam um pouco depois dela
        sReady = Mk(.60, .20, t => Bar(t, SOL * 2, 9, .030, .35) + .8 * Bar(t - .08, DO * 4, 8, .030, .25));
        sMarco = Mk(.75, .20, t => Bar(t, LA * 2, 8, .035, .4) + .8 * Bar(t - .09, MI * 2, 7, .035, .35) + .6 * Bar(t - .18, LA * 4, 7, .035, .25));
        // especial: o fole sopra e o ferro grande soa
        sSpecial = Mk(1.1, .30, t => { double k = .02 + .16 * Math.Min(1, t * 2.2); c += (r.NextDouble() * 2 - 1 - c) * k; return 1.5 * c * Math.Min(1, t * 7) * Math.Exp(-t * 4.2) + .7 * Bar(t, LA / 2, 4, .010, .5) + .45 * Bar(t - .05, LA * 2, 5, .020, .5) + .35 * Bar(t - .12, MI * 2, 5, .020, .4); });
        sFim = Mk(1.3, .24, t => Bar(t, MI * 2, 6, .006, .5) + .9 * Bar(t - .16, DO * 2, 5, .006, .4) + Bar(t - .34, LA, 3.6, .008, .5));
        sFimOk = Mk(1.9, .30, t => .8 * Bar(t, DO * 2, 6, .005, .7) + .8 * Bar(t - .12, MI * 2, 5.5, .005, .7) + .8 * Bar(t - .24, SOL * 2, 5, .005, .6) + Bar(t - .38, DO * 4, 3.2, .006, .5) + .7 * Bar(t - .38, DO, 3, .008, .6));
    }
}
