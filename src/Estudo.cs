// O que dá para aprender com as partidas já jogadas. Só matemática: recebe o texto dos registros e o mapa, devolve sugestões.
using System;
using System.Collections.Generic;
using System.Globalization;

class EPart { public string nome, vis = "", alin = ""; public byte[] r; public float[] e; public List<double[]> f = new List<double[]>(); public List<double[]> m = new List<double[]>(); public List<double[]> pts = new List<double[]>(); public int dif, julg, ok; public double Pct { get { return 100.0 * ok / Math.Max(1, julg); } } }   // r: 0 não julgada, 1 acerto, 2 perdida; f: toques fora {partitura, trilha}; m: setas {vídeo, s}
class ESug { public char tipo; public int i, lane, nova = -1, k, n; public double s, d, p, a, z; }     // C cor, M mover, T treinar, S setas

static class Estudo
{
    static readonly CultureInfo I = CultureInfo.InvariantCulture; static double D(string s) { return double.Parse(s, I); }
    public const double ALFA = .01, RAPIDA = .15;

    /// lê um registro e liga cada nota julgada à nota do mapa pela sequência de trilhas: vale mesmo com setas usadas no meio
    public static EPart Le(string nome, string[] l, double[] s, int[] lane)
    {
        EPart p = new EPart { nome = nome, dif = -1 }; List<double[]> ev = new List<double[]>(), fo = new List<double[]>();
        foreach (string x in l)
        {
            if (x.StartsWith("musica ")) { int q = x.LastIndexOf(' '); p.dif = int.Parse(x.Substring(q + 1)); } else if (x.StartsWith("ponto ")) { string[] a = x.Split(' '); p.pts.Add(new[] { D(a[1]), D(a[2]) }); }
            else if (x.Length > 3 && x[1] == ';' && x[0] != 'R') { string[] a = x.Split(';'); if (a.Length < 6) continue; if (x[0] == 'A' || x[0] == 'P') ev.Add(new[] { D(a[4]), D(a[5]) - 1, x[0] == 'A' ? 1 : 2, D(a[2]) }); else if (x[0] == 'F') fo.Add(new[] { D(a[1]) - D(a[3]) / 1000, D(a[5]) - 1 }); else if (x[0] == 'M' || x[0] == 'B') p.m.Add(new[] { D(a[1]), D(a[2]) / 1000, x[0] == 'B' ? 1 : 0 }); }
        }
        ev.Sort((x, y) => x[0] != y[0] ? x[0].CompareTo(y[0]) : x[1].CompareTo(y[1])); int n = s.Length, m = ev.Count; p.r = new byte[n]; p.e = new float[n]; if (m == 0) return p;
        int[] par = Liga(lane, ev); List<double[]> li = new List<double[]>(); for (int j = 0; j < m; j++) { int i = par[j]; if (i < 0) continue; p.r[i] = (byte)ev[j][2]; p.e[i] = (float)ev[j][3]; p.julg++; if (ev[j][2] == 1) p.ok++; if (li.Count == 0 || ev[j][0] > li[li.Count - 1][0] + .001 && s[i] > li[li.Count - 1][1]) li.Add(new[] { ev[j][0], s[i] }); }
        foreach (double[] x in fo) { double c = Leva(li, x[0]); if (!double.IsNaN(c)) p.f.Add(new[] { c, x[1] }); } return p;
    }
    static double Leva(List<double[]> li, double v) { if (li.Count < 2 || v < li[0][0] - .5 || v > li[li.Count - 1][0] + .5) return double.NaN; int a = 0, b = li.Count - 1; while (b - a > 1) { int m = (a + b) / 2; if (li[m][0] <= v) a = m; else b = m; } double[] p = li[a], q = li[b]; if (v < p[0]) return p[1] + v - p[0]; if (v > q[0]) return q[1] + v - q[0]; return p[1] + (v - p[0]) * (q[1] - p[1]) / (q[0] - p[0]); }
    /// maior subsequência comum das trilhas
    static int[] Liga(int[] a, List<double[]> ev)
    {
        int n = a.Length, m = ev.Count; int[] o = new int[m]; for (int j = 0; j < m; j++) o[j] = -1; ushort[,] L = new ushort[n + 1, m + 1]; for (int i = n - 1; i >= 0; i--) for (int j = m - 1; j >= 0; j--) L[i, j] = a[i] == (int)ev[j][1] ? (ushort)(L[i + 1, j + 1] + 1) : Math.Max(L[i + 1, j], L[i, j + 1]);
        for (int i = 0, j = 0; i < n && j < m;) if (a[i] == (int)ev[j][1] && L[i, j] == L[i + 1, j + 1] + 1) o[j++] = i++; else if (L[i + 1, j] >= L[i, j + 1]) i++; else j++; return o;
    }

    /// quão rápida é a passagem em volta de cada nota: o menor intervalo até outra nota de instante diferente
    public static double[] Folga(double[] s) { int n = s.Length; double[] g = new double[n]; for (int i = 0; i < n; i++) { double a = 9, b = 9; for (int j = i - 1; j >= 0; j--) if (s[i] - s[j] > .001) { a = s[i] - s[j]; break; } for (int j = i + 1; j < n; j++) if (s[j] - s[i] > .001) { b = s[j] - s[i]; break; } g[i] = Math.Min(a, b); } return g; }
    static double Cauda(int k, int n, double q) { double t = 0, c = Math.Pow(1 - q, n); for (int i = 0; i <= n; i++) { if (i >= k) t += c; c *= (n - i) / (double)(i + 1) * q / (1 - q); } return t; }

    /// Mudanças de nota. Só conta o mesmo toque repetido: outra trilha no lugar certo, ou a trilha certa sempre no mesmo lugar errado.
    /// Perder a nota, sozinho, não diz nada sobre o mapa. Em passagem rápida também não: ali o dedo troca por conta própria.
    public static List<ESug> Notas(double[] s, int[] lane, List<EPart> ps, double alfa = ALFA)
    {
        int n = s.Length; List<ESug> o = new List<ESug>(); if (ps.Count < 4) return o; double[] g = Folga(s); int[] nj = new int[n], np = new int[n]; foreach (EPart p in ps) for (int i = 0; i < n; i++) { if (p.r[i] > 0) nj[i]++; if (p.r[i] == 2) np[i]++; }
        List<double[]>[] cor = new List<double[]>[n], mov = new List<double[]>[n]; double expo = 1, perd = 1, cs = .5, ms = .5; int testes = 0;
        for (int i = 0; i < n; i++)
        {
            cor[i] = new List<double[]>(); mov[i] = new List<double[]>(); if (nj[i] < 4 || g[i] < RAPIDA) continue; testes += 5; expo += nj[i];
            foreach (EPart p in ps)
            {
                if (p.r[i] != 2) continue; double[] bc = null, bm = null; int a = Busca(p.f, s[i] - .2); for (; a < p.f.Count && p.f[a][0] < s[i] + .2; a++)
                {
                    double d = p.f[a][0] - s[i]; int l = (int)p.f[a][1]; if (l != lane[i]) { if (Math.Abs(d) < .085 && !Perto(s, lane, i, p.f[a][0], l, .17) && (bc == null || Math.Abs(d) < Math.Abs(bc[0]))) bc = new[] { d, l }; }
                    else if (Math.Abs(d) >= .06 && !Perto(s, lane, i, p.f[a][0], l, .2) && (bm == null || Math.Abs(d) < Math.Abs(bm[0]))) bm = new[] { d, l };
                }
                if (bc != null) { cor[i].Add(bc); cs++; } if (bm != null) { mov[i].Add(bm); ms++; } perd++;
            }
        }
        double med = Math.Min(.5, perd / expo), qc = Math.Min(.5, cs / perd / 2), qm = Math.Min(.5, ms / perd / 2);     // parte das perdas que vira este toque errado, por trilha ou por lado
        for (int i = 0; i < n; i++)
        {
            if (nj[i] < 4 || g[i] < RAPIDA) continue; int[] c = new int[5]; foreach (double[] x in cor[i]) c[(int)x[1]]++; int l = 0; for (int q = 1; q < 5; q++) if (c[q] > c[l]) l = q; double pi = (np[i] + 4 * med) / (nj[i] + 4);     // nota difícil se perde mais: isso não conta contra o mapa
            if (c[l] >= 3 && c[l] >= .8 * nj[i]) { double p = Cauda(c[l], nj[i], qc * pi) * testes; if (p < alfa) o.Add(new ESug { tipo = 'C', i = i, s = s[i], lane = lane[i], nova = l, k = c[l], n = nj[i], p = p }); }
            if (mov[i].Count >= 3) { List<double> d = mov[i].ConvertAll(x => x[0]); d.Sort(); double me = d[d.Count / 2]; int k = d.FindAll(x => Math.Abs(x - me) <= .03).Count; if (k >= 3 && k >= .8 * nj[i]) { double p = Cauda(k, nj[i], qm * pi * .6) * testes; if (p < alfa) o.Add(new ESug { tipo = 'M', i = i, s = s[i], lane = lane[i], d = me, k = k, n = nj[i], p = p }); } }
        }
        o.Sort((x, y) => x.p.CompareTo(y.p)); return o;
    }
    static int Busca(List<double[]> f, double v) { int a = 0, b = f.Count; while (a < b) { int m = (a + b) / 2; if (f[m][0] < v) a = m + 1; else b = m; } return a; }
    /// existe outra nota desta trilha perto do toque? então o toque pode ser dela
    static bool Perto(double[] s, int[] lane, int i, double t, int l, double w) { for (int j = i - 1; j >= 0 && s[j] > t - w; j--) if (lane[j] == l && Math.Abs(s[j] - t) < w) return true; for (int j = i + 1; j < s.Length && s[j] < t + w; j++) if (lane[j] == l && Math.Abs(s[j] - t) < w) return true; return false; }

    /// setas usadas no mesmo lugar em duas partidas ou mais, para o mesmo lado. Os primeiros 20 s não contam: ali a pessoa acerta a música toda.
    public static ESug Setas(List<EPart> ps, Func<double, double> partitura)
    {
        List<double[]> u = new List<double[]>(); int com = 0; for (int q = 0; q < ps.Count; q++) { double s = 0, a = -99, t0 = -99; List<double[]> g = new List<double[]>(); foreach (double[] x in ps[q].m) { if (x[2] == 1 && x[1] == 0) { g.Clear(); s = 0; a = -99; continue; } if (x[0] - a > 15) { if (Math.Abs(s) >= .015) g.Add(new[] { t0, s, q }); s = 0; t0 = x[0]; } s += x[1]; a = x[0]; } if (Math.Abs(s) >= .015) g.Add(new[] { t0, s, q }); if (g.Count > 0) com++; foreach (double[] x in g) if (x[0] > 20) u.Add(new[] { partitura(x[0]), x[1], x[2] }); }
        ESug b = null; foreach (double[] c in u) { List<double> d = new List<double>(), p = new List<double>(); HashSet<int> qs = new HashSet<int>(); foreach (double[] x in u) if (Math.Abs(x[0] - c[0]) < 10 && x[1] * c[1] > 0 && qs.Add((int)x[2])) { d.Add(x[1]); p.Add(x[0]); } if (qs.Count < 2 || b != null && qs.Count <= b.k) continue; d.Sort(); p.Sort(); b = new ESug { tipo = 'S', s = p[0], d = d[d.Count / 2], k = qs.Count, n = ps.Count, lane = 0, nova = 0 }; } return b;
    }

    /// trechos em que mais se perde nota, em todas as partidas juntas: servem para treinar, não para mudar o mapa
    public static List<ESug> Trechos(double[] s, List<EPart> ps, int max)
    {
        List<ESug> c = new List<ESug>(), o = new List<ESug>(); int n = s.Length; if (ps.Count == 0 || n == 0) return o; for (double a = Math.Floor(s[0]); a < s[n - 1]; a += 1) { int j = 0, k = 0, vz = 0; foreach (EPart p in ps) { int pj = 0, pk = 0; for (int i = Acha(s, a); i < n && s[i] < a + 8; i++) { if (p.r[i] > 0) pj++; if (p.r[i] == 2) pk++; } j += pj; k += pk; if (pj > 0 && pk >= 2 && pk >= .08 * pj) vz++; } if (j >= 8 * ps.Count && k >= .12 * j && vz * 2 > ps.Count) c.Add(new ESug { tipo = 'T', a = a, z = a + 8, s = a, k = k, n = j, p = vz }); }
        c.Sort((x, y) => y.k != x.k ? y.k.CompareTo(x.k) : x.a.CompareTo(y.a)); foreach (ESug x in c) { if (o.Exists(y => Math.Abs(y.a - x.a) < 12)) continue; o.Add(x); if (o.Count == max) break; } return o;
    }
    static int Acha(double[] s, double v) { int a = 0, b = s.Length; while (a < b) { int m = (a + b) / 2; if (s[m] < v) a = m + 1; else b = m; } return a; }
}
