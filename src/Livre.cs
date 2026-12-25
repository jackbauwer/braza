// Final livre: casa a sequência de toques com a sequência de notas sem supor andamento.
// Só matemática: não sabe nada de tela, vídeo ou arquivo.
using System;
using System.Collections.Generic;

struct ToqueL { public double t, vel; public int pass, jan; }      // instante no vídeo (já sem o fone), velocidade, passada e janela
class Grupo { public double t; public int n, de; }                 // toques de passadas diferentes na mesma nota: n apareceram, de "de" passadas possíveis
class NotaL { public double s, v, conf; }                          // partitura, vídeo e certeza 0..1

static class Livre
{
    /// junta as passadas: toques a menos de 110 ms, um por passada, viram um só
    public static List<Grupo> Junta(List<ToqueL> tp, Func<double, int> passadas)
    {
        List<ToqueL> q = new List<ToqueL>(tp); q.Sort((x, y) => x.t.CompareTo(y.t)); List<Grupo> o = new List<Grupo>(); List<double> w = new List<double>(); HashSet<int> ps = new HashSet<int>();
        Action fecha = () => { if (w.Count == 0) return; double m = Casa.Med(w); o.Add(new Grupo { t = m, n = w.Count, de = Math.Max(w.Count, passadas(m)) }); w.Clear(); ps.Clear(); };
        foreach (ToqueL x in q) { int id = x.pass * 100 + x.jan; if (w.Count > 0 && (x.t - w[0] > .11 || ps.Contains(id))) fecha(); w.Add(x.t); ps.Add(id); } fecha(); return Une(q, o, passadas);
    }
    /// a mão espalha mais que 110 ms: grupos vizinhos que nenhuma passada tocou duas vezes são a mesma nota
    static List<Grupo> Une(List<ToqueL> q, List<Grupo> g, Func<double, int> passadas)
    {
        List<List<ToqueL>> m = new List<List<ToqueL>>(); int k = 0; foreach (Grupo x in g) { m.Add(q.GetRange(k, x.n)); k += x.n; }
        while (true)
        {
            int b = -1; double mb = .13; for (int i = 0; i + 1 < m.Count; i++) { double d = Med(m[i + 1]) - Med(m[i]); if (d >= mb || m[i + 1][m[i + 1].Count - 1].t - m[i][0].t > .22 || m[i].Exists(x => m[i + 1].Exists(y => y.pass == x.pass && y.jan == x.jan))) continue; mb = d; b = i; }
            if (b < 0) break; m[b].AddRange(m[b + 1]); m.RemoveAt(b + 1);
        }
        return m.ConvertAll(x => { double c = Med(x); return new Grupo { t = c, n = x.Count, de = Math.Max(x.Count, passadas(c)) }; });
    }
    static double Med(List<ToqueL> x) { return Casa.Med(x.ConvertAll(y => y.t)); }
    /// quanto duas passadas da mesma janela concordam, 0..1. O desvio constante entre elas não conta.
    public static double Acordo(List<double> a, List<double> b)
    {
        if (a.Count == 0 && b.Count == 0) return 1; if (a.Count == 0 || b.Count == 0) return 0; double best = 0; for (double d = -.12; d <= .121; d += .02) { int c = 0, j = 0; foreach (double x in a) { while (j < b.Count && b[j] - d < x - .09) j++; if (j < b.Count && Math.Abs(b[j] - d - x) <= .09) { c++; j++; } } best = Math.Max(best, c / (double)Math.Max(a.Count, b.Count)); } return best;
    }
    const int DI = 4, DJ = 5;
    static double Soma(double a, double b) { if (a < b) { double z = a; a = b; b = z; } return b < a - 40 ? a : a + Math.Log(1 + Math.Exp(b - a)); }
    /// s: notas; alt: a mesma nota em outra leitura do ritmo (ou null). A nota 0 é a última do trecho firme, com lugar conhecido v0.
    /// Probabilidade de cada par nota-toque por ida e volta em estados de segunda ordem: o que custa é o ritmo mudar de repente, não ser lento ou rápido.
    public static List<NotaL> Casa_(double[] s, double[] alt, double v0, List<Grupo> g, out double ajuste, double ate = 1e9)
    {
        int M = s.Length, J = g.Count + 1; double[] t = new double[J], fora = new double[J]; t[0] = v0; for (int j = 1; j < J; j++) { t[j] = g[j - 1].t; double p = g[j - 1].n / (double)g[j - 1].de; fora[j] = (p > .75 ? -3.2 : p > .45 ? -2 : -.9) - (p > .45 ? 1.2 * Math.Max(0, g[j - 1].n - 2) : 0); }     // o que foi tocado em muitas passadas não é engano
        double[] fs = new double[J + 1]; for (int j = 0; j < J; j++) fs[j + 1] = fs[j] + fora[j]; double falta = -2.3; int K = DI * DJ; double[] F = new double[M * J * K], B = new double[M * J * K]; for (int x = 0; x < F.Length; x++) F[x] = B[x] = -1e18; double[][] pf = alt == null ? new[] { s } : new[] { s, alt };
        Func<int, int, int, int, int, double> raz = (p, i0, j0, i1, j1) => Math.Log((t[j1] - t[j0]) / Math.Max(.02, pf[p][i1] - pf[p][i0]));
        Func<double, double> sg = dt => { double z = .06 / Math.Max(.05, dt); return z * z * 2; };
        Func<int, int, int, int, double> pulo = (i0, j0, i1, j1) => falta * (i1 - i0 - 1) + fs[j1] - fs[j0 + 1];
        Func<int, int, int, int, double> um = (i0, j0, i1, j1) => { double b = -1e18; for (int p = 0; p < pf.Length; p++) { double r = raz(p, i0, j0, i1, j1), v = .3 * .3 + sg(t[j1] - t[j0]); b = Math.Max(b, -.5 * r * r / v - .5 * Math.Log(v)); } return b; };
        Func<int, int, int, int, int, int, double> dois = (i0, j0, i1, j1, i2, j2) => { double b = -1e18; for (int p = 0; p < pf.Length; p++) { double r = raz(p, i1, j1, i2, j2), q = raz(p, i0, j0, i1, j1), v = .28 * .28 + sg(t[j2] - t[j1]) + sg(t[j1] - t[j0]); b = Math.Max(b, -.5 * (r - q) * (r - q) / v - .5 * Math.Log(v) - .5 * r * r / (.6 * .6)); } return b; };
        for (int i = 1; i < M; i++) for (int j = 1; j < J; j++) for (int a = 1; a <= DI && a <= i; a++) for (int b = 1; b <= DJ && b <= j; b++)
                    {
                        int i1 = i - a, j1 = j - b, x = (i * J + j) * K + (a - 1) * DJ + b - 1; if ((i1 == 0) != (j1 == 0) || t[j] - t[j1] < .05) continue; double pu = pulo(i1, j1, i, j);
                        if (i1 == 0) { F[x] = um(0, 0, i, j) + pu; continue; } double z = -1e18; for (int a2 = 1; a2 <= DI && a2 <= i1; a2++) for (int b2 = 1; b2 <= DJ && b2 <= j1; b2++) { double f = F[(i1 * J + j1) * K + (a2 - 1) * DJ + b2 - 1]; if (f > -1e17) z = Soma(z, f + dois(i1 - a2, j1 - b2, i1, j1, i, j)); } if (z > -1e17) F[x] = z + pu;
                    }
        double tot = -1e18; for (int i = M - 1; i >= 1; i--) for (int j = J - 1; j >= 1; j--)
            {
                double fim = falta * (M - 1 - i) + fs[J] - fs[j + 1]; for (int a = 1; a <= DI && a <= i; a++) for (int b = 1; b <= DJ && b <= j; b++)
                    {
                        int x = (i * J + j) * K + (a - 1) * DJ + b - 1; if (F[x] < -1e17) continue; double z = fim; for (int c = 1; c <= DI && i + c < M; c++) for (int d = 1; d <= DJ && j + d < J; d++) { double w = B[((i + c) * J + j + d) * K + (c - 1) * DJ + d - 1]; if (w > -1e17) z = Soma(z, w + dois(i - a, j - b, i, j, i + c, j + d) + pulo(i, j, i + c, j + d)); } B[x] = z; tot = Soma(tot, F[x] + fim);
                    }
            }
        List<NotaL> o = new List<NotaL>(); o.Add(new NotaL { s = s[0], v = v0, conf = 1 }); double soma = 0; int us = 0;
        for (int i = 1; i < M; i++) { double bp = 0; int bj = -1; for (int j = 1; j < J; j++) { double z = -1e18; for (int k = 0; k < K; k++) { int x = (i * J + j) * K + k; if (F[x] > -1e17 && B[x] > -1e17) z = Soma(z, F[x] + B[x]); } double p = Math.Exp(z - tot); if (p > bp) { bp = p; bj = j; } } o.Add(new NotaL { s = s[i], v = bj > 0 ? t[bj] : double.NaN, conf = bp }); }
        // quanto o ritmo encontrado é parecido com alguma leitura: toques que não são desta música dão salto atrás de salto
        for (int i = 2; i < M; i++) if (o[i].conf > .5 && o[i - 1].conf > .5 && o[i - 2].conf > .5 && o[i].v > o[i - 1].v && o[i - 1].v > o[i - 2].v) { double b = 9; for (int p = 0; p < pf.Length; p++) { double r = Math.Log((o[i].v - o[i - 1].v) / (pf[p][i] - pf[p][i - 1])), q = Math.Log((o[i - 1].v - o[i - 2].v) / (pf[p][i - 1] - pf[p][i - 2])); b = Math.Min(b, Math.Abs(r - q)); } soma += Math.Min(1, b); us++; }
        ajuste = us < 3 ? 1 : soma / us; Completa(o, .5, ate); return o;
    }
    /// notas sem toque certo entram entre as vizinhas certas; o tempo nunca anda para trás
    public static void Completa(List<NotaL> o, double min = .5, double ate = 1e9)
    {
        int a = 0; for (int i = 1; i < o.Count; i++) { if (double.IsNaN(o[i].v) || o[i].conf < min || o[i].v < o[a].v + .04 * (i - a)) { if (o[i].conf >= min) o[i].conf = 0; continue; } for (int k = a + 1; k < i; k++) o[k].v = o[a].v + (o[i].v - o[a].v) * (o[k].s - o[a].s) / (o[i].s - o[a].s); a = i; }
        int c = Math.Max(0, a - 6); double r = a > c ? Math.Max(.6, Math.Min(2, (o[a].v - o[c].v) / (o[a].s - o[c].s))) : 1; if (a < o.Count - 1 && ate < 1e8) r = Math.Min(r, Math.Max(.05, (ate - .1 - o[a].v) / (o[o.Count - 1].s - o[a].s))); for (int k = a + 1; k < o.Count; k++) o[k].v = o[a].v + (o[k].s - o[a].s) * r;
    }
}
