// Mapas para vídeos do YouTube: "rápido" (pela batida que o jogador marca) e "gravado" (notas tocadas por ele).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

struct Seg { public double from, t0, per; }          // a partir de "from", batidas em t0 + k*per

class Fit { public double t0, per, sd, slopeSd, kMean; public int n; public double DriftAt(double t) { return 2 * slopeSd * Math.Abs((t - t0) / per - kMean); } }

partial class YtMap
{
    static readonly CultureInfo I = CultureInfo.InvariantCulture;
    public bool quick; public double dur; public float shift; public List<Seg> segs = new List<Seg>(); public List<double> taps = new List<double>(); public List<Note> raw = new List<Note>();
    public Chart[] charts;

    // ---------- arquivos ----------
    public static YtMap Load(string file, bool quick, string id)
    {
        if (!File.Exists(file)) return null; YtMap m = new YtMap(); m.quick = quick;
        foreach (string l in File.ReadAllLines(file))
        {
            string[] a = l.Split(' '); if (a[0] == "duracao") m.dur = double.Parse(a[1], I); else if (a[0] == "ajuste") m.shift = float.Parse(a[1], I);
            else if (a[0] == "trecho") m.segs.Add(new Seg { from = double.Parse(a[1], I), t0 = double.Parse(a[2], I), per = double.Parse(a[3], I) });
            else if (a[0] == "batida") m.taps.Add(double.Parse(a[1], I));
            else if (a[0] == "nota") m.raw.Add(new Note { t = double.Parse(a[1], I), dur = float.Parse(a[2], I), lane = int.Parse(a[3], I), phrase = -1 });
        }
        if (quick ? m.segs.Count == 0 : m.raw.Count == 0) return null; m.Build(id); return m;
    }
    public string Text()
    {
        List<string> o = new List<string>(); o.Add("BRASA mapa " + (quick ? "rapido" : "gravado")); o.Add("duracao " + dur.ToString("F3", I)); o.Add("ajuste " + shift.ToString("F1", I));
        foreach (Seg s in segs) o.Add("trecho " + s.from.ToString("F4", I) + " " + s.t0.ToString("F5", I) + " " + s.per.ToString("F7", I));
        foreach (double t in taps) o.Add("batida " + t.ToString("F4", I)); foreach (Note n in raw) o.Add("nota " + n.t.ToString("F4", I) + " " + n.dur.ToString("F3", I) + " " + n.lane);
        return string.Join("\n", o.ToArray()) + "\n";
    }
    public void Build(string id) { charts = quick ? Quick(id) : Reduce(); }

    // ---------- andamento ----------
    /// reta tempo = t0 + k*per por mínimos quadrados, tolerando batidas puladas e toques muito fora
    public static Fit FitTaps(List<double> tp, double p0)
    {
        if (tp.Count < 4) return null; List<double> t = new List<double>(tp); t.Sort(); double per = p0;
        if (per <= 0) { List<double> d = new List<double>(); for (int i = 1; i < t.Count; i++) d.Add(t[i] - t[i - 1]); d.Sort(); per = d[d.Count / 2]; }
        if (per < .22 || per > 2) return null;
        double[] k = new double[t.Count]; for (int i = 1; i < t.Count; i++) k[i] = k[i - 1] + Math.Max(0, Math.Round((t[i] - t[i - 1]) / per));
        bool[] use = new bool[t.Count]; for (int i = 0; i < use.Length; i++) use[i] = i == 0 || k[i] != k[i - 1];
        double a = t[0], b = per; Fit f = new Fit();
        for (int it = 0; it < 4; it++)
        {
            double n = 0, sk = 0, st = 0; for (int i = 0; i < k.Length; i++) if (use[i]) { n++; sk += k[i]; st += t[i]; }
            if (n < 4) return null; double mk = sk / n, mt = st / n, sxx = 0, sxy = 0; for (int i = 0; i < k.Length; i++) if (use[i]) { sxx += (k[i] - mk) * (k[i] - mk); sxy += (k[i] - mk) * (t[i] - mt); }
            b = sxy / sxx; a = mt - b * mk; double ss = 0; for (int i = 0; i < k.Length; i++) if (use[i]) { double e = t[i] - a - b * k[i]; ss += e * e; }
            double sd = Math.Sqrt(ss / Math.Max(1, n - 2)); f.t0 = a; f.per = b; f.sd = sd; f.slopeSd = sd / Math.Sqrt(sxx); f.kMean = mk; f.n = (int)n;
            bool ch = false; double lim = Math.Max(.03, Math.Min(.2 * b, 2.8 * sd)); for (int i = 0; i < k.Length; i++) if (use[i] && Math.Abs(t[i] - a - b * k[i]) > lim) { use[i] = false; ch = true; } if (!ch) break;
        }
        return f;
    }
    /// Novas batidas no meio da música. Se combinam com o andamento antigo, a distância entre os dois grupos torna o andamento muito mais preciso.
    public bool Retap(List<double> novo, double cut)
    {
        Seg old = segs[segs.Count - 1]; Fit f = FitTaps(novo, 0); if (f == null) return false; double ratio = f.per / old.per;
        if (Math.Abs(ratio - 1) < .03 && taps.Count >= 4)
        {
            double mid = novo[novo.Count / 2], ph = (f.t0 + Math.Round((mid - f.t0) / f.per) * f.per - old.t0) / old.per, r = ph - Math.Round(ph);
            if (Math.Abs(r) < .35)
            {
                // índice de cada batida pela grade antiga, corrigida pelo desvio observado
                double kEnd = Math.Round(ph), slope = kEnd > 0 ? r * old.per / kEnd : 0; double p2 = old.per + slope; double sk = 0, st = 0, sxx = 0, sxy = 0; int n = 0; List<double> K = new List<double>(), TT = new List<double>();
                foreach (List<double> g in new[] { taps, novo }) foreach (double t in g) { double k = Math.Round((t - old.t0) / p2), e = t - old.t0 - k * p2; if (Math.Abs(e) < .2 * p2) { K.Add(k); TT.Add(t); sk += k; st += t; n++; } }
                if (n >= 8) { double mk = sk / n, mt = st / n; for (int i = 0; i < n; i++) { sxx += (K[i] - mk) * (K[i] - mk); sxy += (K[i] - mk) * (TT[i] - mt); } double b = sxy / sxx; taps.AddRange(novo); segs.Add(new Seg { from = cut, t0 = mt - b * mk, per = b }); return true; }
            }
        }
        taps = new List<double>(novo); segs.Add(new Seg { from = cut, t0 = f.t0, per = f.per }); return true;
    }

    // ---------- mapa rápido ----------
    static readonly double[] gapMin = { .42, .26, .16, .095 }; static readonly int[] nl = { 3, 4, 5, 5 };
    static int Hash(string s) { int h = 17; foreach (char c in s) h = unchecked(h * 31 + c); return h & 0x7FFFFFFF; }
    Chart[] Quick(string id)
    {
        Chart[] cs = new Chart[4]; double end = (dur > 0 ? dur : 240) - 2.5; List<double> beats = new List<double>();
        for (int s = 0; s < segs.Count; s++) { Seg g = segs[s]; double to = s + 1 < segs.Count ? segs[s + 1].from : end + 2; for (int k = (int)Math.Ceiling((g.from - g.t0) / g.per - 1e-6); g.t0 + k * g.per < to; k++) { double t = g.t0 + k * g.per; if (t >= 0 && (beats.Count == 0 || t - beats[beats.Count - 1] > g.per * .5)) beats.Add(t); } }
        for (int d = 0; d < 4; d++)
        {
            // espaço entre notas: a divisão da batida mais perto da densidade da dificuldade
            double per = segs[0].per; int sub = 0; double best = 1e9; for (int j = -2; j <= 3; j++) { double sp = per * Math.Pow(2, -j); if (sp < gapMin[d]) continue; double e = Math.Abs(Math.Log(sp * Gen.density[d] * .92)); if (e < best) { best = e; sub = j; } }
            int perBeat = sub > 0 ? 1 << sub : 1, every = sub < 0 ? 1 << -sub : 1; bool extra = per / perBeat / 2 >= gapMin[d] * 1.05 && d >= 2;
            // motivos de 8 batidas, repetidos em frases A A B A e renovados a cada 64 batidas
            List<Note> o = new List<Note>(); int slots = 8 * perBeat * 2; int[] lane = new int[slots]; int[] kind = new int[slots]; int curKey = -1; int[] cnt = new int[1];
            for (int bi = 0; bi + 1 < beats.Count; bi++)
            {
                if (beats[bi] > end) break; int phrase = bi / 8, block = bi / 64, part = phrase % 4 == 2 ? 1 : 0, key = block * 2 + part;
                if (key != curKey)
                {
                    curKey = key; Random r = new Random(Hash(id) ^ (key * 7919 + d * 104729)); int ln = r.Next(nl[d]), dir = r.Next(2) * 2 - 1;
                    for (int s = 0; s < slots; s++)
                    {
                        bool half = s % 2 == 1; int q = s / 2, b = q / perBeat; bool on = !half && (every == 1 || (q % perBeat == 0 && b % every == 0)); bool strong = q % (perBeat * 2) == 0 && !half;
                        kind[s] = 0; if (half) { if (extra && r.NextDouble() < (d == 3 ? .14 : .07)) kind[s] = 1; } else if (on && (strong || r.NextDouble() < .84)) kind[s] = 1;
                        if (kind[s] == 0) continue; double u = r.NextDouble(); if (u < .16) { } else { if (u > .78) dir = -dir; if (ln + dir < 0 || ln + dir >= nl[d]) dir = -dir; ln += dir; if (u > .93 && ln + dir >= 0 && ln + dir < nl[d]) ln += dir; }
                        lane[s] = ln; if (strong && d > 0 && q % (perBeat * 4) == 0 && r.NextDouble() < .25 + .2 * d) kind[s] = 2;
                    }
                }
                double t0 = beats[bi], len = beats[bi + 1] - t0; int bs = bi % 8;
                for (int s = 0; s < perBeat * 2; s++)
                {
                    int z = bs * perBeat * 2 + s; if (kind[z] == 0) continue; double t = t0 + len * s / (perBeat * 2); if (t > end) break;
                    if (o.Count > 0 && t - o[o.Count - 1].t < gapMin[d] * .98) continue;
                    Note n; n.t = t; n.dur = 0; n.lane = lane[z]; n.phrase = -1; o.Add(n); if (kind[z] == 2) { n.lane = lane[z] >= 2 ? lane[z] - 2 : lane[z] + 2; if (n.lane < nl[d]) o.Add(n); }
                }
            }
            // a última nota antes de um respiro vira nota longa
            for (int i = 0; i < o.Count; i++) { int j = i + 1; while (j < o.Count && o[j].t - o[i].t < .001) j++; double g = (j < o.Count ? o[j].t : o[i].t + 1) - o[i].t; int beat = beats.BinarySearch(o[i].t); if (g >= per * 1.9 && g > .45 && (d > 0 || (i / 3) % 3 == 0)) { Note n = o[i]; n.dur = (float)(g * .72); o[i] = n; } }
            Chart c = new Chart(); c.notes = o.ToArray(); c.beats = beats.ToArray(); c.bpm = 60 / per; c.Finish(); cs[d] = c;
        }
        return cs;
    }

    // ---------- mapa gravado ----------
    public static int snapped;
    /// junta acordes e puxa de leve para o ritmo, só onde ele é estável
    public static List<Note> Clean(List<Note> src)
    {
        List<Note> n = new List<Note>(src); n.Sort((a, b) => a.t.CompareTo(b.t)); snapped = 0; if (n.Count == 0) return n;
        for (int i = 0; i < n.Count;) { int j = i + 1; double s = n[i].t; while (j < n.Count && n[j].t - n[i].t < .04) s += n[j++].t; s /= j - i; for (int k = i; k < j; k++) { Note q = n[k]; q.dur = q.dur > 0 ? (float)Math.Max(.2, q.dur + q.t - s) : 0; q.t = s; n[k] = q; } i = j; }
        for (int i = n.Count - 1; i > 0; i--) for (int j = i - 1; j >= 0 && n[i].t - n[j].t < .06; j--) if (n[j].lane == n[i].lane) { n.RemoveAt(i); break; }
        List<double> on = new List<double>(); foreach (Note q in n) if (on.Count == 0 || q.t - on[on.Count - 1] > .001) on.Add(q.t);
        double[] nt = on.ToArray();
        for (int w = 0; w < on.Count; w += 8)
        {
            int a = Math.Max(0, w - 12), b = Math.Min(on.Count, w + 20); if (b - a < 16) continue; double c = on[(a + b) / 2], span = on[b - 1] - on[a]; double bs = 0, bg = 0, bph = 0;
            for (double g = .10; g < .30; g += g * g / Math.Max(4, span) / 5)
            {
                double x = 0, y = 0; for (int i = a; i < b; i++) { double p = (on[i] - c) / g * 2 * Math.PI; x += Math.Cos(p); y += Math.Sin(p); }
                double r = Math.Sqrt(x * x + y * y) / (b - a) + .10 * (g - .10) / .20; if (r > bs) { bs = r; bg = g; bph = Math.Atan2(y, x) / (2 * Math.PI) * g; }
            }
            if (bs < .72) continue; for (int i = w; i < Math.Min(on.Count, w + 8); i++) { double e = on[i] - c - bph; e -= Math.Round(e / bg) * bg; if (Math.Abs(e) < .055) { nt[i] = on[i] - e * .7; snapped++; } }
        }
        for (int i = 0, k = 0; i < n.Count; i++) { while (k + 1 < on.Count && on[k + 1] <= n[i].t + .0005) k++; Note q = n[i]; q.t = nt[k]; n[i] = q; }
        return n;
    }
    Chart[] Reduce()
    {
        Chart[] cs = new Chart[4]; double span = Math.Max(1, raw[raw.Count - 1].t - raw[0].t);
        for (int d = 0; d < 4; d++)
        {
            List<int> on = new List<int>(); for (int i = 0; i < raw.Count; i++) if (i == 0 || raw[i].t - raw[i - 1].t > .001) on.Add(i);
            bool[] keep = new bool[on.Count]; if (d == 3) for (int i = 0; i < keep.Length; i++) keep[i] = true;
            else
            {
                double[] w = new double[on.Count]; int[] ord = new int[on.Count];
                for (int i = 0; i < on.Count; i++) { ord[i] = i; int e = i + 1 < on.Count ? on[i + 1] : raw.Count; double g = i > 0 ? raw[on[i]].t - raw[on[i - 1]].t : 2; w[i] = Math.Min(1, g) + (e - on[i] > 1 ? .6 : 0) + Math.Min(1, raw[on[i]].dur) * .8 + (i % 2 == 0 ? .05 : 0); }
                Array.Sort(ord, (x, y) => w[x] != w[y] ? w[y].CompareTo(w[x]) : x.CompareTo(y)); int want = (int)Math.Ceiling(Gen.density[d] * span), got = 0;
                foreach (int i in ord)
                {
                    if (got >= want) break; double t = raw[on[i]].t; bool ok = true; for (int j = i - 1; j >= 0 && t - raw[on[j]].t < gapMin[d]; j--) if (keep[j]) ok = false; for (int j = i + 1; j < on.Count && raw[on[j]].t - t < gapMin[d]; j++) if (keep[j]) ok = false;
                    if (ok) { keep[i] = true; got++; }
                }
            }
            List<Note> o = new List<Note>();
            for (int i = 0; i < on.Count; i++)
            {
                if (!keep[i]) continue; int e = i + 1 < on.Count ? on[i + 1] : raw.Count, used = 0, c = 0, max = d == 0 ? 1 : d == 3 ? 5 : 2;
                for (int k = on[i]; k < e && c < max; k++) { Note n = raw[k]; if (d < 2) n.lane = (int)Math.Round(n.lane * (nl[d] - 1) / 4.0); if ((used & 1 << n.lane) != 0) continue; used |= 1 << n.lane; n.phrase = -1; o.Add(n); c++; }
            }
            Chart ch = new Chart(); ch.notes = o.ToArray(); ch.beats = new double[0]; ch.Finish(); cs[d] = ch;
        }
        return cs;
    }
}
