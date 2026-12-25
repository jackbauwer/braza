// Pista, receptores e brasas do cenário.
using System;
using System.Collections.Generic;

static partial class Game
{
    // estado suavizado: calor do multiplicador (0 a 1), especial (0 a 1), erro e onda de luz que sobe pelos trilhos
    static float piCalor, piSp, piErro, piOnda = 9, piOndaF; static readonly float[] piErroL = new float[5];
    static readonly float[] piZ = { 5.2f, 4.4f, 3.6f, 2.9f, 2.3f, 1.8f, 1.4f, 1.1f, .81f };
    static readonly Col piFrio = new Col(.50f, .13f, .045f), piMorno = new Col(1, .34f, .08f), piBranco = new Col(1, .82f, .50f), piFerro = new Col(.50f, .47f, .47f), piGelo = new Col(.27f, .47f, .60f);

    static float PiTopo(float z) { float f = (5.2f - z) / 1.5f; return f <= 0 ? 0 : f >= 1 ? 1 : f * f * (3 - 2 * f); }
    static float PiLuz(float z)
    {
        float b = .62f + .38f * piCalor; if (efeitos > 0) b *= .90f + .10f * (float)Math.Sin(z * 4.1f + T * 2.3) * (float)Math.Sin(z * 1.7f - T * 1.1);
        float d = (z - piOnda) / (.22f + .10f * z); d = 1 - d * d; if (d > 0) b += d * piOndaF; return b * (1 - .55f * piErro);
    }
    static Col PiTinta(float luz, float e) { Col c = Col.Mix(piFerro, piGelo, piSp * .85f); c = Col.Mix(c, new Col(.62f, .16f, .13f), e * .75f); luz *= 1 - .42f * piErro; return new Col(c.r * luz, c.g * luz, c.b * luz); }

    static void DrawBoard(double t, double[] bt)
    {
        cx = TrackX(); hitY = G.VH - 155; float hw = LW * 2.5f;
        Col quente = piCalor < .5f ? Col.Mix(piFrio, piMorno, piCalor * 2) : Col.Mix(piMorno, piBranco, piCalor * 2 - 1); quente = Col.Mix(quente, cSp, piSp);
        // chapas de ferro: rolam na mesma velocidade das notas (ao gravar, sobem com as notas criadas)
        const float L = .4f; bool rec = scr == Scr.Rec || scr == Scr.Pause && pausedFrom == Scr.Rec; double tau = rec ? -t * 3 : t * 4.2 / approach; long k0 = (long)Math.Floor((tau - .19) / L);
        for (long k = k0; ; k++)
        {
            float zk = 1 + (float)(k * (double)L - tau); if (zk >= 5.2f) break; int ns = zk < 1.7f ? 4 : zk < 2.9f ? 2 : 1;
            for (int j = 0; j < ns; j++)
            {
                float z0 = zk + L * j / ns, z1 = z0 + L / ns, f0 = (float)j / ns, f1 = (float)(j + 1) / ns; if (z1 <= .81f) continue; if (z0 >= 5.2f) break; if (z1 > 5.2f) { f1 = f0 + (f1 - f0) * (5.2f - z0) / (z1 - z0); z1 = 5.2f; }
                Reg r = G.chapa; float dv = r.v1 - r.v0, vb = r.v1; r.v1 = vb - dv * f0; r.v0 = vb - dv * f1; float y0 = ZY(z0), y1 = ZY(z1), l0 = PiPerto(z0), l1 = PiPerto(z1), a0 = .96f * PiTopo(z0), a1 = .96f * PiTopo(z1), ua = r.u0, ub = r.u1;
                float q = (.10f + .34f * piCalor + .16f * piSp) * (1 - .6f * piErro); Col b0 = PiTinta(l0, 0), b1 = PiTinta(l1, 0); uint c0 = G.C(b0, a0), c1 = G.C(b1, a1), h0 = G.C(Col.Mix(b0, quente, q * l0), a0), h1 = G.C(Col.Mix(b1, quente, q * l1), a1);
                for (int l = 0; l < 5; l++)
                {
                    bool vira = ((k * 7 + l * 5 + (k >> 2) * 3) & 2) != 0; r.u0 = vira ? ub : ua; r.u1 = vira ? ua : ub; float o = (l - 2.5f) * LW, p = o + LW; uint d0 = c0, d1 = c1;
                    if (piErroL[l] > .01f) { d0 = G.C(PiTinta(l0, piErroL[l]), a0); d1 = G.C(PiTinta(l1, piErroL[l]), a1); }
                    G.Quad(ref r, cx + o / z1, y1, cx + p / z1, y1, cx + p / z0, y0, cx + o / z0, y0, l == 0 ? h1 : d1, l == 4 ? h1 : d1, l == 4 ? h0 : d0, l == 0 ? h0 : d0);
                }
            }
        }
        // colunas acesas
        for (int l = 0; l < 5; l++)
        {
            float a = Math.Max(down[l] ? .22f : 0, flash[l] * .32f); if (a > .01f) { float z = 2.4f; uint c = G.C(G.lane[l], a, 1); G.Quad(ref G.white, LX(l, z) - LW / 2 / z, ZY(z), LX(l, z) + LW / 2 / z, ZY(z), LX(l, 1) + LW / 2, hitY, LX(l, 1) - LW / 2, hitY, 0, 0, c, c); }
        }
        // divisórias
        for (int l = 1; l < 5; l++)
        {
            float o = (l - 2.5f) * LW, w = 2.4f; uint c = G.C(Col.Mix(cDim, cSp, piSp * .6f), .30f); G.Line(cx + o / 5.2f, ZY(5.2f), cx + o / 3.4f, ZY(3.4f), w / 5.2f + .5f, w / 3.4f + .4f, 0, c); G.Line(cx + o / 3.4f, ZY(3.4f), cx + o / .81f, ZY(.81f), w / 3.4f + .4f, w / .81f, c, c);
        }
        // linhas de batida
        int lo = 0, hi = bt.Length; while (lo < hi) { int m = (lo + hi) / 2; if (bt[m] < t - .4) lo = m + 1; else hi = m; }
        bool bars = songs[cur].path == null && !yt; Col cb = Col.Mix(cDim, cSp, piSp * .7f), cc = Col.Mix(Col.Mix(cW, cHot, .35f), cSp, piSp * .7f);
        for (int i = lo; i < bt.Length && bt[i] < t + approach; i++)
        {
            float z = ZT(bt[i] - t); if (z <= ZN) continue; float y = ZY(z), f = PiTopo(z) * (z < 1 ? Math.Max(0, (z - .88f) / .12f) : 1); bool c4 = bars && i % 4 == 0; float h = Math.Max(c4 ? 22f / z : 13f / z, c4 ? 5.5f : 4f);
            PiRisca(z, y, h, hw, G.C(c4 ? cc : cb, (c4 ? .80f : .46f) * f)); if (c4 && efeitos > 0) PiRisca(z, y, h * 3.2f, hw, G.C(quente, .16f * f, 1));
        }
        PiTrilhos(tau, L, k0, quente);
        // linha de acerto
        float pul = Math.Max(piOndaF * .25f, 0); Col ca = Col.Mix(Col.Mix(cHot, cW, .25f), cSp, piSp);
        G.Rect(cx - hw, hitY - 9, hw * 2, 18, G.C(cBlk, .72f)); G.Spr(ref G.glow, cx, hitY, hw * 2.5f, 120, G.C(quente, .20f + .20f * piCalor + pul, 1)); G.Rect(cx - hw, hitY - 2.5f, hw * 2, 5, G.C(ca, .95f * (1 - .4f * piErro)));
        for (int s = -1; s <= 1; s += 2) { float x = cx + s * 349; G.Spr(ref G.glow, x, hitY, 120, 90, G.C(quente, .65f, 1)); G.Rect(x - 15, hitY - 3.5f, 30, 7, G.C(ca, 1)); }
        for (int l = 0; l < 5; l++) PiReceptor(l);
    }
    static float PiPerto(float z) { float l = 1.12f - .16f * z; return l > .92f ? .92f : l < .42f ? .42f : l; }
    static void PiRisca(float z, float y, float h, float hw, uint c) { h /= 2; G.Quad(ref G.risca, cx - hw / z, y - h, cx + hw / z, y - h, cx + hw / z, y + h, cx - hw / z, y + h, c, c, c, c); }
    static void PiTrilhos(double tau, float L, long k0, Col quente)
    {
        const float M = 349, W2 = 17; Col ferro = Col.Mix(new Col(1, 1, 1), quente, .30f * piCalor + .25f * piSp); float esc = 1 - .4f * piErro; Reg hal = G.glow; hal.v0 = hal.v1 = (hal.v0 + hal.v1) / 2; ferro = new Col(ferro.r * esc, ferro.g * esc, ferro.b * esc);
        for (int i = 0; i + 1 < piZ.Length; i++)
        {
            float a = piZ[i], b = piZ[i + 1], ya = ZY(a), yb = ZY(b), fa = PiTopo(a), fb = PiTopo(b), la = PiLuz(a), lb = PiLuz(b); uint ca = G.C(ferro, fa), cb = G.C(ferro, fb), ga = G.C(quente, fa * la, .55f), gb = G.C(quente, fb * lb, .55f);
            float hl = (.22f + .38f * piCalor + .16f * piSp), W3 = 88; uint ha = G.C(quente, fa * la * hl, 1), hb = G.C(quente, fb * lb * hl, 1);
            for (int s = -1; s <= 1; s += 2)
            {
                float m = s * M, w = s * W2, g = W3;
                if (efeitos > 0) G.Quad(ref hal, cx + (m - g) / a, ya, cx + (m + g) / a, ya, cx + (m + g) / b, yb, cx + (m - g) / b, yb, ha, ha, hb, hb);
                G.Quad(ref G.trilho, cx + (m + w) / a, ya, cx + (m - w) / a, ya, cx + (m - w) / b, yb, cx + (m + w) / b, yb, ca, ca, cb, cb);
                G.Quad(ref G.trilhoLuz, cx + (m + w) / a, ya, cx + (m - w) / a, ya, cx + (m - w) / b, yb, cx + (m + w) / b, yb, ga, ga, gb, gb);
            }
        }
        // emendas do trilho: passam junto com a pista
        for (long k = k0; ; k++)
        {
            float z = 1 + (float)(k * (double)L - tau); if (z >= 4.6f) break; if (z <= .81f) continue; float y = ZY(z), h = Math.Max(2, 5 / z), w = W2 * .80f / z; uint c = G.C(new Col(.05f, .035f, .035f), .9f * PiTopo(z));
            G.Rect(cx - M / z - w, y - h / 2, w * 2, h, c); G.Rect(cx + M / z - w, y - h / 2, w * 2, h, c);
        }
    }
    static void PiReceptor(int l)
    {
        float x = LX(l, 1), y = hitY + press[l] * 6, fl = flash[l]; Col c = G.lane[l], cl = Col.Mix(c, cW, .30f); bool d = down[l];
        if (d) G.Spr(ref G.glow, x, hitY, LW * 1.9f, LW * 1.1f, G.C(c, .42f, 1));
        G.Spr(ref G.recep, x, hitY + 4, LW * .98f, LW * .49f, uint.MaxValue);
        float a = d ? 1 : .42f; Col pi = d ? Col.Mix(c, cW, .28f + .5f * fl) : new Col(c.r * .52f, c.g * .52f, c.b * .52f); G.Spr(ref G.recepIn, x, y + 2, LW * .58f, LW * .285f, G.C(pi, d ? 1 : .92f));
        G.Spr(ref G.recepCor, x, hitY + 4, LW * .98f, LW * .49f, G.C(Col.Mix(c, cW, d ? .45f : .08f), d ? 1 : .80f, d ? .5f : 0)); if (fl > .01f) G.Spr(ref G.recepCor, x, hitY + 4, LW * .98f, LW * .49f, G.C(cl, fl * .8f, 1));
        // tecla em relevo, no eixo da trilha
        float ky = G.VH - 52, zk = (hitY - hz) / (ky - hz), kx = LX(l, zk), p = press[l] * 4; const float KW = 74, KH = 68.7f;
        G.Spr(ref G.tecla, kx, ky + p, KW, KH, uint.MaxValue); G.Spr(ref G.teclaLuz, kx, ky + p, KW, KH, d ? G.C(cl, 1, .6f) : G.C(c, .62f)); if (d) G.Spr(ref G.glow, kx, ky + p - 4, 110, 92, G.C(c, .45f, 1));
        G.Text(G.med, kn[l], kx, ky + p - 4 - G.med.line * .34f, .68f, G.C(d ? cW : Col.Mix(c, cW, .62f), 1), 1);
    }

    static void Embers(float a)
    {
        // fogo nas bocas das chaminés
        for (int i = 0; i < 3; i++) { float k = .55f + .25f * (float)Math.Sin(T * (2.1 + i * .7) + i * 2) + .12f * (float)Math.Sin(T * (7.3 + i) + i); G.Spr(ref G.glow, G.chamX[i] * G.VW, G.chamY[i] * G.VH, 90, 74, G.C(cOr, k * .50f, 1)); }
        // brasas em profundidade: longe, pequenas e lentas; perto, maiores e mais rápidas
        int n = efeitos == 0 ? 30 : efeitos == 1 ? 50 : 70;
        for (int i = 0; i < n; i++)
        {
            uint h = (uint)i * 2654435761u; float r1 = (h & 1023) / 1023f, r2 = ((h >> 10) & 1023) / 1023f, r3 = ((h >> 20) & 1023) / 1023f, pf = r2 * r2; double ph = T * (.022 + .075 * pf) + r1 * 7; ph -= Math.Floor(ph); float f = (float)ph;
            float x = r3 * G.VW + (20 + 90 * pf) * (float)Math.Sin(T * (.25 + .5 * r1) + i), y = G.VH * (1.04f - (.55f + .6f * pf) * f), s = 4 + 11 * pf; float k = a * Math.Min(1, f * 7) * (1 - f) * (.50f + .40f * pf) * (.72f + .28f * (float)Math.Sin(T * (2.5 + 5 * r1) + i));
            G.Spr(ref G.spark, x, y, s, s, G.C(Col.Mix(cRed, cHot, r1), k, 1)); if (i % 9 == 0) G.Spr(ref G.glow, x, y, s * 9, s * 9, G.C(cOr, k * .24f, 1));
        }
        // poucas fora de foco, bem perto da câmera
        if (efeitos == 2) for (int i = 0; i < 5; i++) { double ph = T * (.05 + .013 * i) + i * .37; ph -= Math.Floor(ph); float f = (float)ph, s = 46 + 16 * i; G.Spr(ref G.spark, G.VW * (.08f + .21f * i) + 80 * (float)Math.Sin(T * .3 + i * 2), G.VH * (1.1f - 1.0f * f), s, s, G.C(cOr, a * .085f * Math.Min(1, f * 5) * (1 - f), 1)); }
    }
    static void PiOnda(float f) { piOnda = .7f; piOndaF = efeitos == 0 ? f * .4f : f; }
    static void PistaEv(Ev e, int l, int v)
    {
        switch (e)
        {
            case Ev.Comeca: piCalor = piSp = piErro = piOndaF = 0; piOnda = 9; for (int i = 0; i < 5; i++) piErroL[i] = 0; break;
            case Ev.Perdida: case Ev.Fora: piErro = 1; if (l >= 0) piErroL[l] = 1; break;
            case Ev.Mult: PiOnda(.9f); break;
            case Ev.Marco: PiOnda(.7f); break;
            case Ev.EspecialLiga: PiOnda(1.2f); break;
        }
    }
    static void PistaStep(float fd)
    {
        bool jogo = scr == Scr.Play; float alvo = jogo ? (Mult - 1) / 3f : 0, as_ = jogo && sp ? 1 : 0; piCalor += (alvo - piCalor) * Math.Min(1, fd * (alvo > piCalor ? 3.5f : 6f)); piSp += (as_ - piSp) * Math.Min(1, fd * 4.5f);
        piErro = Math.Max(0, piErro - fd * 2.6f); for (int i = 0; i < 5; i++) piErroL[i] = Math.Max(0, piErroL[i] - fd * 2.6f); if (piOnda < 7) { piOnda += fd * (2.5f + piOnda * 2.2f); } else piOndaF = 0;
    }
}
