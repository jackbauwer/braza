// "Forja da Madrugada": música de demonstração original, composta e sintetizada aqui.
// O mapa sai da própria partitura, então cada nota cai exatamente no som.
using System;
using System.Collections.Generic;

static class Demo
{
    public const string Title = "Forja da Madrugada";
    const int R = Audio.RATE; const double BPM = 132, ST = 60 / BPM / 4;   // ST = semicolcheia
    public const double T0 = 1.0;                                          // silêncio antes do primeiro compasso
    class Ev { public int step, len, midi; }
    static List<Ev> lead; static int bars; public static double[][] Truth() { List<double[]> r = new List<double[]>(); foreach (Ev e in lead) r.Add(new[] { T0 + e.step * ST, e.len * ST, e.midi }); return r.ToArray(); }
    public static List<double> hits;   // instantes reais dos ataques, para os testes

    // Um símbolo por semicolcheia: nota, "-" continua, "." silêncio
    static readonly string[] riffA = {
        "a4 . a4 c5 . a4 d5 . e5 - d5 . c5 . a4 .",
        "a4 . a4 c5 . a4 d5 . c5 - g4 . a4 - - -",
        "f4 . f4 a4 . f4 c5 . d5 - c5 . a4 . f4 .",
        "g4 . g4 b4 . g4 d5 . e5 - d5 . b4 - - -" };
    static readonly string[] refrao = {
        "a5 - - - - - g5 - e5 - - - c5 - d5 -",
        "e5 - - - - - - - . . c5 - d5 - e5 -",
        "f5 - - - - - e5 - c5 - - - a4 - c5 -",
        "d5 - - - - - - - g5 - e5 - d5 - b4 -",
        "a5 - - - - - g5 - e5 - - - g5 - a5 -",
        "c6 - - - - - b5 - g5 - - - e5 - g5 -",
        "f5 - - - e5 - - - d5 - - - c5 - - -",
        "b4 - - - d5 - - - e5 - - - g5 - - -" };
    static readonly string[] ponte = {
        "a4 . e5 . c5 . e5 . a4 . e5 . c5 . b4 .",
        "f4 . c5 . a4 . c5 . f4 . c5 . a4 . g4 .",
        "c5 . g5 . e5 . g5 . c5 . g5 . e5 . d5 .",
        "b4 . g5 . d5 . g5 . b4 - - - - - - -" };
    static readonly string[] solo = {
        "a4 c5 d5 e5 g5 e5 d5 c5 a4 c5 d5 e5 a5 - - -",
        "f5 e5 c5 a4 c5 e5 f5 a5 g5 f5 e5 c5 f5 - - -",
        "g5 e5 c5 g4 c5 e5 g5 c6 b5 g5 e5 g5 c6 - - -",
        "b5 . g5 . d5 . b4 . d5 e5 g5 a5 b5 - - -",
        "a5 g5 e5 d5 e5 d5 c5 a4 c5 d5 e5 g5 a5 - e5 -",
        "f5 . f5 e5 . c5 a4 . c5 . e5 f5 . a5 g5 -",
        "e5 g5 c6 g5 e5 g5 c6 g5 d5 g5 b5 g5 d5 g5 b5 g5",
        "a5 - g5 - e5 - d5 - e5 - - - - - - -" };
    static readonly int[] progA = { 45, 45, 41, 43 }, progR = { 45, 48, 41, 43, 45, 48, 41, 40 }, progP = { 45, 41, 48, 43 };

    static int Midi(string s) { int n = "c.d.ef.g.a.b".IndexOf(s[0]); return n + 12 * (s[s.Length - 1] - '0' + 1); }
    static double Hz(double m) { return 440 * Math.Pow(2, (m - 69) / 12); }
    static double Blep(double p, double d) { if (p < d) { p /= d; return p + p - p * p - 1; } if (p > 1 - d) { p = (p - 1) / d; return p * p + p + p + 1; } return 0; }

    static float[] bl, br, dl;    // mixagem esquerda/direita e envio de eco
    static void Tone(double t, double dur, double hz, double amp, double cut0, double cut1, double dec, double pan, double send, double det, double drive, double vib)
    {
        int a = (int)(t * R), n = (int)((dur + .06) * R); double p1 = .1, p2 = .37, p3 = .71, z1 = 0, z2 = 0; float gl = (float)(Math.Sqrt(.5 * (1 - pan))), gr = (float)(Math.Sqrt(.5 * (1 + pan)));
        for (int i = 0; i < n && a + i < bl.Length; i++)
        {
            double x = (double)i / R, vb = 1 + (x > .22 ? vib * Math.Sin(x * 34) * Math.Min(1, (x - .22) * 4) : 0), d = hz * vb / R, d2 = d * (1 + det), d3 = d * (1 - det);
            p1 += d; if (p1 >= 1) p1--; p2 += d2; if (p2 >= 1) p2--; p3 += d3; if (p3 >= 1) p3--;
            double s = (2 * p1 - 1 - Blep(p1, d)) + .8 * (2 * p2 - 1 - Blep(p2, d2)) + .8 * (2 * p3 - 1 - Blep(p3, d3));
            double e = Math.Min(1, x / .002) * (x < dur ? 1 : Math.Max(0, 1 - (x - dur) / .06)) * (.25 + .75 * Math.Exp(-x * dec));
            if (drive > 0) s = Math.Tanh(s * drive) * 1.1;
            double c = (cut1 + (cut0 - cut1) * Math.Exp(-x * 14)) * 2 * Math.PI / R; if (c > .9) c = .9;
            z1 += (s - z1) * c; z2 += (z1 - z2) * c; float o = (float)(z2 * e * amp);
            bl[a + i] += o * gl; br[a + i] += o * gr; dl[a + i] += (float)(o * send);
        }
    }
    static Random rn = new Random(42);
    static void Kick(double t, double g) { int a = (int)(t * R); double p = 0; for (int i = 0; i < R * .24 && a + i < bl.Length; i++) { double x = (double)i / R; p += (48 + 190 * Math.Exp(-x * 42)) / R; float o = (float)((Math.Tanh(Math.Sin(p * 6.28318) * 1.8) * Math.Exp(-x * 12) + (i < 90 ? (rn.NextDouble() - .5) * .8 : 0)) * g); bl[a + i] += o; br[a + i] += o; } }
    static void Snare(double t, double g) { int a = (int)(t * R); double h = 0, p = 0; for (int i = 0; i < R * .22 && a + i < bl.Length; i++) { double x = (double)i / R, w = rn.NextDouble() * 2 - 1; h += (w - h) * .25; p += (185 + 90 * Math.Exp(-x * 60)) / R; float o = (float)(((w - h * .6) * Math.Exp(-x * 19) * .75 + Math.Sin(p * 6.28318) * Math.Exp(-x * 26) * .8) * g); bl[a + i] += o; br[a + i] += o; dl[a + i] += o * .08f; } }
    static void Hat(double t, double g, double dec) { int a = (int)(t * R); double h = 0, h2 = 0; for (int i = 0; i < R * 3 / dec && a + i < bl.Length; i++) { double x = (double)i / R, w = rn.NextDouble() * 2 - 1; h += (w - h) * .72; double y = w - h; h2 += (y - h2) * .5; float o = (float)((y - h2 * .5) * Math.Exp(-x * dec) * g); bl[a + i] += o * .8f; br[a + i] += o * 1.1f; } }

    static void AddLead(string[] ph, int bar) { for (int b = 0; b < ph.Length; b++) { string[] tk = ph[b].Split(' '); if (tk.Length != 16) throw new Exception("compasso da demo com " + tk.Length + " tempos: " + ph[b]); for (int i = 0; i < 16; i++) { if (tk[i] == "." || tk[i] == "-") continue; int l = 1; while (i + l < 16 && tk[i + l] == "-") l++; lead.Add(new Ev { step = (bar + b) * 16 + i, len = l, midi = Midi(tk[i]) }); } } }

    public static short[] Render(out Chart[] charts)
    {
        lead = new List<Ev>(); hits = new List<double>();
        // forma: intro 4 | A 8 | refrão 8 | ponte 4 | solo 8 | refrão 8 | final 1
        string form = "iiiiAAAAAAAARRRRRRRRpppsSSSSSSSSRRRRRRRRF"; form = form.Replace('s', 'p'); bars = form.Length;
        AddLead(riffA, 4); AddLead(riffA, 8); AddLead(refrao, 12); AddLead(ponte, 20); AddLead(solo, 24); AddLead(refrao, 32); lead.Add(new Ev { step = 40 * 16, len = 14, midi = 81 });
        // na introdução o riff aparece uma oitava abaixo, só com as notas principais
        foreach (string s in new[] { "a4 - - - . . a4 - c5 - - - d5 - - -", "a4 - - - . . a4 - g4 - - - - - - -", "f4 - - - . . f4 - a4 - - - c5 - - -", "g4 - - - . . b4 - d5 - e5 - g5 - - -" }) { AddLead(new[] { s }, lead0++); }
        lead0 = 0; lead.Sort((a, b) => a.step.CompareTo(b.step));

        int total = (int)((T0 + bars * 16 * ST + 2.2) * R); bl = new float[total]; br = new float[total]; dl = new float[total];
        for (int b = 0; b < bars; b++)
        {
            char f = form[b]; double t = T0 + b * 16 * ST; int root = f == 'R' ? progR[(b - (b < 24 ? 12 : 32)) % 8] : f == 'p' || f == 'S' ? progP[b % 4] : f == 'F' ? 45 : progA[b % 4];
            if (f == 'F') { Kick(t, .85); Snare(t, .5); Hat(t, .55, 2.2); Tone(t, 1.7, Hz(root - 12), .30, 900, 300, 1, 0, 0, .002, 0, 0); foreach (int iv in new[] { 0, 7, 12 }) { Tone(t, 1.7, Hz(root + iv), .13, 5000, 1800, 1.2, -.6, .1, .004, 3, 0); Tone(t, 1.7, Hz(root + iv), .13, 5000, 1800, 1.2, .6, .1, .006, 3, 0); } hits.Add(t); break; }
            bool half = f == 'p', full = f == 'R', fill = (b % 4 == 3) && f != 'p';
            string kick = half ? "x.......x......." : full ? "x...x...x...x..." : "x.....x.x..x....", snare = half ? "........x......." : fill ? "....x.....x.xxxx" : "....x.......x...";
            if (b == 0) { kick = "x..............."; snare = "................"; }
            if (b == 12 || b == 24 || b == 32 || b == 4) Hat(t, .5, 2.6);
            for (int s = 0; s < 16; s++)
            {
                double ts = t + s * ST; bool h = false;
                if (kick[s] == 'x') { Kick(ts, .85); h = true; }
                if (snare[s] == 'x') { Snare(ts, s > 12 ? .5 : .66); h = true; }
                if (s % (full ? 4 : 2) == (full ? 2 : 0) && b > 0) { Hat(ts, full ? .30 : .20, full ? 16 : 45); h = true; }
                if (h) hits.Add(ts);
                // baixo e guitarra base
                if (s % 2 == 0) { int bn = root - 12 + (s == 14 && !half ? 7 : 0); Tone(ts, ST * 1.7, Hz(bn), .30, 1400, 320, 5, 0, 0, .003, 1.2, 0); hits.Add(ts); }
                string gt = half ? "................" : full ? "X-----X-X-----X-" : "X.xxX.xxX.xx.xX.";
                if (gt[s] == 'X' || gt[s] == 'x')
                {
                    int l = 1; while (s + l < 16 && gt[s + l] == '-') l++; bool pm = gt[s] == 'x'; double du = pm ? ST * .55 : l > 1 ? l * ST * .95 : ST * 1.3;
                    for (int side = -1; side <= 1; side += 2) foreach (int iv in new[] { 0, 7 }) Tone(ts, du, Hz(root + iv), pm ? .075 : .10, pm ? 1700 : 4200, pm ? 500 : 2000, pm ? 14 : 2, side * .75, .02, side > 0 ? .005 : .0035, 3.2, 0); hits.Add(ts);
                }
            }
            if (half || full) foreach (int iv in new[] { 12, 15 + (root == 45 || root == 40 ? 0 : 1), 19, 24 }) { Tone(t, 16 * ST * .97, Hz(root + iv), .035, 1500, 900, .15, -.5, .25, .008, 0, 0); Tone(t, 16 * ST * .97, Hz(root + iv), .035, 1500, 900, .15, .5, .25, .011, 0, 0); }
        }
        foreach (Ev e in lead)
        {
            double t = T0 + e.step * ST; hits.Add(t); double du = e.len * ST * (e.len > 1 ? .92 : .85); int bar = e.step / 16; bool soft = bar >= 20 && bar < 24;
            Tone(t, du, Hz(e.midi), soft ? .20 : .235, soft ? 3800 : 7500, soft ? 1300 : 3000, soft ? 5 : 1.4, .08, .34, .0035, soft ? 0 : 1.6, .006);
        }
        // eco em colcheia pontuada, cruzado
        int d1 = (int)(3 * ST * R), d2 = (int)(6 * ST * R); for (int i = d1; i < total; i++) dl[i] += dl[i - d1] * .32f;
        for (int i = 0; i < total; i++) { if (i >= d1) bl[i] += dl[i - d1] * .38f; if (i >= d2) br[i] += dl[i - d2] * .45f; }
        short[] pcm = new short[total * 2]; int fo = (int)(1.2 * R);
        for (int i = 0; i < total; i++) { double g = Math.Min(1, (double)(total - i) / fo) * 31000; pcm[i * 2] = (short)(Math.Tanh(bl[i] * 1.15) * g); pcm[i * 2 + 1] = (short)(Math.Tanh(br[i] * 1.15) * g); }
        bl = br = dl = null; hits.Sort();
        charts = new Chart[4]; for (int d = 0; d < 4; d++) charts[d] = Map(d);
        return pcm;
    }
    static int lead0 = 0;

    static Chart Map(int d)
    {
        int nl = d == 0 ? 3 : d == 1 ? 4 : 5; int[] gap = { 6, 4, 2, 1 }; List<Ev> s = new List<Ev>(); int last = -99;
        foreach (Ev e in lead)
        {
            bool keep = d == 0 ? e.step % 4 == 0 : d == 1 ? e.step % 2 == 0 : d == 2 ? e.step % 2 == 0 || e.len > 1 : true;
            // no difícil, as corridas de semicolcheias perdem uma nota sim, outra não
            if (keep && e.step - last < gap[d]) keep = false;
            if (keep) { s.Add(e); last = e.step; }
        }
        List<Note> o = new List<Note>(); int prev = -1, pm = 0, rep = 0;
        for (int i = 0; i < s.Count; i++)
        {
            Ev e = s[i]; int blk = e.step / 32; int lo = 999, hi = 0; foreach (Ev q in s) if (q.step / 32 == blk) { lo = Math.Min(lo, q.midi); hi = Math.Max(hi, q.midi); }
            int ln = hi == lo ? nl / 2 : (int)Math.Round((double)(e.midi - lo) / (hi - lo) * (nl - 1));
            if (prev >= 0 && e.midi != pm && ln == prev) ln += e.midi > pm ? 1 : -1; if (ln < 0) ln = 1; if (ln >= nl) ln = nl - 2;
            rep = ln == prev ? rep + 1 : 0; if (rep > 2) { ln = ln > 0 ? ln - 1 : 1; rep = 0; }
            Note n; n.t = T0 + e.step * ST; n.lane = ln; n.phrase = -1; int len = e.len; if (i + 1 < s.Count) len = Math.Min(len, s[i + 1].step - e.step); n.dur = len >= 4 ? (float)(len * ST * .85) : 0; o.Add(n);
            bool strong = e.step % 16 == 0 && d >= 1 || e.step % 8 == 0 && d == 3 && e.len > 1 || e.step == 640;
            if (strong && e.len > 1) { Note m = n; m.lane = ln >= 2 ? ln - 2 : ln + 2; if (m.lane >= nl) m.lane = nl - 1; if (m.lane != ln) o.Add(m); }
            prev = ln; pm = e.midi;
        }
        List<double> bt = new List<double>(); for (int i = 0; i <= bars * 4; i++) bt.Add(T0 + i * 4 * ST);
        Chart c = new Chart(); c.notes = o.ToArray(); c.beats = bt.ToArray(); c.bpm = BPM; c.Finish(); return c;
    }
}
