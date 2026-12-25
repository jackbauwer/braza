// Placar durante a partida.
using System;
using System.Collections.Generic;

static partial class Game
{
    // reações do placar (1 = acabou de acontecer, cai até 0)
    static double hPts; static float hBate, hMult, hMarco, hPerde, hFrase, hPronto, hLiga, hEn; static int hPerdeN; static bool hTemRec; static Rec hRec;
    const float HB = .94f, HT = .55f;   // trecho da lateral da pista usado pelos medidores, em proporção da linha de acerto
    static float HP(float y) { return (y - hz) / (hitY - hz); }
    static float HE(float y, float gap) { return (LW * 2.5f + 8 + gap) * HP(y); }   // distância do centro até a lateral, com folga
    static void Pilula(float x, float y, float w, float h, float a) { G.Nove(ref G.hudChapa, x - w / 2, y, w, h, 16, G.C(new Col(1, 1, 1), a)); }

    static void Hud(double t)
    {
        const float L = 56;
        Topo(L); Sequencia(L); Especial();
        // avisos sobre a pista: acima da área da contagem
        float ay = G.VH * .235f;
        if (yt && frozen && scr == Scr.Play) { Pilula(cx, ay, 540, 58, .95f); G.Text(G.small, Waiting(), cx, ay + 17, 1, G.C(cHot, .95f), 1); }
        else if (retap)
        {
            Pilula(cx, ay, 520, 104, .92f); G.Text(G.med, "Bata Espaço no tempo", cx, ay + 14, .75f, G.C(cHot, 1), 1); G.Text(G.small, tb.Z().I(tapL.Count).S(" de 8 ou mais, depois pare"), cx, ay + 60, 1, G.C(cW, 1), 1);
        }
        if (T - offShow < 1.6) { float a = Math.Min(1, (float)(1.6 - (T - offShow)) * 3); Pilula(cx, G.VH * .13f, 330, 58, .92f * a); G.Text(G.med, tb.Z().S("Atraso: ").I((long)Math.Round(offT)).S(" ms"), cx, G.VH * .13f + 13, .75f, G.C(cHot, a), 1); }
        if (TabMap) G.Text(G.small, "↑ mais cedo  ↓ mais tarde  ·  Shift: 50 ms", G.VW - 40, G.VH - 46, .85f, G.C(cDim, .8f), 2);
        else G.Text(G.small, tb.Z().S("← →  atraso ").I((long)Math.Round(offF)).S(autoCal ? " ms, automático" : " ms"), G.VW - 40, G.VH - 46, .85f, G.C(cDim, .8f), 2);
        if (showFps)
        {
            float x = G.VW - 40; x -= G.Text(G.small, tb.Z().S("  ·  média ").I((long)fA).S("  ·  1% lento ").I((long)fL), x, 28, .8f, G.C(cDim, .7f), 2);
            G.Text(G.small, tb.Z().I((long)fI).S(" fps"), x, 28, .8f, G.C(fI >= 144 ? cW : cRed, fI >= 144 ? .75f : 1), 2);
        }
    }
    static TB Relogio(TB b, double s) { int q = (int)Math.Max(0, s); return b.I(q / 60).C(':').I2(q % 60); }

    /// título, dificuldade, tempo e barra da música
    static void Topo(float L)
    {
        float pr = (float)Math.Max(0, Math.Min(1, clock / endT)), w = G.VW * pr;
        G.Rect(0, 0, G.VW, 9, G.C(cBlk, .85f)); G.Rect(0, 9, G.VW, 1, G.C(cDim, .22f)); G.RectH(0, 2, w, 5, G.C(cRed, .85f), G.C(cHot, 1));
        for (int i = 1; i < 4; i++) G.Rect(G.VW * i / 4 - 1, 0, 2, 9, G.C(cDim, .35f));
        if (pr > 0) { G.Spr(ref G.glow, w, 5, 130, 46, G.C(cOr, .75f, 1)); G.Spr(ref G.spark, w, 4.5f, 20, 14, G.C(cW, 1, .4f)); }
        G.TextFit(G.small, songs[cur].title, L, 30, 1, G.C(cW, .9f), G.VW - 620);
        float x = L; x += G.Text(G.small, dn[diff], x, 63, .9f, G.C(cOr, .95f)) + 16;
        if (auto_) x += G.Text(G.small, "automático", x, 63, .9f, G.C(cDim, .8f)) + 16; x += G.Text(G.small, Relogio(tb.Z(), Math.Min(clock, endT)), x, 63, .9f, G.C(cW, .85f)); x += G.Text(G.small, Relogio(tb.Z().S(" / "), endT), x, 63, .9f, G.C(cDim, .8f)) + 16;
        if (!retap && TabMap) G.Text(G.small, map.file != null ? "Mapa do arquivo. ↑ ↓ ajustam, T realinha" : "Seguindo a guitarra", L, 94, .85f, G.C(cDim, .8f)); else if (!retap && QuickMap) G.Text(G.small, "Mapa rápido: segue a batida. T realinha", L, 94, .85f, G.C(cDim, .8f));
    }

    /// lado esquerdo da pista: pontos, precisão, multiplicador e lingotes da sequência
    static void Sequencia(float L)
    {
        int m = Mult * (sp ? 2 : 1); Col mc = sp ? cSp : m == 1 ? new Col(.80f, .52f, .36f) : m == 2 ? cOr : Col.Mix(cOr, cHot, (m - 2) / 2f), gelo = Col.Mix(cSp, cW, .3f);
        float mh = (Mult - 1) / 3f, yb = hz + (hitY - hz) * HB;
        G.Spr(ref G.glow, cx - HE(yb - 100, 180), yb - 130, 560, 430, G.C(cBlk, .85f));
        // lingotes: 10 ao lado da pista, acendem de baixo para cima
        int on = Mult == 4 ? 10 : combo % 10; float q = (float)Math.Pow(HT / HB, .1); float p0 = HB, W0 = LW * 2.5f + 8;
        for (int i = 0; i < 10; i++)
        {
            float p1 = p0 * q, a = p0 - .004f, b = p1 + .004f, g0 = W0 + 22, g1 = W0 + 54; bool ac = i < on; float ya = hz + (hitY - hz) * a, yc = hz + (hitY - hz) * b;
            float kk = ac && i == on - 1 && Mult < 4 ? hBate : 0, fl = Math.Max(0, hMult * 1.8f - (10 - i) * .08f); fl = Math.Min(1, fl);
            Col cc = ac ? Col.Mix(mc, cW, Math.Max(kk * .7f, fl * .8f)) : Col.Mix(new Col(.20f, .165f, .16f), cRed, hPerde * .75f); if (!ac && fl > 0) cc = Col.Mix(cc, cHot, fl);
            if (ac || fl > .05f) { float gy = (ya + yc) / 2, gp = HP(gy); G.Spr(ref G.glow, cx - (g0 + g1) / 2 * gp, gy, 110 * gp, 80 * gp, G.C(mc, .40f + .5f * Math.Max(kk, fl), 1)); }
            uint u = G.C(cc, ac ? 1 : .92f); G.Quad(ref G.hudLing, cx - g1 * b, yc, cx - g0 * b, yc, cx - g0 * a, ya, cx - g1 * a, ya, u, u, u, u); p0 = p1;
        }
        // chapa do multiplicador
        float ph = 116, pw = 138, py = yb - ph - 6, px = cx - HE(yb, 76) - pw, s = 1 + hMult * .16f, mx = px + pw / 2, my = py + ph / 2;
        G.Spr(ref G.glow, mx, my, 330 + 160 * hMult, 270 + 130 * hMult, G.C(mc, (sp ? .55f : .10f + .38f * mh) + .4f * hMult, 1));
        pw *= s; ph *= s; G.Nove(ref G.hudChapa, mx - pw / 2, my - ph / 2, pw, ph, 28 * s, uint.MaxValue);
        G.Spr(ref G.glow, mx, my + 18, pw * 1.1f, ph * .95f, G.C(sp ? new Col(.2f, .55f, .8f) : cRed, .14f + .4f * mh + .4f * hMult, 1));
        G.Nove(ref G.hudContorno, mx - pw / 2, my - ph / 2, pw, ph, 28 * s, G.C(mc, .35f + .5f * Math.Max(mh, sp ? 1 : 0) + .3f * hMult, 1));
        float kt = .82f * s; G.Text(G.big, tb.Z().C('x').I(m), mx - 2, my - 48 * kt + 2, kt, G.C(Col.Mix(mc, cW, .25f + .6f * hMult), 1), 1);
        // sequência
        float sx = cx - HE(yb, 76) - 138 - 18, sy = my + 6; bool baixo = sx < 110; if (baixo) { sx = cx - HE(yb, 76); sy = yb + 38; }   // tela estreita: a sequência desce para baixo da chapa
        float k = (baixo ? .42f : .70f) * (combo >= 1000 ? .82f : 1) * (1 + hBate * .05f + hMarco * .22f);
        Col sc_ = Col.Mix(cW, sp ? gelo : cHot, Math.Max(hMarco, .25f * hBate)); if (hMarco > .02f) G.Spr(ref G.glow, sx - 50, sy, 280, 190, G.C(cOr, hMarco * .7f, 1));
        G.Text(G.big, tb.Z().I(combo), sx, sy - 48 * k - (baixo ? 12 : 8), k, G.C(sc_, combo > 0 ? 1 : .45f), 2); G.Text(G.small, "SEQUÊNCIA", sx, sy + (baixo ? 8 : 32), .78f, G.C(hMarco > .3f ? cHot : cDim, 1), 2);
        if (hPerde > 0) { float f = 1 - hPerde; G.Text(G.med, tb.Z().C('-').I(hPerdeN), sx, sy - 88 + f * f * 46, .8f, G.C(cRed, Math.Min(1, hPerde * 1.8f)), 2); }
        // pontos
        float oy = yb - 266, ox = cx - HE(oy + 66, 98); bool alem = hTemRec && !auto_ && score > hRec.score;
        G.Text(G.small, alem ? "ACIMA DO RECORDE" : "PONTOS", ox, oy, .78f, G.C(alem ? cHot : cDim, 1), 2); G.Text(G.big, tb.Z().I((long)hPts, true), ox, oy + 18, .60f * Math.Min(1, (ox - 30) / 280), G.C(cW, 1), 2);
        int tn = hits + misses; float w = G.Text(G.small, "precisão", ox, oy + 84, .85f, G.C(cDim, .9f), 2); if (tn > 0) tb.Z().F1(100.0 * hits / tn).C('%'); else tb.Z().S("100%"); G.Text(G.small, tb, ox - w - 8, oy + 84, .85f, G.C(cW, tn > 0 ? .95f : .5f), 2);
    }

    /// lado direito da pista: medidor do especial
    static void Especial()
    {
        float W0 = LW * 2.5f + 8, g0 = W0 + 20, g1 = W0 + 64, yb = hz + (hitY - hz) * HB, yt_ = hz + (hitY - hz) * HT, H = yb - yt_; bool rd = energy >= .5f && !sp; float pu = .5f + .5f * (float)Math.Sin(T * 7);
        G.Spr(ref G.glow, cx + HE(yb - 90, 190), yb - 90, 400, 320, G.C(cBlk, .8f));
        float e = hEn, ey = yb - 9 - (H - 18) * e, ep = HP(ey), ex = cx + (g0 + g1) / 2 * ep;
        if (rd || sp) G.Spr(ref G.glow, cx + HE((yb + ey) / 2, 42), (yb + ey) / 2, 190, (yb - ey) * 1.5f + 60, G.C(cSp, sp ? .42f : .22f + .16f * pu, 1));
        const int F = 6;
        for (int i = 0; i < F; i++)   // moldura em fatias, para acompanhar a perspectiva
        {
            Reg r = G.hudTubo; float a = (float)i / F, b = (float)(i + 1) / F, dv = r.v1 - r.v0; r.v1 = G.hudTubo.v0 + dv * b; r.v0 = G.hudTubo.v0 + dv * a; float y0 = yt_ + H * a, y1 = yt_ + H * b, q0 = HP(y0), q1 = HP(y1);
            G.Quad(ref r, cx + g0 * q0, y0, cx + g1 * q0, y0, cx + g1 * q1, y1, cx + g0 * q1, y1, uint.MaxValue, uint.MaxValue, uint.MaxValue, uint.MaxValue);
        }
        float n0 = g0 + 8, n1 = g1 - 8;
        if (e > .004f)
        {
            float y1 = yb - 9, q1 = HP(y1); bool vivo = rd || sp; float br = vivo ? 1 : .72f; Col ct = Col.Mix(new Col(.34f, .66f, .82f), cSp, vivo ? 1 : 0), cb = vivo ? new Col(.16f, .50f, .82f) : new Col(.10f, .28f, .44f); if (hFrase > 0) { ct = Col.Mix(ct, cW, hFrase); cb = Col.Mix(cb, cSp, hFrase * .7f); }
            G.Quad(ref G.white, cx + n0 * ep, ey, cx + n1 * ep, ey, cx + n1 * q1, y1, cx + n0 * q1, y1, G.C(ct, br), G.C(ct, br), G.C(cb, br), G.C(cb, br));
            // veios de luz correndo no líquido: sobem carregando, descem gastando
            for (int i = 0; i < 5; i++)
            {
                double f = T * (sp ? -.55 : rd ? .30 : .12) + i * .2; f -= Math.Floor(f); float vy = y1 - (H - 18) * (float)f; if (vy < ey + 6) continue; float vp = HP(vy), al = Math.Min(1, Math.Min((vy - ey) / 40, (y1 - vy) / 40)) * (vivo ? .6f : .3f);
                G.Spr(ref G.spark, cx + (n0 + n1) / 2 * vp, vy, (n1 - n0) * vp * .95f, 42 * vp, G.C(cW, al, .8f));
            }
            G.Quad(ref G.white, cx + (n0 + 3) * ep, ey, cx + (n0 + 7) * ep, ey, cx + (n0 + 7) * q1, y1, cx + (n0 + 3) * q1, y1, G.C(cW, .45f), G.C(cW, .45f), G.C(cW, .12f), G.C(cW, .12f));
            G.Rect(cx + n0 * ep, ey - 1.5f, (n1 - n0) * ep, 3, G.C(cW, .95f)); float bl = (vivo ? .7f : .35f) + .5f * hFrase; G.Spr(ref G.glow, ex, ey, 120 + 150 * hFrase, 70 + 90 * hFrase, G.C(cSp, bl, 1));
        }
        // marca da metade: presilha que acende quando já dá para ligar
        float hy = yb - 9 - (H - 18) * .5f, hp = HP(hy); Col hc = energy >= .5f || sp ? cSp : cDim; G.Rect(cx + n0 * hp, hy - 1, (n1 - n0) * hp, 2, G.C(energy >= .5f ? cW : cDim, .75f));
        G.Spr(ref G.hudLing, cx + (g0 - 1) * hp, hy, 15, 13, G.C(hc, 1)); G.Spr(ref G.hudLing, cx + (g1 + 1) * hp, hy, 15, 13, G.C(hc, 1));
        if (hLiga > 0) { float f = 1 - hLiga, wy = yb - H * f, wp = HP(wy); G.Spr(ref G.glow, cx + (g0 + g1) / 2 * wp, wy, 320, 170, G.C(cSp, hLiga, 1)); }
        // cristal, estado e instrução
        float x = cx + HE(yb, 88), cy = yb - 118, ks = 1 + .12f * hFrase + .25f * hPronto + .2f * hLiga; Col kc = sp ? Col.Mix(cSp, cW, .35f * pu) : rd ? Col.Mix(new Col(.5f, .82f, .95f), cW, .5f * pu) : Col.Mix(new Col(.22f, .24f, .28f), new Col(.36f, .58f, .70f), energy * 2);
        if (rd || sp || hFrase > 0) G.Spr(ref G.glow, x + 28, cy, 210 * ks, 230 * ks, G.C(cSp, (rd || sp ? .35f + .25f * pu : 0) + .5f * hFrase, 1));
        G.Spr(ref G.hudNucleo, x + 28, cy, 54 * ks, 72 * ks, G.C(kc, 1));
        G.Text(G.small, "ESPECIAL", x + 70, cy - 32, .78f, G.C(rd || sp ? cSp : cDim, 1));
        if (sp) G.Text(G.med, tb.Z().I((long)Math.Ceiling(energy * 16)).S(" s"), x + 70, cy - 8, .9f, G.C(cW, 1)); else G.Text(G.med, tb.Z().I((long)(energy * 100 + .5f)).C('%'), x + 70, cy - 8, .9f, G.C(rd ? cW : cDim, 1));
        if (sp) G.Text(G.small, "PONTOS EM DOBRO", x, yb - 48, .9f, G.C(cSp, .8f + .2f * pu));
        else if (rd)
        {
            float tw = 142, th = 50, dy = 3 * (pu > .82f ? 1 : 0), jx = x + tw / 2, jy = yb - 32 + dy, z = 1 + .22f * hPronto; tw *= z; th *= z; G.Spr(ref G.glow, jx, jy, 270, 130, G.C(cSp, .25f + .3f * pu + .4f * hPronto, 1));
            G.Nove(ref G.hudChapa, jx - tw / 2, jy - th / 2, tw, th, 18, uint.MaxValue); G.Nove(ref G.hudContorno, jx - tw / 2, jy - th / 2, tw, th, 18, G.C(cSp, .55f + .45f * pu, 1)); G.Text(G.small, "ESPAÇO", jx, jy - 12 * z, z, G.C(cW, 1), 1);
            G.Text(G.small, "liga", x + 142 + 14, jy - 11 - dy, .9f, G.C(cSp, .95f));
        }
        else G.Text(G.small, "liga na metade", x, yb - 48, .85f, G.C(cDim, .85f));
    }

    static void HudEv(Ev e, int l, int v)
    {
        switch (e)
        {
            case Ev.Comeca: hPts = 0; hBate = hMult = hMarco = hPerde = hFrase = hPronto = hLiga = hEn = 0; resA = 0; hTemRec = recs.TryGetValue(RecChave(), out hRec); break;
            case Ev.Acerto: hBate = 1; break;
            case Ev.Mult: hMult = 1; break;
            case Ev.Marco: hMarco = 1; break;
            case Ev.Quebra: hPerde = 1; hPerdeN = v; break;
            case Ev.FraseOk: hFrase = 1; break;
            case Ev.EspecialPronto: hPronto = 1; break;
            case Ev.EspecialLiga: hLiga = 1; break;
            case Ev.Fim: resA = 0; break;
        }
    }
    static string RecChave() { return songs[cur].id + (!yt ? AutoKey(songs[cur]) : map.file != null ? ":arquivo" : map.tab ? ":guitarra" : map.quick ? ":rapido" : ":gravado") + "|" + diff; }   // a mesma chave de Finish
    static float Cai(float v, float d) { v -= d; return v < 0 ? 0 : v; }
    static void HudStep(float fd)
    {
        if (scr == Scr.Result) { resA += fd; return; } if (scr != Scr.Play) return;
        hPts += (score - hPts) * Math.Min(1, fd * 11); if (score - hPts < 1) hPts = score; hEn += (energy - hEn) * Math.Min(1, fd * 12);
        hBate = Cai(hBate, fd * 7); hMult = Cai(hMult, fd * 2.4f); hMarco = Cai(hMarco, fd * 1.3f); hPerde = Cai(hPerde, fd * 1.25f); hFrase = Cai(hFrase, fd * 1.7f); hPronto = Cai(hPronto, fd * 2.2f); hLiga = Cai(hLiga, fd * 1.8f);
    }
}
