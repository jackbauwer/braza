// Altura da nota principal em cada ataque: soma de harmônicos sobre um espectro com a bateria atenuada,
// com continuidade entre ataques vizinhos. Daí saem as cores, as notas longas e os acordes.
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

static class Mel
{
    const int N = 4096, HOP = 882, NB = 560, P0 = 40, NP = 49, SUB = 3, NH = 8;   // mi 2 (82 Hz) a mi 6 (1319 Hz)
    public static double prior = 16, jump = .035, preCut = .25, confMin = .20, centro = 0, usado, nota;
    static float[] W; static int F; static readonly float[] hx = new float[NP * SUB * NH];

    static void Build(short[] pcm)
    {
        int len = pcm.Length / 2; F = Math.Max(1, len / HOP + 1); W = new float[F * NB]; float[] win = new float[N], cs = new float[N / 2], sn = new float[N / 2];
        for (int i = 0; i < N; i++) win[i] = (float)(.5 - .5 * Math.Cos(2 * Math.PI * i / N)); for (int i = 0; i < N / 2; i++) { cs[i] = (float)Math.Cos(2 * Math.PI * i / N); sn[i] = (float)-Math.Sin(2 * Math.PI * i / N); }
        for (int p = 0; p < NP * SUB; p++) for (int h = 0; h < NH; h++) hx[p * NH + h] = (float)(440 * Math.Pow(2, (P0 + (p - 1) / (double)SUB - 69) / 12) * (h + 1) * N / Audio.RATE);
        float[] w = W; int fr = F;
        Parallel.For(0, (fr + 63) / 64, blk =>
        {
            float[] re = new float[N], im = new float[N]; double[] cum = new double[NB + 40];
            for (int f = blk * 64; f < Math.Min(fr, blk * 64 + 64); f++)
            {
                int o = f * HOP - N / 2; for (int i = 0; i < N; i++) { int q = (o + i) * 2; re[i] = q >= 0 && q + 1 < pcm.Length ? (pcm[q] + pcm[q + 1]) * win[i] / 65536f : 0; im[i] = 0; }
                Gen.FFT(re, im, cs, sn);
                for (int i = 0; i < NB + 39; i++) { float m = (float)Math.Sqrt(re[i] * re[i] + im[i] * im[i]); re[i] = m; cum[i + 1] = cum[i] + m; }
                // ruído de bateria é largo e liso: sai com a média da vizinhança; harmônicos são picos e ficam
                for (int i = 3; i < NB; i++) { int a = Math.Max(1, i - 14), b = Math.Min(NB + 38, i + 15); double av = (cum[b] - cum[a]) / (b - a); double v = re[i] - av; w[f * NB + i] = v > 0 ? (float)Math.Sqrt(v) : 0; }
            }
        });
    }
    static double Sal(int f, int ps)
    {
        if (f < 0 || f >= F) return 0; double s = 0, g = 1; int o = f * NB, k = ps * NH; for (int h = 0; h < NH; h++, g *= .8) { float x = hx[k + h]; int i = (int)x; if (i + 1 >= NB) break; float q = x - i; s += g * (W[o + i] * (1 - q) + W[o + i + 1] * q); }
        return s;
    }
    static double SalP(int f, int p) { double m = 0; for (int j = 0; j < SUB; j++) m = Math.Max(m, Sal(f, p * SUB + j)); return m; }

    public static void Analyze(short[] pcm, List<Gen.Onset> on)
    {
        int n = on.Count; if (n == 0) return; Build(pcm); double[][] S = new double[n][];
        Parallel.For(0, n, i =>
        {
            Gen.Onset o = on[i]; double nx = i + 1 < n ? on[i + 1].t - o.t : 1, hi = Math.Max(.05, Math.Min(.095, nx - .02)); double c = Audio.RATE / (double)HOP;
            int f0 = (int)Math.Ceiling((o.t + .032) * c), f1 = Math.Max(f0, (int)Math.Floor((o.t + hi) * c)), fp = (int)Math.Round((o.t - .05) * c); double[] s = new double[NP], raw = new double[NP]; o.pre = new float[NP];
            for (int p = 0; p < NP; p++) { double v = 0; for (int f = f0; f <= f1; f++) v += SalP(f, p); v /= f1 - f0 + 1; double q = SalP(fp, p); raw[p] = v; o.pre[p] = (float)q; s[p] = Math.Max(0, v - preCut * q); }
            double tot = 1e-9; for (int k = 8; k < NB; k++) { double v = 0; for (int f = f0; f <= f1; f++) v += f < F ? W[f * NB + k] : 0; tot += v / (f1 - f0 + 1); }
            o.sal = raw; o.tot = tot; S[i] = s;
        });
        // registro da guitarra: tenta grave, médio e agudo e fica com o que explica melhor os ataques (erro de oitava para cima quase não muda a nota)
        int[][] B = null; int e = 0; nota = -1; usado = 0;
        foreach (double ce in centro > 0 ? new[] { centro } : new[] { 48.0, 58, 69 }) { int e1; int[][] b1; double q = Path(on, S, ce, out e1, out b1); Placar += ce + ":" + q.ToString("F4") + " "; if (B == null || q > nota * 1.018) {   // empate técnico fica com o registro mais grave
 nota = q; usado = ce; e = e1; B = b1; } }
        for (int i = n - 1; i >= 0; i--)
        {
            Gen.Onset o = on[i]; int p = e; e = B[i][p]; double v = o.sal[p]; o.conf = (float)(v / o.tot * 10); o.midi = o.conf >= confMin ? P0 + p : -1; o.att = v > 0 ? (float)Math.Max(0, Math.Min(1, (v - o.pre[p]) / v)) : 0;
            // segunda voz: outra altura forte, que não seja harmônico nem oitava da principal
            double v2 = 0; o.midi2 = -1; for (int q = 1; q + 1 < NP; q++) { int d = Math.Abs(q - p); if (d < 3 || d == 12 || d == 19 || d == 24 || d == 28 || d == 31 || d == 36) continue; if (o.sal[q] >= o.sal[q - 1] && o.sal[q] >= o.sal[q + 1] && o.sal[q] > v2) { v2 = o.sal[q]; o.midi2 = P0 + q; } } o.poly = v > 0 ? (float)Math.Min(1.2, v2 / v) : 0;
            // quanto tempo a altura continua soando
            double c = Audio.RATE / (double)HOP, lim = v * .5; int f = (int)((o.t + .07) * c), last = f, end = Math.Min(F - 1, (int)((o.t + 3.7) * c)); for (; f < end; f++) if (SalP(f, p) > lim) last = f; else if (f - last > 3) break; o.sus = (float)(last / c - o.t);
            o.sal = null; o.pre = null;
        }
        W = null;
    }

    public static string Placar = "";
    // caminho mais provável: nota forte em cada ataque, sem saltos gratuitos; devolve quanto do som o caminho explica
    static double Path(List<Gen.Onset> on, double[][] R, double ce, out int e, out int[][] B)
    {
        int n = on.Count; double[] C = new double[NP], D = new double[NP], S = new double[NP], w = new double[NP]; B = new int[n][]; for (int p = 0; p < NP; p++) { double d = (P0 + p - ce) / prior; w[p] = Math.Exp(-.5 * d * d); }
        for (int i = 0; i < n; i++)
        {
            double mx = 1e-12; for (int p = 0; p < NP; p++) { S[p] = R[i][p] * w[p]; if (S[p] > mx) mx = S[p]; }
            B[i] = new int[NP]; double gap = i > 0 ? on[i].t - on[i - 1].t : 9, k = jump * (gap > 1 ? .4 : 1);
            for (int p = 0; p < NP; p++) { double b = -1e9; int bi = p; if (i == 0) b = 0; else for (int q = 0; q < NP; q++) { double v = C[q] - k * Math.Min(12, Math.Abs(p - q)); if (v > b) { b = v; bi = q; } } D[p] = b + S[p] / mx; B[i][p] = bi; }
            double[] t = C; C = D; D = t;
        }
        e = 0; for (int p = 1; p < NP; p++) if (C[p] > C[e]) e = p; double s = 0, m = 0; int x = e; for (int i = n - 1; i >= 0; i--) { s += R[i][x]; double a = 0; for (int p = 0; p < NP; p++) a = Math.Max(a, R[i][p]); m += a; x = B[i][x]; } return s / Math.Max(1e-9, m);
    }

    /// Cores: subiu vai para a direita, desceu para a esquerda, mesma altura mesma cor. Riff repetido recebe as mesmas cores.
    public static int[] Lanes(List<Gen.Onset> s, int nl)
    {
        int n = s.Count; int[] lane = new int[n]; if (n == 0) return lane; double[,] C = new double[n, nl]; int[,] B = new int[n, nl];
        for (int i = 0; i < n; i++)
        {
            // posição da altura dentro da frase
            double lo = 1e9, hi = -1e9, x; int lt = 0, tot = 0; for (int j = i; j >= 0 && s[i].t - s[j].t < 4; j--) Range(s[i], s[j], ref lo, ref hi, ref lt, ref tot); for (int j = i + 1; j < n && s[j].t - s[i].t < 4; j++) Range(s[i], s[j], ref lo, ref hi, ref lt, ref tot);
            if (s[i].midi >= 0) x = hi - lo < 1 ? .5 : (s[i].midi - lo) / (hi - lo); else x = tot > 0 ? (double)lt / tot : .5; x *= nl - 1;
            for (int l = 0; l < nl; l++)
            {
                double own = .12 * (l - x) * (l - x), b = 1e9; int bi = 0; if (i == 0) { C[i, l] = own; continue; }
                for (int q = 0; q < nl; q++)
                {
                    double c = C[i - 1, q]; int dl = l - q; if (s[i].midi >= 0 && s[i - 1].midi >= 0)
                    {
                        int dp = s[i].midi - s[i - 1].midi, ad = Math.Abs(dp); double w = s[i].t - s[i - 1].t > 1.2 ? .4 : 1;
                        if (dp == 0) c += dl == 0 ? 0 : 3 * w; else if (dl == 0) c += 1.3 * w; else if (dl > 0 != dp > 0) c += 2.2 * w; else c += .18 * Math.Abs(Math.Abs(dl) - (ad <= 2 ? 1 : ad <= 5 ? 1.5 : ad <= 9 ? 2 : 3));
                    }
                    else if (dl == 0) c += .25;
                    if (c < b) { b = c; bi = q; }
                }
                C[i, l] = b + own; B[i, l] = bi;
            }
        }
        int e = 0; for (int l = 1; l < nl; l++) if (C[n - 1, l] < C[n - 1, e]) e = l; for (int i = n - 1; i >= 0; i--) { lane[i] = e; e = B[i, e]; }
        // riff já visto: copia as cores da primeira vez
        Dictionary<long, List<int>> seen = new Dictionary<long, List<int>>(); const int K = 5; int at = 0;
        for (int i = 0; i + K <= n; i++)
        {
            long h = Key(s, i, K); List<int> l; if (h != 0 && !seen.TryGetValue(h, out l)) seen[h] = l = new List<int>(); else l = h != 0 ? seen[h] : null; if (l == null) continue;
            if (i >= at) { int bj = -1, bl = 0; foreach (int j in l) { int m = 0; while (i + m < n && j + m < i && s[i + m].midi == s[j + m].midi && s[i + m].midi >= 0 && (m == 0 || Math.Abs(s[i + m].t - s[i + m - 1].t - s[j + m].t + s[j + m - 1].t) < .035)) m++; if (m > bl) { bl = m; bj = j; } } if (bl >= K) { for (int m = 0; m < bl; m++) lane[i + m] = lane[bj + m]; at = i + bl; } }
            if (l.Count < 24) l.Add(i);
        }
        return lane;
    }
    static void Range(Gen.Onset a, Gen.Onset b, ref double lo, ref double hi, ref int lt, ref int tot) { if (b.midi >= 0) { lo = Math.Min(lo, b.midi); hi = Math.Max(hi, b.midi); } tot++; if (b.pitch < a.pitch) lt++; }
    static long Key(List<Gen.Onset> s, int i, int k) { long h = 1; for (int j = 0; j < k; j++) { if (s[i + j].midi < 0) return 0; h = h * 131 + s[i + j].midi; } return h; }
}
