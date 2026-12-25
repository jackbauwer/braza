// Mapa de notas: estruturas e gerador automático a partir do áudio.
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

struct Note { public double t; public float dur; public int lane; public int phrase; }
class Chart
{
    public Note[] notes; public int phrases; public double[] beats; public double bpm;
    public int[] phraseCount;
    public void Finish()
    {
        Array.Sort(notes, (a, b) => a.t != b.t ? a.t.CompareTo(b.t) : a.lane.CompareTo(b.lane));
        // uma nota longa nunca invade a próxima nota da mesma trilha
        for (int i = 0; i < notes.Length; i++) for (int j = i + 1; j < notes.Length; j++)
                if (notes[j].lane == notes[i].lane) { float g = (float)(notes[j].t - notes[i].t) - .09f; if (notes[i].dur > g) notes[i].dur = g < .2f ? 0 : g; break; }
        // trechos especiais: grupos de notas a cada ~16 s
        phrases = 0; double next = notes.Length > 0 ? notes[0].t + 5 : 0; List<int> cnt = new List<int>();
        for (int i = 0; i < notes.Length; i++) notes[i].phrase = -1;
        for (int i = 0; i < notes.Length;)
        {
            if (notes[i].t < next || (i > 0 && notes[i].t - notes[i - 1].t < .01)) { i++; continue; }
            int j = i; double t0 = notes[i].t;
            while (j < notes.Length && (j - i < 5 || notes[j].t - t0 < 3.6 || notes[j].t - notes[j - 1].t < .01) && j - i < 26 && notes[j].t - t0 < 7) j++;
            if (j - i >= 4) { for (int k = i; k < j; k++) notes[k].phrase = phrases; phrases++; cnt.Add(j - i); }
            next = t0 + 16; i = j;
        }
        phraseCount = cnt.ToArray();
    }
}

static class Gen
{
    const int N = 2048, HOP = 441, NB = 40;
    public static readonly double[] density = { 1.3, 2.3, 3.7, 5.6 };
    static readonly double[] minGap = { .42, .26, .16, .095 };
    static readonly int[] lanes = { 3, 4, 5, 5 };
    static readonly double[] chordPct = { 0, .07, .13, .18 };
    /// Centro do ataque em relação ao início da janela. Ajustado medindo contra a música de demonstração (ver testes).
    public static double OnsetShift = 1024 - 115;

    public class Onset { public double t; public float s, pitch; public int f; public bool beat; public int midi = -1, midi2 = -1; public float conf, att, poly, sus; public double[] sal; public float[] pre; public double tot; }
    public static bool melody = true;
    public static List<Onset> lastOnsets;

    public static void FFT(float[] re, float[] im, float[] cs, float[] sn)
    {
        int n = re.Length;
        for (int i = 1, j = 0; i < n; i++) { int b = n >> 1; for (; (j & b) != 0; b >>= 1) j ^= b; j ^= b; if (i < j) { float t = re[i]; re[i] = re[j]; re[j] = t; t = im[i]; im[i] = im[j]; im[j] = t; } }
        for (int len = 2; len <= n; len <<= 1)
        {
            int h = len / 2, st = n / len;
            for (int i = 0; i < n; i += len) for (int k = 0; k < h; k++)
                {
                    float c = cs[k * st], s = sn[k * st]; int a = i + k, b = a + h;
                    float xr = re[b] * c - im[b] * s, xi = re[b] * s + im[b] * c; re[b] = re[a] - xr; im[b] = im[a] - xi; re[a] += xr; im[a] += xi;
                }
        }
    }

    public static Chart[] Make(short[] pcm, Action<float> prog)
    {
        int len = pcm.Length / 2, F = Math.Max(1, (len - N) / HOP + 1); float[] L = new float[F * NB];
        float[] win = new float[N], cs = new float[N / 2], sn = new float[N / 2];
        for (int i = 0; i < N; i++) win[i] = (float)(.5 - .5 * Math.Cos(2 * Math.PI * i / N));
        for (int i = 0; i < N / 2; i++) { cs[i] = (float)Math.Cos(2 * Math.PI * i / N); sn[i] = (float)-Math.Sin(2 * Math.PI * i / N); }
        double[] edge = new double[NB + 1]; for (int b = 0; b <= NB; b++) edge[b] = 60 * Math.Pow(200, (double)b / NB) * N / Audio.RATE;
        int done = 0;
        Parallel.For(0, (F + 255) / 256, blk =>
        {
            float[] re = new float[N], im = new float[N], mg = new float[N / 2 + 1];
            for (int f = blk * 256; f < Math.Min(F, blk * 256 + 256); f++)
            {
                int o = f * HOP; for (int i = 0; i < N; i++) { int q = (o + i) * 2; re[i] = q + 1 < pcm.Length ? (pcm[q] + pcm[q + 1]) * win[i] / 65536f : 0; im[i] = 0; }
                FFT(re, im, cs, sn);
                for (int i = 0; i <= N / 2; i++) mg[i] = (float)Math.Sqrt(re[i % N] * re[i % N] + im[i % N] * im[i % N]);
                for (int b = 0; b < NB; b++)
                {
                    double e0 = edge[b], e1 = edge[b + 1], s = 0; int i0 = (int)e0, i1 = (int)e1;
                    for (int i = i0; i <= i1; i++) { double w = Math.Min(e1, i + 1) - Math.Max(e0, i); if (w > 0) s += mg[i] * w; }
                    L[f * NB + b] = (float)Math.Log(1 + 12 * s / (e1 - e0));
                }
            }
            int d = System.Threading.Interlocked.Increment(ref done); if (prog != null) prog(Math.Min(1f, d * 256f / F) * .9f);
        });

        // novidade espectral
        float[] fx = new float[F], pit = new float[F];
        for (int f = 2; f < F; f++)
        {
            double s = 0, sp = 0, sw = 0;
            for (int b = 0; b < NB; b++) { float d = L[f * NB + b] - L[(f - 2) * NB + b]; if (d > 0) { s += d; double w = d * d; if (b >= 6) { sp += w * b; sw += w; } } }
            fx[f] = (float)s; pit[f] = sw > 0 ? (float)(sp / sw) : 15;
        }
        double[] pre = new double[F + 1]; for (int f = 0; f < F; f++) pre[f + 1] = pre[f] + fx[f];
        double gm = pre[F] / F; float[] nv = new float[F];
        for (int f = 0; f < F; f++) { int a = Math.Max(0, f - 200), b = Math.Min(F, f + 200); nv[f] = (float)(fx[f] / ((pre[b] - pre[a]) / (b - a) + gm * .25 + 1e-4)); }

        double bpm; double[] beats = Beats(nv, out bpm);
        List<Onset> on = new List<Onset>(); int bi = 0;
        for (int f = 3; f < F - 3; f++)
        {
            float v = nv[f]; if (v < 1.5f) continue; bool pk = true;
            for (int k = 1; k <= 3 && pk; k++) if (nv[f - k] > v || nv[f + k] >= v) pk = false;
            if (!pk) continue;
            double den = nv[f - 1] - 2 * v + nv[f + 1], sub = Math.Abs(den) < 1e-6 ? 0 : .5 * (nv[f - 1] - nv[f + 1]) / den;
            Onset o = new Onset(); o.f = f; o.t = ((f + sub) * HOP + OnsetShift) / Audio.RATE; o.pitch = (pit[f] * 2 + pit[f + 1] + pit[f - 1]) / 4;
            while (bi + 1 < beats.Length && beats[bi + 1] <= o.t) bi++;
            double w = 1;
            if (beats.Length > 2 && bi + 1 < beats.Length)
            {
                double p = (o.t - beats[bi]) / (beats[bi + 1] - beats[bi]);
                if (p < .10 || p > .90) { w = 1.6; o.beat = true; } else if (Math.Abs(p - .5) < .09) w = 1.25; else if (Math.Abs(p - .25) < .06 || Math.Abs(p - .75) < .06) w = 1.05; else w = .8;
            }
            o.s = (float)(v * w); on.Add(o);
        }
        if (melody) { Mel.Analyze(pcm, on); foreach (Onset o in on) if (o.midi >= 0) o.s *= .55f + 1.1f * o.att; }   // prefere os ataques da melodia aos da bateria
        lastOnsets = on;
        Chart[] c = new Chart[4]; for (int d = 0; d < 4; d++) c[d] = Pick(on, d, L, F, beats, bpm, (double)len / Audio.RATE);
        if (prog != null) prog(1);
        return c;
    }

    static double[] Beats(float[] nv, out double bpm)
    {
        int F = nv.Length; bpm = 0; if (F < 800) return new double[0];
        double mean = 0; foreach (float x in nv) mean += x; mean /= F; double sd = 0; foreach (float x in nv) sd += (x - mean) * (x - mean); sd = Math.Sqrt(sd / F) + 1e-6;
        float[] o = new float[F]; for (int i = 0; i < F; i++) o[i] = (float)((nv[i] - mean) / sd);
        int lo = 28, hi = 110; double[] ac = new double[2 * hi + 3];
        for (int g = lo; g < ac.Length; g++) { double s = 0; for (int i = g; i < F; i++) s += o[i] * o[i - g]; ac[g] = s / (F - g); }
        double best = -1e9, P = 50;
        for (int g = lo; g <= hi; g++) { double pr = Math.Log(6000.0 / g / 125, 2); double s = (ac[g] + .5 * Math.Max(ac[2 * g], Math.Max(ac[2 * g - 1], ac[2 * g + 1]))) * Math.Exp(-.5 * pr * pr / .81); if (s > best) { best = s; P = g; } }
        int pi = (int)P; if (pi > lo && pi < hi) { double a = ac[pi - 1], b = ac[pi], c = ac[pi + 1], den = a - 2 * b + c; if (Math.Abs(den) > 1e-9) P += Math.Max(-.5, Math.Min(.5, .5 * (a - c) / den)); }
        bpm = 6000 / P;
        double[] C = new double[F]; int[] bk = new int[F]; int p0 = (int)(P / 2), p1 = (int)(P * 2); double[] pen = new double[p1 + 1];
        for (int g = p0; g <= p1; g++) { double q = Math.Log(g / P); pen[g] = 100 * q * q; }
        for (int i = 0; i < F; i++)
        {
            double m = 0; int mb = -1; for (int g = p0; g <= p1 && i - g >= 0; g++) { double v = C[i - g] - pen[g]; if (v > m) { m = v; mb = i - g; } }
            C[i] = o[i] + m; bk[i] = mb;
        }
        int e = F - 1; for (int i = Math.Max(0, F - p1); i < F; i++) if (C[i] > C[e]) e = i;
        List<double> r = new List<double>(); for (int i = e; i >= 0; i = bk[i]) r.Add((i * HOP + OnsetShift) / Audio.RATE);
        r.Reverse(); return r.ToArray();
    }

    static Chart Pick(List<Onset> on, int d, float[] L, int F, double[] beats, double bpm, double secs)
    {
        List<Onset> so = new List<Onset>(on); so.Sort((a, b) => b.s != a.s ? b.s.CompareTo(a.s) : a.f.CompareTo(b.f));
        bool[] at = new bool[F]; int want = (int)(density[d] * secs), got = 0; int gap = (int)(minGap[d] * 100 + .5); int cap = (int)Math.Ceiling(density[d] * 4 * 1.45);
        List<Onset> sel = new List<Onset>();
        foreach (Onset o in so)
        {
            if (got >= want) break; if (o.t < .5 || o.t > secs - .3) continue;
            bool ok = true; for (int k = Math.Max(0, o.f - gap + 1); k < Math.Min(F, o.f + gap) && ok; k++) if (at[k]) ok = false;
            if (!ok) continue; int c = 0; for (int k = Math.Max(0, o.f - 200); k < Math.Min(F, o.f + 200); k++) if (at[k]) c++;
            if (c >= cap) continue; at[o.f] = true; sel.Add(o); got++;
        }
        int nChord = (int)(sel.Count * chordPct[d]); HashSet<Onset> ch = new HashSet<Onset>();
        // acordes: várias alturas fortes juntas, com ataque forte
        List<Onset> co = new List<Onset>(sel); co.Sort((a, b) => { float x = a.s * (.2f + a.poly), y = b.s * (.2f + b.poly); return x != y ? y.CompareTo(x) : a.f.CompareTo(b.f); });
        foreach (Onset o in co) { if (ch.Count >= nChord) break; if (o.beat || o.poly > .8f) ch.Add(o); }
        sel.Sort((a, b) => a.f.CompareTo(b.f));
        List<Note> outp = new List<Note>(); int nl = lanes[d]; int[] ln = melody ? Mel.Lanes(sel, nl) : OldLanes(sel, nl, d);
        for (int i = 0; i < sel.Count; i++)
        {
            Onset o = sel[i]; int lane = ln[i];
            // nota longa: a altura continua soando até perto da próxima nota
            double nx = i + 1 < sel.Count ? sel[i + 1].t : Math.Min(secs, o.t + 2.5), g = nx - o.t; float dur = 0;
            if (g > .40 && o.midi >= 0) { double du = Math.Min(Math.Min(o.sus, g - .16), 3.5); if (du >= .28) dur = (float)du; }
            else if (g > .40)
            {
                int cb = Math.Max(2, Math.Min(NB - 4, (int)o.pitch)), f0 = Math.Min(F - 1, o.f + 6); double pk = Band(L, f0, cb), lim = pk * .62; int f = f0, end = Math.Min(F - 1, o.f + (int)((g - .16) * 100)); end = Math.Min(end, o.f + 350);
                while (f < end && Band(L, f, cb) > lim) f++;
                double du = (f - o.f) / 100.0; if (du >= .28 && pk > .25) dur = (float)du;
            }
            Note n; n.t = o.t; n.dur = dur; n.lane = lane; n.phrase = -1; outp.Add(n);
            if (ch.Contains(o)) { int w = o.midi >= 0 && o.midi2 >= 0 && Math.Abs(o.midi2 - o.midi) > 6 ? 2 : 1; bool up = o.midi2 < 0 || o.midi2 > o.midi; int l2 = lane + (up ? w : -w); if (l2 < 0 || l2 >= nl) l2 = lane - (up ? w : -w); n.lane = Math.Max(0, Math.Min(nl - 1, l2)); if (n.lane != lane) outp.Add(n); }
        }
        // no máximo 30% de notas longas: ficam as que mais duram
        List<float> du2 = new List<float>(); foreach (Note n in outp) if (n.dur > 0) du2.Add(n.dur); int room = (int)(outp.Count * .30);
        if (du2.Count > room)
        {
            du2.Sort((x, y) => y.CompareTo(x)); float cut = du2[room]; int above = 0, ties = 0, k = 0;
            foreach (float x in du2) if (x > cut + .025f) above++; else if (x >= cut - .025f) ties++;
            for (int i = 0; i < outp.Count; i++)
            {
                Note n = outp[i]; if (n.dur <= 0 || n.dur > cut + .025f) continue;
                bool keep = false; if (n.dur >= cut - .025f) { keep = (k + 1) * (room - above) / ties > k * (room - above) / ties; k++; }   // empates: espalha por toda a música
                if (!keep) { n.dur = 0; outp[i] = n; }
            }
        }
        Chart c2 = new Chart(); c2.notes = outp.ToArray(); c2.beats = beats; c2.bpm = bpm; c2.Finish(); return c2;
    }
    /// método antigo, só pela região do espectro (fica para comparação nos testes)
    static int[] OldLanes(List<Onset> sel, int nl, int d)
    {
        int[] r = new int[sel.Count]; int prev = -1, rep = 0; Random rnd = new Random(1000 + d);
        for (int i = 0; i < sel.Count; i++)
        {
            Onset o = sel[i]; int lt = 0, eq = 0, tot = 0;
            for (int j = i; j >= 0 && o.t - sel[j].t < 3; j--) { tot++; if (sel[j].pitch < o.pitch) lt++; else if (sel[j].pitch == o.pitch) eq++; }
            for (int j = i + 1; j < sel.Count && sel[j].t - o.t < 3; j++) { tot++; if (sel[j].pitch < o.pitch) lt++; else if (sel[j].pitch == o.pitch) eq++; }
            int lane = tot < 3 ? (int)(rnd.NextDouble() * nl) : (int)((lt + eq * .5) / tot * nl); lane = Math.Max(0, Math.Min(nl - 1, lane)); double before = i > 0 ? o.t - sel[i - 1].t : 9;
            if (lane == prev) { rep++; int lim = before < .14 ? 1 : before < .3 ? 2 : 3; if (rep >= lim) { bool upw = i > 0 && o.pitch > sel[i - 1].pitch; if (lane == 0) upw = true; if (lane == nl - 1) upw = false; lane += upw ? 1 : -1; rep = 0; } } else rep = 0;
            r[i] = prev = lane;
        }
        return r;
    }
    static double Band(float[] L, int f, int b) { double s = 0; for (int k = b - 2; k <= b + 3; k++) s += L[f * NB + k]; return s / 6; }
}
