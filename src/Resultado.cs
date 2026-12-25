// Pausa e resultado.
using System;
using System.Collections.Generic;

static partial class Game
{
    static readonly string[] pmP = { "Continuar", "Recomeçar", "Sair para o menu" }, pmR = { "Continuar gravando", "Salvar e terminar", "Descartar" }, pmT = { "Continuar", "Zerar as batidas", "Sair para o menu" };
    static readonly Col cFe = new Col(1, 1, 1);
    static double paT = -9, paU = -9; static float paY; static float resA;
    static float Vem(float a, float b, float t) { t = (t - a) / (b - a); t = t < 0 ? 0 : t > 1 ? 1 : t; t = 1 - t; return 1 - t * t * t; }   // 0 a 1, freando no fim
    static float Txt(FontX f, string s, float x, float y, float k, Col c, float a, int al = 0) { return G.Text(f, s, x, y, k, G.C(c, a), al); }

    static void DrawPause()
    {
        if (T - paU > .25) { paT = T; paY = pauseSel; } paU = T; paY += (pauseSel - paY) * (float)Math.Min(1, dt * 22);
        float e = Vem(0, .22f, (float)(T - paT)), x = yt ? TrackX() : G.VW / 2, w = 520, y = G.VH * .5f - 300 + (1 - e) * 26; bool jogo = pausedFrom == Scr.Play; float h = jogo ? 600 : 456; if (!jogo) y += 72;
        string[] pm = pausedFrom == Scr.Rec ? pmR : pausedFrom == Scr.Tap ? pmT : pmP;
        G.Rect(0, 0, G.VW, G.VH, G.C(cBlk, .74f * e)); G.Spr(ref G.glow, x, y + h * .5f, 1100, 1000, G.C(cRed, .30f * e, 1));
        G.Nove(ref G.hudChapa, x - w / 2, y, w, h, 40, G.C(cFe, e)); G.Nove(ref G.hudContorno, x - w / 2, y, w, h, 40, G.C(cOr, .55f * e, 1)); G.Spr(ref G.glow, x, y + 70, 460, 190, G.C(cRed, .32f * e, 1));
        Txt(G.big, "PAUSA", x, y + 28, .72f, cHot, e, 1);
        if (jogo)
        {
            hPts = score; string s = songs[cur].title; bool cabe = s.Length < 32; if (cabe) Txt(G.small, s, x, y + 116, .9f, cW, .85f * e, 1); else G.TextFit(G.small, s, x - 214, y + 116, .9f, G.C(cW, .85f * e), 428);
            float c = w / 3 - 14, y2 = y + 160; int tn = Math.Max(1, hits + misses);
            PausaNum("PONTOS", tb.Z().I((long)score, true), x - c, y2, e); PausaNum("PRECISÃO", tb.Z().F1(hits + misses == 0 ? 100 : 100.0 * hits / tn).C('%'), x, y2, e); PausaNum("TEMPO", Relogio(tb.Z(), Math.Min(clock, endT)), x + c, y2, e);
        }
        float o = y + (jogo ? 264 : 128), pu = .5f + .5f * (float)Math.Sin(T * 5), sy = o + paY * 92; float bw = w - 72;
        G.Spr(ref G.glow, x, sy + 38, bw * 1.25f, 210, G.C(cOr, (.45f + .15f * pu) * e, 1));
        for (int i = 0; i < 3; i++) G.Nove(ref G.hudChapa, x - bw / 2, o + i * 92, bw, 76, 24, G.C(cFe, e));
        G.Nove(ref G.hudLing, x - bw / 2 + 3, sy + 3, bw - 6, 70, 20, G.C(Col.Mix(cRed, cOr, .45f + .2f * pu), .95f * e), .36f); G.Nove(ref G.hudContorno, x - bw / 2, sy, bw, 76, 24, G.C(cHot, (.8f + .2f * pu) * e, 1));
        for (int i = 0; i < 3; i++) { float k = Math.Max(0, 1 - Math.Abs(i - paY)); Txt(G.med, pm[i], x, o + i * 92 + 22, .74f, Col.Mix(cDim, cW, k), e, 1); }
        float hx = x - (79 + 9 + G.MnLarg(G.small, "escolher", 1) + (G.VW < 1600 ? 12 : 22) + Math.Max(38, G.MnLarg(G.small, "Enter", .92f) + 24) + 9 + G.MnLarg(G.small, "ok", 1)) / 2; Hint("↑↓", "escolher", ref hx, y + h - 52); Hint("Enter", "ok", ref hx, y + h - 52);
    }
    static void PausaNum(string n, TB v, float x, float y, float a) { G.Text(G.med, v, x, y + 20, .74f, G.C(cW, a), 1); G.Text(G.small, n, x, y, .72f, G.C(cDim, a), 1); }

    static void Linha(string n, TB v, float x, float y, float w, Col c, float a) { G.Text(G.med, v, x + w, y - 5, .68f, G.C(c, a), 2); G.Text(G.small, n, x, y, .95f, G.C(cDim, a)); }
    /// barra de um grupo de notas: nome, quantidade e trilho com a parte do total
    static void Barra(string n, int v, float x, float y, float w, Col c, float t0)
    {
        float a = Vem(t0, t0 + .25f, resA), e = Vem(t0, t0 + .7f, resA), fr = Math.Min(1, (float)v / Tot);
        G.Text(G.small, n, x, y, .95f, G.C(cW, .9f * a)); float q = G.Text(G.small, tb.Z().F1(100.0 * v / Tot).C('%'), x + w, y, .85f, G.C(cDim, a), 2); G.Text(G.med, tb.Z().I((long)(v * e + .5f)), x + w - 92, y - 6, .72f, G.C(v > 0 ? c : cDim, a), 2);
        G.Rect(x, y + 36, w, 12, G.C(cBlk, .9f * a)); G.Rect(x, y + 48, w, 1, G.C(cDim, .25f * a)); float bw = v > 0 ? Math.Max(4, w * fr * e) : 0;
        if (bw > 0) { G.RectH(x, y + 37, bw, 10, G.C(Col.Mix(c, cBlk, .45f), a), G.C(c, a)); G.Rect(x, y + 37, bw, 2, G.C(cW, .28f * a)); if (e < 1) G.Spr(ref G.glow, x + bw, y + 42, 110, 60, G.C(c, .9f * a * (1 - e), 1)); }
    }
    static void DrawResult()
    {
        float pc = 100f * hits / Tot, A = resA; bool lisa = misses == 0 && ghosts == 0; string g = lisa ? "S" : pc >= 95 ? "A" : pc >= 85 ? "B" : pc >= 70 ? "C" : "D"; Col gc_ = lisa || pc >= 95 ? cHot : pc >= 85 ? cOr : pc >= 70 ? Col.Mix(cOr, cRed, .6f) : Col.Mix(cRed, cDim, .5f);
        const float TI = .42f; float bate = A < TI ? 0 : (float)Math.Exp(-(A - TI) * 4.5f), ap = Vem(0, .25f, A);
        float sx = 0, sy = 0; if (tremor && A > TI && bate > .02f) { sx = (float)Math.Sin(A * 95) * 9 * bate; sy = (float)Math.Cos(A * 83) * 7 * bate; }
        G.Rect(0, 0, G.VW, G.VH, G.C(cBlk, .38f)); G.TextFit(G.med, songs[cur].title, 90, 48, .95f, G.C(cW, ap), G.VW - 180); float tx = 90 + G.Text(G.small, dn[diff], 90, 104, 1, G.C(cOr, ap)) + 24; if (auto_) G.Text(G.small, "modo automático, sem recorde", tx, 104, 1, G.C(cDim, ap));

        // selo: cai, bate e fica em brasa
        float px = G.VW * .44f, lw = px - 40 - 90, X = 90 + lw / 2, Y = 372; float q = Vem(.12f, TI, A); q = Math.Min(1, (A - .12f) / (TI - .12f)); q = q < 0 ? 0 : q * q * q; float z = 2.3f - 1.3f * q + .05f * bate * (float)Math.Sin(A * 40), al = Math.Min(1, q * 2.5f), D = 390 * z, bx = X + sx, by = Y + sy, res = .5f + .5f * (float)Math.Sin(T * 2.2);
        if (A > TI)
        {
            G.Spr(ref G.glow, bx, by, 900 + 500 * bate, 820 + 400 * bate, G.C(Col.Mix(cRed, gc_, .35f), .38f + .06f * res + .5f * bate, 1));
            if (lisa) for (int i = 0; i < 12; i++) { float an = i * .5236f + (float)T * .10f, r = 285 + 26 * (float)Math.Sin(i * 2.4 + T * 1.7), c = (float)Math.Cos(an), s = (float)Math.Sin(an), k = Vem(TI, TI + .5f, A); uint u = G.C(cHot, .24f * k, 1); G.Quad(ref G.white, bx + c * 170 - s * 9, by + s * 170 + c * 9, bx + c * 170 + s * 9, by + s * 170 - c * 9, bx + c * r * k + s * 30, by + s * r * k - c * 30, bx + c * r * k - s * 30, by + s * r * k + c * 30, u, u, 0, 0); }
            float o = (A - TI) / .5f; if (o < 1 && efeitos > 0) G.Spr(ref G.hudAro, bx, by, D * (1 + o * 1.1f), D * (1 + o * 1.1f), G.C(gc_, (1 - o) * .9f, 1));
        }
        if (al > 0)
        {
            G.Spr(ref G.hudSelo, bx, by, D, D, G.C(cFe, al)); G.Spr(ref G.glow, bx, by, D * .95f, D * .95f, G.C(Col.Mix(cRed, gc_, .3f), (.42f + .10f * res) * al + .5f * bate, 1)); G.Spr(ref G.hudAro, bx, by, D, D, G.C(gc_, (.75f + .25f * res) * al, 1));
            float k = 2.35f * z; G.Text(G.big, g, bx + 4, by - 49 * k + 6, k, G.C(cBlk, .8f * al), 1); G.Text(G.big, g, bx, by - 49 * k, k, G.C(Col.Mix(gc_, cW, .15f + .8f * bate), al), 1);
        }
        if (A > TI && A < TI + 1.2f && efeitos > 0)   // fagulhas da batida: posição só pela conta do tempo
        {
            float u = A - TI; int nf = efeitos == 2 ? 44 : 20;
            for (int i = 0; i < nf; i++) { uint h = (uint)(i + 3) * 2654435761u; h ^= h >> 15; h *= 2246822519u; h ^= h >> 13; float r1 = (h & 1023) / 1023f, r2 = ((h >> 10) & 1023) / 1023f, r3 = ((h >> 20) & 1023) / 1023f, an = r3 * 6.2832f, v = 160 + 900 * r2 * r2, li = .55f + .6f * r1, k = 1 - u / li; if (k <= 0) continue; float d = 150 + v * (1 - (float)Math.Exp(-u * 3)) * .75f; G.Spr(ref G.spark, X + (float)Math.Cos(an) * d, Y + (float)Math.Sin(an) * d + 420 * u * u, (5 + 17 * r1) * (.4f + .6f * k), (5 + 17 * r1) * (.4f + .6f * k), G.C(Col.Mix(cOr, cW, k * .6f), k, 1)); }
        }
        if (lisa) { float a = Vem(.6f, .9f, A); G.Text(G.small, "Sequência completa!", X, 578, 1.1f, G.C(cHot, a), 1); }

        // pontos e recorde
        float pt = Vem(.5f, 1.25f, A), pa = Vem(.45f, .7f, A); G.Text(G.small, "PONTOS", X, 624, .85f, G.C(cDim, pa), 1); G.Text(G.big, tb.Z().I((long)(score * pt), true), X, 642, .95f, G.C(cW, pa), 1);
        float ra = Vem(1.15f, 1.4f, A);
        if (newRec)
        {
            float s = 1 + .35f * (1 - ra), bw = 270 * s, bh = 54 * s, pu = .5f + .5f * (float)Math.Sin(T * 5); G.Spr(ref G.glow, X, 780, 420, 170, G.C(cOr, (.4f + .2f * pu) * ra, 1)); G.Nove(ref G.hudChapa, X - bw / 2, 780 - bh / 2, bw, bh, 18, G.C(cFe, ra)); G.Nove(ref G.hudContorno, X - bw / 2, 780 - bh / 2, bw, bh, 18, G.C(cHot, (.7f + .3f * pu) * ra, 1)); G.Text(G.small, "Novo recorde!", X, 780 - 13 * s, 1.05f * s, G.C(cHot, ra), 1);
            if (hTemRec) G.Text(G.small, tb.Z().C('+').I((long)score - hRec.score, true).S(" sobre os ").I(hRec.score, true).S(" de antes"), X, 820, .9f, G.C(cDim, ra), 1); else G.Text(G.small, "primeira marca nesta dificuldade", X, 820, .9f, G.C(cDim, ra), 1);
        }
        else if (hTemRec)
        {
            float bw = Math.Min(420, lw), x0 = X - bw / 2, f = Math.Min(1, (float)(score / Math.Max(1, hRec.score))); G.Rect(x0, 768, bw, 10, G.C(cBlk, .9f * ra)); G.RectH(x0, 769, bw * f * ra, 8, G.C(cRed, ra), G.C(cHot, ra)); G.Rect(x0 + bw - 2, 762, 3, 22, G.C(cW, .9f * ra));
            G.Text(G.small, tb.Z().S("Recorde ").I(hRec.score, true), X, 790, .95f, G.C(cW, .85f * ra), 1); long dfl = hRec.score - (long)score; if (!auto_) { if (dfl > 0) tb.Z().S("faltaram ").I(dfl, true); else tb.Z().S("empatou com o recorde"); G.Text(G.small, tb, X, 822, .9f, G.C(cDim, ra), 1); }
        }

        // painel de detalhes
        float en = Vem(.15f, .5f, A), x = px + (1 - en) * 60, w = G.VW - px - 90, y = 158, ph = 712; G.Nove(ref G.hudChapa, x, y, w, ph, 40, G.C(cFe, .96f * en)); G.Nove(ref G.hudContorno, x, y, w, ph, 40, G.C(cOr, .30f * en, 1)); x += 44; w -= 88; y += 34;
        float cp = Vem(.5f, 1.2f, A); G.Text(G.small, "PRECISÃO", x, y + 2, .85f, G.C(cDim, en)); G.Text(G.big, tb.Z().F1(pc * cp).C('%'), x, y + 22, .72f, G.C(cW, en));
        G.Text(G.small, "notas acertadas", x + w, y + 2, .85f, G.C(cDim, en), 2); G.Text(G.med, tb.Z().I(hits).S(" de ").I(Tot), x + w, y + 34, .8f, G.C(cW, en), 2);
        y += 120; Barra("Perfeitas", perfect, x, y, w, cHot, .6f); y += 74; Barra("Boas", hits - perfect, x, y, w, cOr, .72f); y += 74; Barra("Perdidas", misses, x, y, w, cRed, .84f); y += 82;
        float la = Vem(.95f, 1.25f, A); G.Rect(x, y - 8, w, 1, G.C(cDim, .3f * la)); y += 10;
        Linha("Maior sequência", tb.Z().I(maxCombo), x, y, w, maxCombo >= 50 ? cHot : cW, la); y += 47; Linha("Teclas fora de hora", tb.Z().I(ghosts), x, y, w, ghosts > 0 ? cRed : cW, la); y += 47;
        double ms = hits > 0 ? devSum / hits * 1000 : 0; bool longe = Math.Abs(ms) > 25; Linha("Seu tempo em média", tb.Z().F1(Math.Abs(ms)).S(Math.Abs(ms) < .05 ? " ms" : ms > 0 ? " ms atrasado" : " ms adiantado"), x, y, w, longe ? cRed : cW, la); y += 42;
        // régua do tempo: centro certo, faixa de 25 ms, marcador da média
        float mc = x + w / 2, es = w / 2 / 85; G.Rect(x, y + 6, w, 6, G.C(cBlk, .9f * la)); G.Rect(mc - 25 * es, y + 6, 50 * es, 6, G.C(cHot, .38f * la)); G.Rect(mc - 1, y, 2, 18, G.C(cW, .7f * la)); float mk = mc + (float)Math.Max(-85, Math.Min(85, ms)) * es * la; if (hits > 0) { G.Spr(ref G.glow, mk, y + 9, 70, 60, G.C(longe ? cRed : cHot, .8f * la, 1)); G.Spr(ref G.hudLing, mk, y + 9, 14, 24, G.C(longe ? cRed : cHot, la)); }
        G.Text(G.small, "adiantado", x, y + 20, .72f, G.C(cDim, .8f * la)); G.Text(G.small, "atrasado", x + w, y + 20, .72f, G.C(cDim, .8f * la), 2);
        if (longe && hits > 20 && !TabMap) G.Text(G.small, "Desvio grande: na partida, corrija com ← →.", mc, y + 42, .85f, G.C(cHot, la), 1);
        y += 90; G.Rect(x, y - 8, w, 1, G.C(cDim, .3f * la)); y += 6; float fx = x + G.Text(G.small, "FPS médio ", x, y, .85f, G.C(cDim, la)); G.Text(G.small, tb.Z().I((long)fA), fx, y, .85f, G.C(fA >= 144 ? cW : cRed, la)); fx = x + w - G.Text(G.small, tb.Z().I((long)fL), x + w, y, .85f, G.C(fL >= 144 ? cW : cRed, la), 2); G.Text(G.small, "FPS no 1% mais lento ", fx, y, .85f, G.C(cDim, la), 2);
        DrawSug(90, 886); float hx = 90; Hint("R", "jogar de novo", ref hx, G.VH - 84); Hint("Enter", "voltar ao menu", ref hx, G.VH - 84);
    }
}
