// Ferramenta de teste: casa a medida do som de um vídeo (feita por BRASA --ouvir) com as notas de um mapa.
// Diz, de trecho em trecho, em que segundo do vídeo cada ponto da partitura soa.
// uso: ouve.exe medida.txt mapa.guitarra.txt [alinhamento.txt] [--de s] [--faixa s] [--janela s] [--pontos saida.txt] [--notas saida.txt]
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

static class Ouve
{
    static readonly CultureInfo I = CultureInfo.InvariantCulture;
    const double DT = 0.005;                      // passo da curva de ataques, em segundos de vídeo
    class Blk { public long pos; public double ct, d; public bool ok; public byte[] b; }

    public static double[] envA, envH, envL, envM, envT; static double durV, t0V, t1V;

    // ---------- leitura da medida ----------
    static void Le(string f)
    {
        int sr = 48000, N = 1024, H = 256, NB = 24, BL = 2048; List<Blk> bl = new List<Blk>(); string err = null;
        foreach (string l in File.ReadLines(f))
        {
            if (l.StartsWith("ok|")) { string[] a = l.Split('|'); sr = (int)double.Parse(a[1], I); N = int.Parse(a[3]); H = int.Parse(a[4]); NB = int.Parse(a[5]); BL = int.Parse(a[6]); }
            else if (l.StartsWith("err|")) err = l;
            else if (l.StartsWith("# fim duracao ") || l.StartsWith("# estado ")) { int q = l.IndexOf("duracao "); if (q > 0) { double d; if (double.TryParse(l.Substring(q + 8).Trim(), NumberStyles.Float, I, out d) && d > 0) durV = d; } }
            else if (l.StartsWith("k|")) foreach (string s in l.Substring(2).Split(';'))
                {
                    string[] a = s.Split(','); if (a.Length < 8) continue; Blk b = new Blk(); b.pos = long.Parse(a[0]); b.ct = double.Parse(a[1], I); b.ok = a[2] == "0" && Math.Abs(double.Parse(a[3], I) - 1) < 1e-6 && a[4] == "0"; b.b = Convert.FromBase64String(a[7]); bl.Add(b);
                }
        }
        if (err != null) Console.WriteLine("AVISO da pagina: " + err);
        if (bl.Count < 50) throw new Exception("medida vazia ou curta: " + bl.Count + " blocos");
        double per = (double)BL / sr; int nb = bl.Count;
        // bloco vale se o vídeo andou junto com o som
        for (int k = 0; k < nb; k++) { Blk b = bl[k]; b.d = b.ct - (b.pos + BL) / (double)sr; if (k > 0) { double adv = b.ct - bl[k - 1].ct, want = (b.pos - bl[k - 1].pos) / (double)sr; if (adv < want * .5 || adv > want * 1.5) b.ok = false; } }
        // relógio: desvio entre o tempo do vídeo e a contagem de amostras, pelo percentil 20 em volta (o atraso da chamada só soma)
        double[] dh = new double[nb]; bool[] val = new bool[nb]; List<double> w = new List<double>(); int W = (int)Math.Round(1.5 / per); int troca = 0;
        for (int k = 0; k < nb; k++)
        {
            w.Clear(); for (int j = Math.Max(0, k - W); j <= Math.Min(nb - 1, k + W); j++) if (bl[j].ok) w.Add(bl[j].d); if (w.Count < W / 2 || !bl[k].ok) continue; w.Sort();
            double p20 = w[w.Count / 5], p80 = w[w.Count * 4 / 5]; if (p80 - p20 > .03) { troca++; continue; } dh[k] = p20; val[k] = true;
        }
        // quadros
        List<double> ft = new List<double>(); List<int> fk = new List<int>(), fh = new List<int>(); int hops = BL / H;
        for (int k = 0; k < nb; k++) if (val[k]) for (int h = 0; h < hops; h++) { ft.Add((bl[k].pos + (h + 1) * H - N / 2) / (double)sr + dh[k]); fk.Add(k); fh.Add(h); }
        int nf = ft.Count; if (nf < 200) throw new Exception("poucos quadros validos: " + nf);
        // referência por faixa: percentil 95 da amplitude
        double[] aref = new double[NB]; { List<float> v = new List<float>(); for (int b = 0; b < NB; b++) { v.Clear(); for (int i = 0; i < nf; i += 7) v.Add(bl[fk[i]].b[fh[i] * NB + b]); v.Sort(); aref[b] = Amp(v[(int)(v.Count * .95)]); } }
        float[][] c = new float[nf][]; for (int i = 0; i < nf; i++) { float[] x = new float[NB]; byte[] q = bl[fk[i]].b; int o = fh[i] * NB; for (int b = 0; b < NB; b++) x[b] = (float)Math.Log(1 + 30 * Amp(q[o + b]) / aref[b]); c[i] = x; }
        // fluxo: quanto cada faixa subiu em relação a dois quadros antes
        double hop = (double)H / sr; double[] fa = new double[nf], fl = new double[nf], fm = new double[nf], fhh = new double[nf], ftn = new double[nf], dd = new double[NB], ds = new double[NB];
        for (int i = 2; i < nf; i++)
        {
            if (ft[i] - ft[i - 2] > hop * 2.6 || ft[i] < ft[i - 2]) continue; double a = 0, lo = 0, mi = 0, hi = 0;
            for (int b = 0; b < NB; b++) { double d = Math.Max(0, c[i][b] - c[i - 2][b]); dd[b] = ds[b] = d; double fc = 50 * Math.Pow(240, (b + .5) / NB); a += d; if (fc < 220) lo += d; else if (fc < 1400) mi += d; else hi += d; }
            // parte "com altura": o que sobe só em algumas faixas. Golpe de bateria sobe em todas e sai na mediana.
            Array.Sort(ds); double md = ds[NB / 2], tn = 0; for (int b = 4; b < NB; b++) tn += Math.Max(0, dd[b] - 1.5 * md);
            fa[i] = a; fl[i] = lo; fm[i] = mi; fhh[i] = hi; ftn[i] = tn;
        }
        double tmax = 0; foreach (double t in ft) if (t > tmax) tmax = t; if (durV <= 0) durV = tmax; int n = (int)(tmax / DT) + 2; t0V = ft[0]; t1V = tmax;
        // volume bruto (potência) dos graves e de tudo, para achar entradas e paradas da banda
        { double[] pl = new double[nf], pa = new double[nf], ph = new double[nf]; for (int i = 0; i < nf; i++) { byte[] q = bl[fk[i]].b; int o = fh[i] * NB; double lo = 0, al = 0, hi = 0; for (int b = 0; b < NB; b++) { double x = Amp(q[o + b]); x *= x; al += x; double fc = 50 * Math.Pow(240, (b + .5) / NB); if (fc < 220) lo += x; if (fc > 5000) hi += x; } pl[i] = lo; pa[i] = al; ph[i] = hi; } nivL = Bruto(ft, pl, n, hop); nivA = Bruto(ft, pa, n, hop); nivH = Bruto(ft, ph, n, hop); }
        envA = Grade(ft, fa, n, hop); envL = Grade(ft, fl, n, hop); envM = Grade(ft, fm, n, hop); envH = Grade(ft, fhh, n, hop); envT = Grade(ft, ftn, n, hop);
        int usados = 0; foreach (bool v in val) if (v) usados++;
        Console.WriteLine(string.Format(I, "medida: {0} Hz, {1} blocos ({2} validos), video ouvido de {3:F1} a {4:F1} s, duracao {5:F1} s, trocas de relogio {6}", sr, nb, usados, ft[0], tmax, durV, troca));
        // espalhamento do relógio: quanto as leituras de tempo do vídeo tremem em volta da reta
        { List<double> e = new List<double>(); for (int k = 0; k < nb; k++) if (val[k]) e.Add(bl[k].d - dh[k]); e.Sort(); Console.WriteLine(string.Format(I, "relogio: leitura acima do piso mediana {0:F1} ms, p90 {1:F1} ms", e[e.Count / 2] * 1000, e[(int)(e.Count * .9)] * 1000)); }
    }
    static double Amp(float q) { return Math.Pow(10, (q * 110.0 / 255 - 50) / 20); }
    /// leva a curva dos quadros para a grade regular, tira a média em volta, corta o negativo, iguala o volume e alisa
    static double[] Grade(List<double> ft, double[] f, int n, double hop)
    {
        double[] g = new double[n]; int j = 0, nf = ft.Count;
        for (int i = 0; i < n; i++) { double t = i * DT; while (j + 1 < nf && ft[j + 1] <= t) j++; if (j + 1 >= nf || ft[j] > t) continue; double a = ft[j], b = ft[j + 1]; if (b - a > hop * 1.6 || b <= a) continue; double u = (t - a) / (b - a); g[i] = f[j] * (1 - u) + f[j + 1] * u; }
        double[] m = Media(g, (int)(.15 / DT)); for (int i = 0; i < n; i++) g[i] = Math.Max(0, g[i] - m[i]);
        double[] v = Media(g, (int)(4 / DT)); double tot = 0; foreach (double x in g) tot += x; tot /= n; if (tot <= 0) return g; for (int i = 0; i < n; i++) g[i] = g[i] / (v[i] + .25 * tot);
        double[] o = new double[n]; int R = 7; double[] ker = new double[2 * R + 1]; double ks = 0; for (int k = -R; k <= R; k++) { ker[k + R] = Math.Exp(-.5 * Math.Pow(k * DT / .012, 2)); ks += ker[k + R]; }
        for (int i = 0; i < n; i++) { double s = 0; for (int k = -R; k <= R; k++) { int q = i + k; if (q >= 0 && q < n) s += g[q] * ker[k + R]; } o[i] = s / ks; }
        return o;
    }
    public static double[] nivL, nivA, nivH; static double sgIni = double.NaN;
    static double[] Bruto(List<double> ft, double[] f, int n, double hop)
    {
        double[] g = new double[n]; int j = 0, nf = ft.Count;
        for (int i = 0; i < n; i++) { double t = i * DT; while (j + 1 < nf && ft[j + 1] <= t) j++; if (j + 1 >= nf || ft[j] > t) { g[i] = double.NaN; continue; } double a = ft[j], b = ft[j + 1]; if (b - a > hop * 1.6 || b <= a) { g[i] = double.NaN; continue; } double u = (t - a) / (b - a); g[i] = f[j] * (1 - u) + f[j + 1] * u; }
        return g;
    }
    static double Db(double[] g, double a, double b) { int i0 = Math.Max(0, (int)(a / DT)), i1 = Math.Min(g.Length, (int)(b / DT)); double s = 0; int k = 0; for (int i = i0; i < i1; i++) if (!double.IsNaN(g[i])) { s += g[i]; k++; } return k == 0 ? -99 : 10 * Math.Log10(s / k + 1e-12); }
    static double[] Media(double[] g, int r) { int n = g.Length; double[] p = new double[n + 1], o = new double[n]; for (int i = 0; i < n; i++) p[i + 1] = p[i] + g[i]; for (int i = 0; i < n; i++) { int a = Math.Max(0, i - r), b = Math.Min(n, i + r + 1); o[i] = (p[b] - p[a]) / (b - a); } return o; }
    public static double Em(double[] e, double t) { double x = t / DT; int i = (int)Math.Floor(x); if (i < 0 || i + 1 >= e.Length) return 0; double u = x - i; return e[i] * (1 - u) + e[i + 1] * u; }

    // ---------- mapa e alinhamento ----------
    static List<double> notas = new List<double>(), batidas = new List<double>(); static double fim; static List<double[]> pts = new List<double[]>();
    static void LeMapa(string f) { foreach (string l in File.ReadLines(f)) { string[] a = l.Split(' '); if (a[0] == "nota") { double t = double.Parse(a[1], I); if (notas.Count == 0 || t - notas[notas.Count - 1] > .001) notas.Add(t); } else if (a[0] == "batida") batidas.Add(double.Parse(a[1], I)); else if (a[0] == "fim") fim = double.Parse(a[1], I); } }
    static void LeAlin(string f) { foreach (string l in File.ReadLines(f)) { string[] a = l.Split(' '); if (a[0] == "ponto") pts.Add(new[] { double.Parse(a[1], I), double.Parse(a[2], I) }); } pts.Sort((x, y) => x[0].CompareTo(y[0])); }
    static double Map(double s) { int n = pts.Count; if (n == 0) return double.NaN; if (n == 1 || s <= pts[0][0]) return pts[0][1] + (s - pts[0][0]); int i = 1; while (i < n - 1 && s > pts[i][0]) i++; double[] a = pts[i - 1], b = pts[i]; double sl = (b[1] - a[1]) / (b[0] - a[0]); if (s > b[0]) sl = 1; return b[1] + (s - b[0]) * sl; }

    // ---------- casamento ----------
    /// soma da curva nos instantes previstos, menos o que daria ao acaso
    static double Nota(double[] env, List<double> on, int a, int b, double d, double media) { double s = 0; for (int j = a; j < b; j++) s += Em(env, on[j] + d) - media; return s; }
    static double MediaDe(double[] env, double a, double b) { int i0 = Math.Max(0, (int)(a / DT)), i1 = Math.Min(env.Length, (int)(b / DT)); if (i1 <= i0) return 0; double s = 0; for (int i = i0; i < i1; i++) s += env[i]; return s / (i1 - i0); }

    static int Main(string[] a)
    {
        string med = null, mapa = null, alin = null, saida = null, saidaN = null; double de = double.NaN, faixa = 1.5, jan = 10, passo = 2, dmin = -5, dmax = 40; string curva = "A"; bool bat = false, curto = false;
        double nvA = double.NaN, nvB = 0, nvP = .25, grade = 0, pkA = double.NaN, pkB = 0, pkMin = .5, sgA = double.NaN, sgB = 0, sgD0 = 0, sgD1 = 0, sgW = 6, parD = double.NaN, parJ = 12; int parN = 1;
        for (int i = 0; i < a.Length; i++)
        {
            if (a[i] == "--nivel") { nvA = double.Parse(a[++i], I); nvB = double.Parse(a[++i], I); nvP = double.Parse(a[++i], I); }
            else if (a[i] == "--grade") grade = double.Parse(a[++i], I);
            else if (a[i] == "--segue") { sgA = double.Parse(a[++i], I); sgB = double.Parse(a[++i], I); sgD0 = double.Parse(a[++i], I); sgD1 = double.Parse(a[++i], I); }
            else if (a[i] == "--paridade") { parD = double.Parse(a[++i], I); parJ = double.Parse(a[++i], I); parN = int.Parse(a[++i]); }
            else if (a[i] == "--peso") sgW = double.Parse(a[++i], I); else if (a[i] == "--ini") sgIni = double.Parse(a[++i], I);
            else if (a[i] == "--picos") { pkA = double.Parse(a[++i], I); pkB = double.Parse(a[++i], I); pkMin = double.Parse(a[++i], I); }
            else if (a[i] == "--de") de = double.Parse(a[++i], I); else if (a[i] == "--faixa") faixa = double.Parse(a[++i], I); else if (a[i] == "--janela") jan = double.Parse(a[++i], I); else if (a[i] == "--passo") passo = double.Parse(a[++i], I); else if (a[i] == "--pontos") saida = a[++i]; else if (a[i] == "--notas") saidaN = a[++i]; else if (a[i] == "--curva") curva = a[++i]; else if (a[i] == "--batidas") bat = true; else if (a[i] == "--curto") curto = true; else if (a[i] == "--busca") { dmin = double.Parse(a[++i], I); dmax = double.Parse(a[++i], I); }
            else if (med == null) med = a[i]; else if (mapa == null) mapa = a[i]; else alin = a[i];
        }
        if (med != null && !double.IsNaN(nvA))
        {   // volume ao longo do vídeo: tempo | graves dB | tudo dB
            Le(med); Console.WriteLine("volume: video s | graves dB | tudo dB | agudos dB");
            for (double t = nvA; t < nvB; t += nvP) Console.WriteLine(string.Format(I, "{0,7:F2} | {1,6:F1} | {2,6:F1} | {3,6:F1}", t, Db(nivL, t, t + nvP), Db(nivA, t, t + nvP), Db(nivH, t, t + nvP)));
            return 0;
        }
        if (med != null && !double.IsNaN(pkA))
        {   // ataques ouvidos: picos da curva, com a força em cada curva
            Le(med); Console.WriteLine("ataques ouvidos: video s | tudo | com altura | graves | agudos");
            for (int i = (int)(pkA / DT); i < (int)(pkB / DT) && i + 1 < envA.Length; i++) { if (i < 1) continue; bool pa = envA[i] > envA[i - 1] && envA[i] >= envA[i + 1] && envA[i] > pkMin, pt = envT[i] > envT[i - 1] && envT[i] >= envT[i + 1] && envT[i] > pkMin; if (pa || pt) Console.WriteLine(string.Format(I, "{0,8:F3} | {1,5:F2}{2} | {3,5:F2}{4} | {5,5:F2} | {6,5:F2}", i * DT, envA[i], pa ? "*" : " ", envT[i], pt ? "*" : " ", envL[i], envH[i])); }
            return 0;
        }
        if (mapa == null) { Console.WriteLine("uso: ouve medida.txt mapa.guitarra.txt [alinhamento.txt] [--de s] [--faixa s] [--janela s] [--passo s] [--curva A|H|M|L|T] [--batidas] [--grade periodo] [--pontos f] [--notas f] | ouve medida.txt --nivel de ate passo"); return 1; }
        Le(med); LeMapa(mapa); if (alin != null && File.Exists(alin)) LeAlin(alin);
        double[] env = curva == "H" ? envH : curva == "M" ? envM : curva == "L" ? envL : curva == "T" ? envT : envA; List<double> on = bat ? batidas : notas;
        Console.WriteLine(string.Format(I, "mapa: {0} ataques, {1} batidas, fim {2:F1} s; curva {3}; casando {4}", notas.Count, batidas.Count, fim, curva, bat ? "batidas" : "notas"));

        if (!double.IsNaN(parD))
        {   // caixa nos tempos 2 e 4: compara a força dos agudos nas batidas de índice ímpar e par do mapa (o mapa precisa bater em todo tempo, a partir do tempo 1)
            Console.WriteLine("paridade: partitura s | agudos nas batidas pares (tempos 1,3) | impares (2,4) | graves pares | impares");
            for (double c = 0; c < fim; c += parJ / 2)
            {
                double[] sm = new double[4]; int[] k = new int[2]; for (int i = 0; i < batidas.Count; i++) { double t = batidas[i]; if (t < c || t >= c + parJ) continue; int p = (i / parN) & 1; double mh = 0, ml = 0; for (double x = -.03; x <= .0301; x += .005) { mh = Math.Max(mh, Em(envH, t + parD + x)); ml = Math.Max(ml, Em(envL, t + parD + x)); } sm[p] += mh; sm[2 + p] += ml; k[p]++; }
                if (k[0] > 2 && k[1] > 2) Console.WriteLine(string.Format(I, "{0,6:F0} | {1,5:F2} | {2,5:F2} | {3,5:F2} | {4,5:F2}  {5}", c, sm[0] / k[0], sm[1] / k[1], sm[2] / k[0], sm[3] / k[1], sm[1] / k[1] > 1.5 * sm[0] / k[0] ? "caixa nos impares" : sm[0] / k[0] > 1.5 * sm[1] / k[1] ? "CAIXA NOS PARES" : "?"));
            }
            return 0;
        }
        if (!double.IsNaN(sgA)) { Segue(env, on, sgA, sgB, sgD0, sgD1, sgW, saida); return 0; }
        // 1. lugar na música inteira
        double mg = MediaDe(env, 0, 1e9);
        if (double.IsNaN(de))
        {
            List<double[]> sc = new List<double[]>(); for (double d = dmin; d <= dmax; d += DT) sc.Add(new[] { d, Nota(env, on, 0, on.Count, d, mg) });
            List<double[]> pk = new List<double[]>(); for (int i = 1; i + 1 < sc.Count; i++) if (sc[i][1] > sc[i - 1][1] && sc[i][1] >= sc[i + 1][1]) pk.Add(sc[i]); pk.Sort((x, y) => y[1].CompareTo(x[1]));
            double sm = 0, sv = 0; foreach (double[] x in sc) sm += x[1]; sm /= sc.Count; foreach (double[] x in sc) sv += (x[1] - sm) * (x[1] - sm); sv = Math.Sqrt(sv / sc.Count);
            Console.WriteLine("lugar na musica inteira (video = partitura + d), os 6 melhores:"); for (int i = 0; i < 6 && i < pk.Count; i++) Console.WriteLine(string.Format(I, "  d={0,7:F3}  forca={1:F1} desvios", pk[i][0], (pk[i][1] - sm) / sv)); de = pk[0][0];
        }
        else Console.WriteLine(string.Format(I, "lugar dado: d={0:F3}", de));

        // 2. trecho a trecho
        int nd = (int)Math.Round(2 * faixa / DT) + 1; List<double> cw = new List<double>(); List<double[]> z = new List<double[]>(); List<int> cnt = new List<int>();
        double s0 = on[0], s1 = on[on.Count - 1];
        for (double c = s0; c <= s1 + passo; c += passo)
        {
            if (c + de < t0V - jan / 2 || c + de > t1V + jan / 2) continue;      // fora do que foi ouvido
            int ia = 0; while (ia < on.Count && on[ia] < c - jan / 2) ia++; int ib = ia; while (ib < on.Count && on[ib] < c + jan / 2) ib++;
            double[] r = new double[nd]; int k = ib - ia; if (k >= 6) { double ml = MediaDe(env, c - jan / 2 + de - faixa, c + jan / 2 + de + faixa); double m = 0, v = 0; for (int q = 0; q < nd; q++) { r[q] = Nota(env, on, ia, ib, de - faixa + q * DT, ml); m += r[q]; } m /= nd; for (int q = 0; q < nd; q++) v += (r[q] - m) * (r[q] - m); v = Math.Sqrt(v / nd); for (int q = 0; q < nd; q++) r[q] = v > 0 ? (r[q] - m) / v : 0; }
            cw.Add(c); z.Add(r); cnt.Add(k);
        }
        // caminho: prefere mudar pouco de um trecho para o seguinte; salto grande paga caro
        int nw = cw.Count; double[][] best = new double[nw][]; int[][] from = new int[nw][]; best[0] = (double[])z[0].Clone(); from[0] = new int[nd];
        for (int w = 1; w < nw; w++)
        {
            best[w] = new double[nd]; from[w] = new int[nd]; double[] p = best[w - 1]; int gi = 0; for (int q = 1; q < nd; q++) if (p[q] > p[gi]) gi = q;
            for (int q = 0; q < nd; q++)
            {
                double b = p[gi] - (3 + .02 * Math.Abs(q - gi)); int bi = gi;                 // salto
                for (int k = Math.Max(0, q - 8); k <= Math.Min(nd - 1, q + 8); k++) { double x = p[k] - .12 * Math.Abs(q - k); if (x > b) { b = x; bi = k; } }
                best[w][q] = b + z[w][q]; from[w][q] = bi;
            }
        }
        int[] path = new int[nw]; { int gi = 0; for (int q = 1; q < nd; q++) if (best[nw - 1][q] > best[nw - 1][gi]) gi = q; path[nw - 1] = gi; for (int w = nw - 1; w > 0; w--) path[w - 1] = from[w][path[w]]; }

        Console.WriteLine("trecho a trecho: partitura s | notas | d medido | forca | 2o pico (d, forca) | d salvo | salvo - medido ms");
        List<double> difs = new List<double>(); List<double[]> curvaD = new List<double[]>();
        for (int w = 0; w < nw; w++)
        {
            double d = de - faixa + path[w] * DT; double f = z[w][path[w]];
            // parábola em volta do pico, para ir além do passo de 5 ms
            int q = path[w]; if (q > 0 && q + 1 < nd) { double y0 = z[w][q - 1], y1 = z[w][q], y2 = z[w][q + 1], den = y0 - 2 * y1 + y2; if (den < 0) d += .5 * (y0 - y2) / den * DT; }
            int s2 = -1; for (int k = 1; k + 1 < nd; k++) if (Math.Abs(k - q) > 12 && z[w][k] > z[w][k - 1] && z[w][k] >= z[w][k + 1] && (s2 < 0 || z[w][k] > z[w][s2])) s2 = k;
            double ds = pts.Count > 0 ? Map(cw[w]) - cw[w] : double.NaN; string cmp = ""; if (!double.IsNaN(ds)) { cmp = string.Format(I, " | {0,7:F3} | {1,6:F0}", ds, (ds - d) * 1000); if (cnt[w] >= 6 && f > 2.5) difs.Add((ds - d) * 1000); }
            if (grade > 0)
            {   // força em cada casa da grade (de + k*periodo): mostra em qual batida o trecho encaixa melhor
                int kk = (int)Math.Floor(faixa / grade); System.Text.StringBuilder sb = new System.Text.StringBuilder(); int bk = 0; double bz = -99;
                for (int k = -kk; k <= kk; k++) { int c0 = (int)Math.Round((faixa + k * grade) / DT), r = (int)Math.Round(grade / 4 / DT); double mx = -99; for (int j = Math.Max(0, c0 - r); j <= Math.Min(nd - 1, c0 + r); j++) if (z[w][j] > mx) mx = z[w][j]; if (mx > bz) { bz = mx; bk = k; } sb.Append(string.Format(I, "{0,5:F1}", mx)); }
                Console.WriteLine(string.Format(I, "{0,6:F1} | {1,3} |{2} | melhor k={3,2} ({4:F3})", cw[w], cnt[w], sb, bk, de + bk * grade)); continue;
            }
            if (!curto || w % 3 == 0) Console.WriteLine(string.Format(I, "{0,6:F1} | {1,3} | {2,7:F3} | {3,5:F1} | {4,7:F3} {5,5:F1}{6}", cw[w], cnt[w], d, f, s2 >= 0 ? de - faixa + s2 * DT : 0, s2 >= 0 ? z[w][s2] : 0, cmp));
            if (cnt[w] >= 6) curvaD.Add(new[] { cw[w], d, f });
        }
        if (difs.Count > 0) { difs.Sort(); Console.WriteLine(string.Format(I, "salvo - medido: mediana {0:F0} ms, p10 {1:F0}, p90 {2:F0} ({3} trechos firmes)", difs[difs.Count / 2], difs[difs.Count / 10], difs[difs.Count * 9 / 10], difs.Count)); }
        if (saida != null) { List<string> o = new List<string>(); foreach (double[] p in curvaD) o.Add(string.Format(I, "{0:F3} {1:F4} {2:F2}", p[0], p[1], p[2])); File.WriteAllLines(saida, o); }

        // 3. nota a nota: o pico mais perto de cada nota prevista, com o desvio do trecho
        if (saidaN != null)
        {
            List<string> o = new List<string>();
            foreach (double s in notas)
            {
                double d = CurvaEm(curvaD, s); double t = s + d, bv = 0, bt = double.NaN; for (double x = -.09; x <= .09; x += .0025) { double v = Em(envA, t + x); if (v > bv && v >= Em(envA, t + x - .0025) && v >= Em(envA, t + x + .0025)) { bv = v; bt = x; } }
                o.Add(string.Format(I, "{0:F4} {1:F4} {2:F1} {3:F2} {4:F2}", s, t, double.IsNaN(bt) ? 999 : bt * 1000, bv, Em(envA, t)));
            }
            File.WriteAllLines(saidaN, o);
        }
        return 0;
    }
    /// Trecho sem pulso firme: segue nota a nota. Cada nota procura um ataque ouvido; o desvio só muda aos poucos,
    /// e muda mais barato onde a partitura tem pausa (é ali que o músico estica o tempo).
    static void Segue(double[] env, List<double> on, double a, double b, double d0, double d1, double w, string saida)
    {
        List<double> s = on.FindAll(x => x >= a && x <= b); int N = s.Count, D = (int)Math.Round((d1 - d0) / DT) + 1; if (N < 3) { Console.WriteLine("poucas notas no trecho"); return; }
        double[] prev = new double[D], cur = new double[D]; int[][] from = new int[N][]; const double CAP = 5, BASE = 1.0;
        for (int q = 0; q < D; q++) prev[q] = Math.Min(CAP, Em(env, s[0] + d0 + q * DT)) - BASE - (double.IsNaN(sgIni) ? 0 : 2 * Math.Abs(d0 + q * DT - sgIni) / DT); from[0] = new int[D];
        for (int i = 1; i < N; i++)
        {
            double ds = s[i] - s[i - 1], c = w * DT / (ds + .1); int lo = Math.Max(2, (int)(.5 * ds / DT)), hi = Math.Max(2, (int)(1.0 * ds / DT)); from[i] = new int[D];
            for (int q = 0; q < D; q++)
            {
                double bv = double.NegativeInfinity; int bi = q; for (int k = Math.Max(0, q - hi); k <= Math.Min(D - 1, q + lo); k++) { double x = prev[k] - c * Math.Abs(q - k); if (x > bv) { bv = x; bi = k; } }
                cur[q] = bv + Math.Min(CAP, Em(env, s[i] + d0 + q * DT)) - BASE; from[i][q] = bi;
            }
            double[] t = prev; prev = cur; cur = t;
        }
        int[] path = new int[N]; { int g = 0; for (int q = 1; q < D; q++) if (prev[q] > prev[g]) g = q; path[N - 1] = g; for (int i = N - 1; i > 0; i--) path[i - 1] = from[i][path[i]]; }
        int bons = 0, borda = 0; List<string> o = new List<string>(); Console.WriteLine("nota a nota: partitura s | video s | desvio | forca do ataque ouvido");
        for (int i = 0; i < N; i++)
        {
            double d = d0 + path[i] * DT, e = Em(env, s[i] + d); if (e >= 1.5) bons++; if (path[i] < 3 || path[i] > D - 4) borda++;
            string l = string.Format(I, "{0,8:F3} | {1,8:F3} | {2,7:F3} | {3,5:F2}{4}", s[i], s[i] + d, d, e, i > 0 && s[i] - s[i - 1] > .45 ? "   (depois de pausa)" : ""); Console.WriteLine(l); o.Add(string.Format(I, "{0:F4} {1:F4} {2:F2}", s[i], d, e));
        }
        Console.WriteLine(string.Format(I, "notas {0}; caem em ataque ouvido {1} ({2:F0}%); na borda da faixa {3}", N, bons, 100.0 * bons / N, borda));
        if (saida != null) File.WriteAllLines(saida, o);
    }
    static double CurvaEm(List<double[]> c, double s) { if (c.Count == 0) return 0; if (s <= c[0][0]) return c[0][1]; for (int i = 1; i < c.Count; i++) if (s <= c[i][0]) { double u = (s - c[i - 1][0]) / (c[i][0] - c[i - 1][0]); return c[i - 1][1] * (1 - u) + c[i][1] * u; } return c[c.Count - 1][1]; }
}
