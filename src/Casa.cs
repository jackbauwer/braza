// Casa os toques feitos de ouvido com o mapa: acha o lugar da música no vídeo e a curva de tempo dela inteira.
// Só matemática: não sabe nada de tela, vídeo ou arquivo.
using System;
using System.Collections.Generic;

struct Toque { public double t; public bool beat; public int pass; }      // instante no vídeo, já sem o atraso do fone
class Lugar { public double d, score, d2, score2, d3, score3; public bool Certo { get { return score >= .55 && score2 < score * .82; } } public bool Duvida { get { return score >= .5 && !Certo; } } }
class Trecho { public double a, b, err, dif = double.NaN; public int n; public int cor; }     // cor: 0 vermelho, 1 amarelo, 2 verde; dif = diferença entre as duas passadas

static class Casa
{
    /// distância com sinal até o alvo mais próximo (alvo - x)
    public static double Near(double[] q, double x) { int lo = 0, hi = q.Length; while (lo < hi) { int m = (lo + hi) / 2; if (q[m] < x) lo = m + 1; else hi = m; } double a = lo < q.Length ? q[lo] - x : 99, b = lo > 0 ? q[lo - 1] - x : -99; return Math.Abs(a) < Math.Abs(b) ? a : b; }
    /// quanto um toque informa: numa corrida de notas, qualquer instante fica perto de alguma e não prova nada
    static double Peso(double[] q, double x) { int lo = 0, hi = q.Length; while (lo < hi) { int m = (lo + hi) / 2; if (q[m] < x) lo = m + 1; else hi = m; } int i = lo; if (lo > 0 && (lo == q.Length || x - q[lo - 1] < q[lo] - x)) i = lo - 1; double g = 9; if (i > 0) g = q[i] - q[i - 1]; if (i + 1 < q.Length) g = Math.Min(g, q[i + 1] - q[i]); g = Math.Min(1, g / PG); return g * g; }
    public static double PG = .25, STR = 2.5, LIS = 2;
    static double K(double e, double s) { e /= s; return Math.Exp(-.5 * e * e); }

    // ---------- achar o lugar ----------
    /// alvos: instantes das notas em cada dificuldade; a pessoa pode ter tocado todas ou só as principais
    public static Lugar Achar(List<double> tp, double[][] alvos, double centro, double faixa)
    {
        int n = (int)(2 * faixa / .01) + 1; double[] sc = new double[n];
        for (int i = 0; i < n; i++)
        {
            double d = centro - faixa + i * .01, best = 0;
            foreach (double[] q in alvos)
            {
                double a = 0; foreach (double t in tp) a += K(Near(q, t - d), .05); a /= tp.Count; if (a * a < best) continue;
                double b = 0; int c = 0, lo = Array.BinarySearch(q, tp[0] - d - .1); if (lo < 0) lo = ~lo; double[] u = null; for (int j = lo; j < q.Length && q[j] < tp[tp.Count - 1] - d + .1; j++) { if (u == null) { u = tp.ToArray(); } b += K(Near(u, q[j] + d), .05); c++; }
                double f = c == 0 ? 0 : Math.Sqrt(a * b / c); if (f > best) best = f;
            }
            sc[i] = best;
        }
        Lugar r = new Lugar(); int i1 = Pico(sc, -1, -1), i2 = Pico(sc, i1, -1), i3 = Pico(sc, i1, i2); r.score = sc[i1]; r.d = Fino(tp, alvos[alvos.Length - 1], centro - faixa + i1 * .01); r.score2 = sc[i2]; r.d2 = Fino(tp, alvos[alvos.Length - 1], centro - faixa + i2 * .01); r.score3 = sc[i3]; r.d3 = Fino(tp, alvos[alvos.Length - 1], centro - faixa + i3 * .01); return r;
    }
    static int Pico(double[] s, int x, int y) { int b = 0; double m = -1; for (int i = 0; i < s.Length; i++) if ((x < 0 || Math.Abs(i - x) > 15) && (y < 0 || Math.Abs(i - y) > 15) && s[i] > m) { m = s[i]; b = i; } return b; }
    static double Fino(List<double> tp, double[] q, double d) { List<double> e = new List<double>(); foreach (double t in tp) { double z = -Near(q, t - d); if (Math.Abs(z) < .11) e.Add(z); } return e.Count > 3 ? d + Med(e) : d; }
    public static double Med(List<double> e) { e.Sort(); int n = e.Count; return n == 0 ? 0 : n % 2 == 1 ? e[n / 2] : (e[n / 2 - 1] + e[n / 2]) / 2; }

    /// Trechos fáceis de reconhecer: poucas notas por segundo e um ritmo que não se parece com ele mesmo deslocado. Do melhor para o pior.
    public static List<double> Trechos(double[] q, double len, double ate)
    {
        List<double[]> r = new List<double[]>();
        for (double a = Math.Max(0, q[0] - .5); a + len < ate; a += 2)
        {
            List<double> w = new List<double>(); foreach (double x in q) if (x >= a && x < a + len) w.Add(x); if (w.Count < 14 || w.Count > len * 3.6) continue;
            double gap = 0; for (int i = 1; i < w.Count; i++) gap = Math.Max(gap, w[i] - w[i - 1]); if (gap > 3.2) continue;
            double s2 = 0; for (double d = -6; d <= 6; d += .02) if (Math.Abs(d) > .15) { double s = 0, b = 0; foreach (double t in w) s += K(Near(q, t - d), .05); int c = 0; double[] u = w.ToArray(); foreach (double x in q) if (x >= a - d && x < a + len - d) { b += K(Near(u, x + d), .05); c++; } s2 = Math.Max(s2, c == 0 ? 0 : Math.Sqrt(s / w.Count * b / c)); }
            r.Add(new[] { a, s2 + .0006 * a });     // de preferência no começo, onde o andamento ainda não teve tempo de se afastar
        }
        r.Sort((x, y) => x[1].CompareTo(y[1])); List<double> o = new List<double>(); foreach (double[] x in r) { bool ok = true; foreach (double z in o) if (Math.Abs(z - x[0]) < len) ok = false; if (ok) o.Add(x[0]); } return o;
    }

    // ---------- curva da música inteira ----------
    const double PASSO = 2, GR = .01; const int MV = 6;
    /// Caminho mais provável do desvio ao longo da música (programação dinâmica): a cada 2 s ele muda no máximo 60 ms, e mudar custa.
    static double[] Caminho(List<Toque> tp, double[] notas, double[] bat, double d0, double faixa, double fim, List<double[]> presos)
    {
        int S = (int)Math.Round(2 * faixa / GR) + 1, T = (int)(fim / PASSO) + 1; double[,] E = new double[T, S]; short[,] bk = new short[T, S]; double[] tr = new double[2 * MV + 1]; for (int m = -MV; m <= MV; m++) tr[m + MV] = -.5 * (m / STR) * (m / STR);
        foreach (Toque q in tp) { int k = (int)(q.t / PASSO); if (k < 0 || k >= T) continue; for (int s = 0; s < S; s++) E[k, s] += Math.Log(.06 + K(Near(q.beat ? bat : notas, q.t - (d0 - faixa + s * GR)), .045)); }
        foreach (double[] p in presos) { int k = Math.Max(0, Math.Min(T - 1, (int)(p[0] / PASSO))); for (int s = 0; s < S; s++) { double z = (d0 - faixa + s * GR - p[1]) / .02; E[k, s] -= Math.Min(60, .5 * z * z); } }
        double[] c = new double[S], n = new double[S]; for (int s = 0; s < S; s++) c[s] = E[0, s];
        for (int k = 1; k < T; k++) { for (int s = 0; s < S; s++) { double b = -1e18; int bi = 0; for (int m = -MV; m <= MV; m++) { int j = s + m; if (j < 0 || j >= S) continue; double v = c[j] + tr[m + MV]; if (v > b) { b = v; bi = m; } } n[s] = b + E[k, s]; bk[k, s] = (short)bi; } double[] x = c; c = n; n = x; }
        int at = 0; for (int s = 1; s < S; s++) if (c[s] > c[at]) at = s; double[] o = new double[T]; for (int k = T - 1; k >= 0; k--) { o[k] = d0 - faixa + at * GR; at += k > 0 ? bk[k, at] : 0; } return o;
    }
    static double Lin(double[] y, double x0, double h, double x) { double f = (x - x0) / h; if (f <= 0) return y[0]; int i = (int)f; if (i >= y.Length - 1) return y[y.Length - 1]; f -= i; return y[i] * (1 - f) + y[i + 1] * f; }

    /// Devolve pontos {tempo do vídeo, desvio}. Presos são pontos confirmados à mão {vídeo, desvio}: valem muito mais que um toque.
    public static List<double[]> Curva(List<Toque> tp, double[] notas, double[] bat, double d0, double faixa, double fim, List<double[]> presos)
    {
        double[] c = Caminho(tp, notas, bat, d0, faixa, fim, presos); const double H = 6; double a = 1e9, b = -1e9; foreach (Toque q in tp) { a = Math.Min(a, q.t); b = Math.Max(b, q.t); } foreach (double[] p in presos) { a = Math.Min(a, p[0]); b = Math.Max(b, p[0]); }
        int n = Math.Max(2, (int)Math.Ceiling((b - a) / H) + 1); double[] y = new double[n]; for (int i = 0; i < n; i++) y[i] = Lin(c, PASSO / 2, PASSO, a + i * H);
        for (int it = 0; it < 6; it++)
        {
            double[,] A = new double[n, n]; double[] r = new double[n];
            Action<double, double, double> obs = (t, z, w) => { double f = (t - a) / H; int i = Math.Max(0, Math.Min(n - 2, (int)f)); f -= i; A[i, i] += w * (1 - f) * (1 - f); A[i, i + 1] += w * f * (1 - f); A[i + 1, i] += w * f * (1 - f); A[i + 1, i + 1] += w * f * f; r[i] += w * (1 - f) * z; r[i + 1] += w * f * z; };
            foreach (Toque q in tp) { double x = Lin(y, a, H, q.t), e = -Near(q.beat ? bat : notas, q.t - x); if (Math.Abs(e) < .12) obs(q.t, x + e, Peso(q.beat ? bat : notas, q.t - x) / (1 + e / .035 * (e / .035))); }
            foreach (double[] p in presos) obs(p[0], p[1], 40);
            double L2 = LIS, L1 = .05; for (int i = 0; i < n; i++) A[i, i] += 1e-6;
            for (int i = 0; i + 1 < n; i++) { A[i, i] += L1; A[i + 1, i + 1] += L1; A[i, i + 1] -= L1; A[i + 1, i] -= L1; }
            for (int i = 1; i + 1 < n; i++) { int[] j = { i - 1, i, i + 1 }; double[] g = { 1, -2, 1 }; for (int u = 0; u < 3; u++) for (int v = 0; v < 3; v++) A[j[u], j[v]] += L2 * g[u] * g[v]; }
            for (int i = 0; i < n; i++) r[i] += 1e-6 * y[i]; y = Resolve(A, r);
        }
        List<double[]> o = new List<double[]>(); for (int i = 0; i < n; i++) o.Add(new[] { a + i * H, y[i] }); return o;
    }
    static double[] Resolve(double[,] A, double[] r) { int n = r.Length; for (int i = 0; i < n; i++) for (int j = i + 1; j < Math.Min(n, i + 4); j++) { double f = A[j, i] / A[i, i]; if (f == 0) continue; for (int k = i; k < Math.Min(n, i + 4); k++) A[j, k] -= f * A[i, k]; r[j] -= f * r[i]; } double[] x = new double[n]; for (int i = n - 1; i >= 0; i--) { double s = r[i]; for (int k = i + 1; k < Math.Min(n, i + 4); k++) s -= A[i, k] * x[k]; x[i] = s / A[i, i]; } return x; }
    public static double Em(List<double[]> c, double t) { if (t <= c[0][0]) return c[0][1]; for (int i = 1; i < c.Count; i++) if (t <= c[i][0]) { double f = (t - c[i - 1][0]) / (c[i][0] - c[i - 1][0]); return c[i - 1][1] * (1 - f) + c[i][1] * f; } return c[c.Count - 1][1]; }

    /// quanto dá para confiar em cada trecho de 10 s
    public static List<Trecho> Notas(List<Toque> tp, double[] notas, double[] bat, List<double[]> c, double ini, double fim, List<double[]> presos)
    {
        List<Trecho> o = new List<Trecho>(); int m = Math.Max(1, (int)Math.Round((fim - ini) / 10)); double w = (fim - ini) / m;
        for (int i = 0; i < m; i++)
        {
            Trecho x = new Trecho { a = ini + i * w, b = ini + (i + 1) * w }; List<double> e = new List<double>(), e1 = new List<double>(), e2 = new List<double>(); int tot = 0, alvo = 0; foreach (double q in notas) if (q + Em(c, x.a) >= x.a && q + Em(c, x.a) < x.b) alvo++;
            foreach (Toque q in tp) if (q.t >= x.a - 2 && q.t < x.b + 2) { double z = -Near(q.beat ? bat : notas, q.t - Em(c, q.t)); tot++; if (Peso(q.beat ? bat : notas, q.t - Em(c, q.t)) < .25) { tot--; continue; } if (Math.Abs(z) < .12) { e.Add(z); (q.pass == 0 ? e1 : e2).Add(z); } }
            x.n = e.Count; double md = Med(e), mad = 0; if (e.Count > 0) { List<double> g = new List<double>(); foreach (double z in e) g.Add(Math.Abs(z - md)); mad = 1.48 * Med(g); } x.err = e.Count > 1 ? Math.Abs(md) + mad / Math.Sqrt(e.Count) : 1; if (e1.Count > 5 && e2.Count > 5) x.dif = Med(e2) - Med(e1);
            bool mao = false; foreach (double[] p in presos) if (p[0] >= x.a - 3 && p[0] < x.b + 3) mao = true;
            x.cor = mao ? 2 : alvo < 2 && tot < 3 ? 2 : e.Count >= 8 && x.err < .018 && mad < .055 && e.Count > .6 * tot ? 2 : e.Count >= 5 && x.err < .03 ? 1 : 0; if (!double.IsNaN(x.dif) && Math.Abs(x.dif) > .045 && x.cor == 2 && !mao) x.cor = 1; o.Add(x);
        }
        return o;
    }
}
