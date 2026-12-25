// Notas e notas longas na partida.
using System;
using System.Collections.Generic;

static partial class Game
{
    // nota longa solta antes do fim: qual foi, onde parou e quando
    static readonly int[] ntAntes = { -1, -1, -1, -1, -1 }, ntSolta = { -1, -1, -1, -1, -1 }; static readonly double[] ntPar = new double[5], ntHora = new double[5];
    static readonly Col ntFrio = new Col(.36f, .33f, .33f), ntPreto = new Col(0, 0, 0);

    static void DrawNotas(double t)
    {
        for (int l = 0; l < 5; l++)
        {
            int h = hold[l], p = ntAntes[l]; if (h == p) continue;
            if (p >= 0 && p < N.Length && st[p] == 1 && t < N[p].t + N[p].dur - .03) { ntSolta[l] = p; ntPar[l] = t; ntHora[l] = T; }
            ntAntes[l] = h;
        }
        int i0 = first; while (i0 > 0 && N[i0 - 1].t > t - 4.5) i0--; int i1 = i0; while (!retap && i1 < N.Length && N[i1].t < t + approach) i1++;
        float pulse = .5f + .5f * (float)Math.Sin(T * 7);
        // notas longas
        for (int i = i1 - 1; i >= i0; i--)
        {
            if (N[i].dur <= 0) continue; int l = N[i].lane; bool act = hold[l] == i; double e = N[i].t + N[i].dur; if (e < t - .4) continue;
            if (act) { Longa(l, t, t, e, 1, 1); continue; }
            if (st[i] == 1) { float q = (float)(T - ntHora[l]) / .7f; if (ntSolta[l] == i && q >= 0 && q < 1) Longa(l, t, ntPar[l], e, 3, 1 - q); continue; }
            Longa(l, t, N[i].t, e, st[i] == 2 ? 2 : 0, 1);
        }
        // no chão, antes de qualquer nota: sombra, luz na pista e ligação dos acordes
        for (int i = i1 - 1; i >= i0; i--)
        {
            if (st[i] != 0) continue; float z = ZT(N[i].t - t); if (z <= ZN) continue; int l = N[i].lane; float x = LX(l, z), y = ZY(z), w = LW / z, f = Fade(z); bool s = Frase(i);
            G.Spr(ref G.glow, x, y + w * .15f, w * 1.75f, w * .95f, G.C(ntPreto, .85f * f));
            G.Spr(ref G.glow, x, y + w * .10f, w * 1.9f, w * 1.05f, G.C(s || sp ? cSp : G.lane[l], (s ? .42f + .22f * pulse : .30f) * f, 1));
            if (i > i0 && st[i - 1] == 0 && N[i].t - N[i - 1].t < .004 && N[i - 1].lane != l)
            {
                int m = N[i - 1].lane; float x2 = LX(m, z); y -= w * .02f;
                Elo(x, x2, y, w * .115f, G.C(ntPreto, .8f * f), G.C(ntPreto, .8f * f));
                Elo(x, x2, y, w * .060f, G.C(Col.Mix(s || sp ? cSp : G.lane[l], cW, .45f), .85f * f), G.C(Col.Mix(s || sp ? cSp : G.lane[m], cW, .45f), .85f * f));
            }
        }
        // notas
        for (int i = i1 - 1; i >= i0; i--)
        {
            if (st[i] == 1) continue; float z = ZT(N[i].t - t); if (z <= ZN) continue; int l = N[i].lane; float f = Fade(z), w = LW * 1.02f / z, h = w * .5625f, x = LX(l, z), y = ZY(z) - 4 / z;
            if (st[i] == 2) { G.Spr(ref G.notaFria, x, y, w, h, G.C(Col.Mix(cW, G.lane[l], .25f), .85f * f)); continue; }
            bool s = Frase(i);
            if (s) G.Spr(ref G.notaCoroa, x, y - w * .32f, w * .86f, w * (.30f + .03f * pulse), G.C(new Col(1, 1, 1), f));
            G.Spr(ref G.gem[l], x, y, w, h, G.C(new Col(1, 1, 1), f));
            if (s || sp) G.Spr(ref G.notaGelo, x, y, w, h, G.C(new Col(1, 1, 1), f));
            if (s)
            {   // um brilho dá a volta no aro
                double a = T * 3.2 + i * .9; float gx = x + (float)Math.Cos(a) * w * .40f, gy = y - w * .045f + (float)Math.Sin(a) * w * .190f; G.Spr(ref G.spark, gx, gy, w * .20f, w * .15f, G.C(cW, .9f * f, 1));
            }
            if (z < 1) G.Spr(ref G.notaFria, x, y, w, h, G.C(new Col(1, 1, 1), Math.Min(.65f, (1 - z) * 5)));   // passou da linha: vai esfriando
        }
    }
    static bool Frase(int i) { int p = N[i].phrase; return p >= 0 && !broken[p]; }
    /// barra horizontal de bordas suaves, com uma cor em cada ponta
    static void Elo(float x0, float x1, float y, float h, uint c0, uint c1) { G.Quad(ref G.lineR, x0, y - h, x0, y + h, x1, y + h, x1, y - h, c0, c0, c1, c1); }

    static void Faixa(float xa, float ya, float xb, float yb, float wa, float wb, uint ca, uint cb) { G.Quad(ref G.notaLuz, xa - wa, ya, xa + wa, ya, xb + wb, yb, xb - wb, yb, ca, ca, cb, cb); }

    /// Corpo da nota longa. modo: 0 chegando, 1 segurando, 2 perdida, 3 solta antes do fim. k: quanto ainda aparece.
    static void Longa(int l, double t, double ini, double fim, int modo, float k)
    {
        float z0 = modo == 1 ? 1 : ZT(ini - t), zf = ZT(fim - t), z1 = Math.Min(5.2f, zf); if (z1 <= z0) return;
        bool viva = modo < 2; Col c = sp && viva ? Col.Mix(G.lane[l], cSp, .22f) : G.lane[l]; float larg = 19, al = 1;
        if (modo == 1) { larg = 23 + 1.5f * (float)Math.Sin(T * 21); al = 1; } else if (modo == 2) { c = Col.Mix(ntFrio, c, .10f); larg = 12; al = .60f; } else if (modo == 3) { c = Col.Mix(ntFrio, c, .55f * k); larg = 9 + 8 * k; al = .75f * k; }
        // trechos curtos em z: a textura acompanha a perspectiva
        for (float z = z0; z < z1;)
        {
            float q = z * 1.4f; if (z < 4.4f && q > 4.4f) q = 4.4f; if (q > z1 || z1 - q < .05f) q = z1;
            float xa = LX(l, q), xb = LX(l, z), ya = ZY(q), yb = ZY(z), wa = larg / q, wb = larg / z, fa = al * Fade(q), fb = al * Fade(z);
            if (modo == 1) { uint ga = G.C(c, .56f * fa / (.4f + .6f * q), 1), gb = G.C(c, .56f * fb / (.4f + .6f * z), 1); Faixa(xa, ya, xb, yb, wa * 2.5f, wb * 2.5f, ga, gb); }
            uint ca = G.C(c, fa), cb = G.C(c, fb); G.Quad(ref G.notaFita, xa - wa, ya, xa + wa, ya, xb + wb, yb, xb - wb, yb, ca, ca, cb, cb);
            if (modo == 1) { Col n = Col.Mix(c, cW, .65f); Faixa(xa, ya, xb, yb, wa * .62f, wb * .62f, G.C(n, .88f * fa, 1), G.C(n, .88f * fb, 1)); }
            z = q;
        }
        if (viva)
        {   // marcas: paradas no corpo enquanto chega, correndo para a linha enquanto segura
            double passo = approach * .036, d = modo == 1 ? passo * (1 - (T * 5 - Math.Floor(T * 5))) : passo * .5 + (ini - t); int g = 0;
            if (modo == 0) d += passo; if (d < 0) d += passo * Math.Ceiling(-d / passo);
            for (; g < 16 && d < fim - t - passo * .3; g++, d += passo)
            {
                float z = ZT(d); if (z > 3.4f) break; float a = Math.Min(1, (3.4f - z) / 1.2f), w = larg * 1.5f / z;
                G.Spr(ref G.notaSeta, LX(l, z), ZY(z), w, w * .85f, modo == 1 ? G.C(new Col(1, 1, 1), .9f * a) : G.C(Col.Mix(c, cW, .45f), .80f * a));
            }
        }
        if (zf < 5.2f && zf > ZN)
        {   // ponta final
            float f = Fade(zf) * k, w = (modo == 1 ? 80 : modo == 0 ? 68 : 44) / zf, x = LX(l, zf), y = ZY(zf);
            if (viva) G.Spr(ref G.glow, x, y, w * 1.9f, w * 1.1f, G.C(c, (modo == 1 ? .8f : .35f) * f, 1));
            G.Spr(ref G.notaPonta, x, y, w, w * .25f, G.C(viva ? Col.Mix(c, cW, .45f) : c, f));
        }
    }
}
