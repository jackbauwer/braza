// Prova do casador, sem jogo: toques reais do jogador com deformação conhecida e tocador simulado "de ouvido".
using System; using System.Collections.Generic; using System.Globalization; using System.IO;
static class TesteCasa
{
    static CultureInfo I = CultureInfo.InvariantCulture; static Random R = new Random(7);
    static double Ga() { return Math.Sqrt(-2 * Math.Log(1 - R.NextDouble())) * Math.Cos(6.2831853 * R.NextDouble()); }
    static double[] On(Note[] n) { List<double> o = new List<double>(); foreach (Note x in n) if (o.Count == 0 || x.t - o[o.Count - 1] > .001) o.Add(x.t); return o.ToArray(); }
    /// Toques de verdade: a pessoa seguia a tela, então a curva tem de ser o alinhamento usado (constante) mais a deformação posta aqui.
    static void Reais(string raiz, string[] vs, string[] nm)
    {
        string[] arq = { "20261224_124122_yt_9SriJAPXCNo", "20261224_134426_yt_SBRoI0sG8Jg" }; double[] d0 = { .2111, .3602 };
        foreach (double fx in new[] { 2.5, 1.2, .3 }) for (int v = 0; v < 2; v++)
                {
                    YtMap m = YtMap.LoadTab(Path.Combine(raiz, "mapas", vs[v] + ".guitarra.txt"), "nada"); double[] N = On(m.nom[3].notes); List<double> tp = new List<double>(); foreach (string l in File.ReadAllLines(Path.Combine(raiz, "dados/partidas", arq[v] + ".txt"))) { string[] a = l.Split(';'); double z; if (a.Length == 6 && (a[0] == "A" || a[0] == "F") && double.TryParse(a[1], NumberStyles.Float, I, out z)) { z -= double.Parse(a[3], I) / 1000; if (tp.Count == 0 || z - tp[tp.Count - 1] > .03) tp.Add(z); } }
                    string s = ""; foreach (double wp in new[] { 0, .001, -.001, .003, -.003 }) foreach (double onde in new[] { .15, .4 })
                        {
                            List<Toque> q = tp.ConvertAll(x => new Toque { t = x * (1 + wp) + 1.3 }); double c = tp[(int)(tp.Count * onde)]; Func<double, double> V = x => d0[v] + x * wp + 1.3; List<double[]> cv = Casa.Curva(q, N, m.nomBeats, V(c), fx, q[q.Count - 1].t + 5, new List<double[]> { new[] { c * (1 + wp) + 1.3, V(c) } });
                            List<double> e = new List<double>(); for (double x = tp[0] + 2; x < tp[tp.Count - 1] - 2; x += 3) e.Add((Casa.Em(cv, x * (1 + wp) + 1.3) - V(x)) * 1000); s += string.Format(" {0:+0.0;-0.0;0}%:{1:F0}/{2:F0}", wp * 100, Pct(e, .95), Pct(e, 1));
                        }
                    Console.WriteLine("faixa {0}  {1,-12} p95/max ms {2}", fx, nm[v], s);
                }
    }
    static double Pct(List<double> e, double p) { List<double> a = new List<double>(); foreach (double x in e) a.Add(Math.Abs(x)); a.Sort(); return a[(int)((a.Count - 1) * p)]; }
    static void Main(string[] ar)
    {
        CultureInfo.DefaultThreadCurrentCulture = I; System.Threading.Thread.CurrentThread.CurrentCulture = I; string raiz = ar[0];
        string[] vs = { "9SriJAPXCNo", "SBRoI0sG8Jg", "rYtJZAn7by4" }, nm = { "Impulse", "Love of God", "Tender" };
        if (ar.Length > 3) { Casa.PG = double.Parse(ar[1]); Casa.STR = double.Parse(ar[2]); Casa.LIS = double.Parse(ar[3]); } bool curto = ar.Length > 4; if (curto) Console.WriteLine("#### PG {0} STR {1} LIS {2}", ar[1], ar[2], ar[3]);
        bool reais = ar.Length > 1 && ar[1] == "reais"; if (reais) Reais(raiz, vs, nm); if (reais) return;
        for (int v = 0; v < 3; v++)
        {
            YtMap m = YtMap.LoadTab(Path.Combine(raiz, "mapas", vs[v] + ".guitarra.txt"), "nada"); double[][] al = { On(m.nom[1].notes), On(m.nom[2].notes), On(m.nom[3].notes) }; double[] N = al[2], B = m.nomBeats; double fim = m.end;
            var sw = System.Diagnostics.Stopwatch.StartNew(); List<double> tr = Casa.Trechos(N, 18, fim * .5); Console.WriteLine("== {0}: trechos para achar o lugar: {1} ({2} ms)", nm[v], string.Join(" ", tr.ConvertAll(x => x.ToString("F0"))), sw.ElapsedMilliseconds); if (tr.Count == 0) continue;
            foreach (string f in Directory.GetFiles(Path.Combine(raiz, "dados/partidas"), "*" + vs[v] + ".txt"))
            {
                List<double> tp = new List<double>(); foreach (string l in File.ReadAllLines(f)) { string[] a = l.Split(';'); double z; if (a.Length == 6 && (a[0] == "A" || a[0] == "F") && double.TryParse(a[1], NumberStyles.Float, I, out z)) { z -= double.Parse(a[3], I) / 1000; if (tp.Count == 0 || z - tp[tp.Count - 1] > .03) tp.Add(z); } } if (tp.Count < 300 || curto) continue;
                List<Toque> t0 = tp.ConvertAll(x => new Toque { t = x }); double c0 = Casa.Achar(tp.GetRange(20, 30), al, 0, 6).d; List<double[]> ref0 = Casa.Curva(t0, N, B, c0, 1, tp[tp.Count - 1] + 5, new List<double[]>());
                foreach (double wp in new[] { 0, .001, .003, -.003 }) foreach (double sh in new[] { 2.3, -1.7 })
                    {
                        List<double> q = tp.ConvertAll(x => x * (1 + wp) + sh); List<Toque> tq = q.ConvertAll(x => new Toque { t = x }); Lugar g = Casa.Achar(q.GetRange(20, 30), al, 0, 6); List<double[]> cv = Casa.Curva(tq, N, B, g.d, 2.5, q[q.Count - 1] + 5, new List<double[]>()); List<double> er = new List<double>();
                        for (double x = tp[0] + 2; x < tp[tp.Count - 1] - 2; x += 3) er.Add((Casa.Em(cv, x * (1 + wp) + sh) - (Casa.Em(ref0, x) + x * wp + sh)) * 1000);
                        Console.WriteLine("  toques reais {0}, andamento {1:+0.0;-0.0;0}% e {2:+0.0;-0.0} s: lugar {3} ({4:F2} x {5:F2}); diferença para a curva sem deformação p50 {6:F0} p95 {7:F0} max {8:F0} ms", Path.GetFileName(f).Substring(9, 6), wp * 100, sh, g.Certo ? "certo" : g.Duvida ? "duvida" : "recusa", g.score, g.score2, Pct(er, .5), Pct(er, .95), Pct(er, 1));
                    }
            }
            foreach (int modo in new[] { 0, 1, 2 }) foreach (double sd in new[] { .03, .05 })
                {
                    int certo = 0, errado = 0, dv = 0, dvOk = 0, rec = 0, tot = curto ? 24 : 60; List<double>[] E = new List<double>[4]; for (int i = 0; i < 4; i++) E[i] = new List<double>(); int[] cor = new int[3]; double pior = 0; List<double> verdeE = new List<double>();
                    for (int k = 0; k < tot; k++)
                    {
                        double st = (R.NextDouble() * 2 - 1) * 3, bias = -.02, w1 = (R.NextDouble() * 2 - 1) * .002, am = modo == 1 ? .15 : modo == 2 ? .0 : .05, ph = R.NextDouble() * 6, per = 50 + 60 * R.NextDouble(); Func<double, double> D = s => st + w1 * s + am * Math.Sin(s / per * 6.283 + ph);
                        // etapa 1
                        double a = tr[k % Math.Min(2, tr.Count)]; List<double> p = Toca(N, a + 1, a + 18, D, sd, bias, .15, .1, 7); if (p.Count < 8) { rec++; continue; } Lugar g = Casa.Achar(p, al, 0, 6); double tru = D(a + 9) + bias; bool ok = Math.Abs(g.d - tru) < .08;
                        if (g.Certo) { if (ok) certo++; else errado++; } else if (g.Duvida) { dv++; if (ok || Math.Abs(g.d2 - tru) < .08 || Math.Abs(g.d3 - tru) < .08) dvOk++; } else rec++;
                        // música inteira, uma e duas passadas; notas (0,1) ou batida (2)
                        List<Toque> all = new List<Toque>(); List<double[]> pr = new List<double[]>(); pr.Add(new[] { a + 9 + D(a + 9), D(a + 9) + bias + .01 * Ga() }); for (int ps = 0; ps < 2; ps++)
                        {
                            foreach (double x in modo == 2 ? Toca(B, 0, fim, D, sd, bias, .1, .03, 9) : Toca(N, 0, fim, D, sd, bias, .15, .1, 7)) all.Add(new Toque { t = x, beat = modo == 2, pass = ps });
                            List<double[]> cv = Casa.Curva(all, N, B, tru, 2.5, fim + 5, pr); foreach (Trecho z in Casa.Notas(all, N, B, cv, 0, fim, pr)) if (ps == 0) { cor[z.cor]++; double me = 0; for (double x = z.a; x < z.b; x += 2) me = Math.Max(me, Math.Abs(Casa.Em(cv, x + D(x)) - D(x) - bias) * 1000); if (z.cor == 2) verdeE.Add(me); }
                            for (double s = N[0]; s < N[N.Length - 1]; s += 4) { double e = (Casa.Em(cv, s + D(s)) - D(s) - bias) * 1000; if (ps == 0) { E[s < fim / 3 ? 0 : s < fim * 2 / 3 ? 1 : 2].Add(e); pior = Math.Max(pior, Math.Abs(e)); } else E[3].Add(e); }
                        }
                    }
                    Console.WriteLine("  simulado {0}, mão {1:F0} ms: lugar certo {2}, ERRADO {3}, dúvida {4} (certo entre as opções {5}), nova tentativa {6} de {7} | erro p95 começo {8:F0} meio {9:F0} fim {10:F0} pior {11:F0} ms; duas passadas p95 {12:F0} | cores verde {13} amarelo {14} vermelho {15}; pior erro em trecho verde p99 {16:F0} ms",
                        modo == 0 ? "notas" : modo == 1 ? "notas, andamento ondulando" : "batida", sd * 1000, certo, errado, dv, dvOk, rec, tot, Pct(E[0], .95), Pct(E[1], .95), Pct(E[2], .95), pior, Pct(E[3], .95), cor[2], cor[1], cor[0], Pct(verdeE, .99));
                }
        }
    }
    /// toca o que ouve: erra o tempo, pula notas, põe toques a mais e não consegue mais que "max" toques por segundo
    static List<double> Toca(double[] q, double a, double b, Func<double, double> D, double sd, double bias, double falta, double mais, double max)
    {
        List<double> o = new List<double>(); double last = -9; foreach (double s in q) { if (s < a || s > b) continue; if (R.NextDouble() < falta) continue; double t = s + D(s) + bias + sd * Ga(); if (t - last < 1 / max) continue; last = t; if (t > 0) o.Add(t); if (R.NextDouble() < mais) o.Add(t + .1 + R.NextDouble() * .4); }
        o.Sort(); return o;
    }
}
