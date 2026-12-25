// Efeitos da partida: batida de martelo na bigorna. Faíscas abrem para os lados e caem; o fogo fica rente à linha,
// para não tampar as notas que chegam. Azul-gelo só para o especial. Nada pisca em tela cheia.
using System;
using System.Collections.Generic;

static partial class Game
{
    // ---------- partículas ----------
    struct Pt { public float x, y, vx, vy, life, max, sz, chao; public int c; }   // c: 0 a 4 trilha, 5 especial, 6 brasa, 7 cinza
    static readonly Pt[] part = new Pt[260]; static int pi; static readonly Random rng = new Random(5);
    static uint fxS = 2463534242u;
    static float R(float a, float b) { fxS ^= fxS << 13; fxS ^= fxS >> 17; fxS ^= fxS << 5; return a + (fxS & 0xFFFFFF) / 16777216f * (b - a); }
    static int Qtd(int n) { return efeitos >= 2 ? n : efeitos == 1 ? (n + 1) / 2 : n / 4; }
    /// ang em radianos, para cima, medido a partir da horizontal; lado: -1 esquerda, 1 direita
    static void Solta(float x, float y, float lado, float ang, float v, float vida, float sz, int c)
    {
        Pt p; p.x = x; p.y = y; p.vx = (float)Math.Cos(ang) * v * lado; p.vy = -(float)Math.Sin(ang) * v; p.life = p.max = vida; p.sz = sz; p.c = c; p.chao = hitY + R(14, 62); part[pi] = p; pi = (pi + 1) % part.Length;
    }
    /// n = 1: fagulha solta da nota longa. n maior: leque de faíscas para os dois lados.
    static void Spark(int l, int n, bool hot)
    {
        float x = LX(l, 1); int c = hot || sp && scr == Scr.Play ? 5 : l;
        if (n == 1)
        {
            if (efeitos == 0 ? R(0, 1) > .2f : efeitos == 1 && R(0, 1) > .5f) return;
            float s = R(0, 1) < .5f ? -1 : 1; Solta(x + s * R(18, 48), hitY + R(-14, 4), s, R(.7f, 1.35f), R(240, 520), R(.3f, .6f), R(7, 11), R(0, 1) < .35f && c != 5 ? 6 : c); return;
        }
        n = Qtd(n);
        for (int i = 0; i < n; i++)
        {
            float s = (i & 1) == 0 ? -1 : 1; bool alta = i % 6 == 5;   // a maioria sai rasante; poucas sobem, e pouco
            Solta(x + s * R(20, 52), hitY + R(-10, 8), s, alta ? R(1f, 1.4f) : R(.12f, .75f), alta ? R(300, 520) : R(260, 860), R(.3f, .66f), R(8, 14), i % 3 == 0 && c != 5 ? 6 : c);
        }
    }
    static void Burst(int l, bool hot) { batT[l] = 0; batK[l] = 0; batSp[l] = hot; Spark(l, 18, hot); }

    // ---------- estado ----------
    const float NUNCA = 99;
    static readonly float[] batT = { NUNCA, NUNCA, NUNCA, NUNCA, NUNCA }, fecT = { NUNCA, NUNCA, NUNCA, NUNCA, NUNCA }, errT = { NUNCA, NUNCA, NUNCA, NUNCA, NUNCA }, fraT = { NUNCA, NUNCA, NUNCA, NUNCA, NUNCA }, avT = { NUNCA, NUNCA, NUNCA, NUNCA, NUNCA };
    static readonly int[] batK = new int[5], avK = new int[5]; static readonly bool[] batSp = new bool[5], batCedo = new bool[5], errFora = new bool[5];   // batK e avK: 0 perfeito, 1 bom, 2 perdida, 3 fora de hora
    static float fxT, spK, ligaT = NUNCA, quebT = NUNCA, trT = NUNCA, trA; const float TR = .14f;
    static readonly float[] pulT = { NUNCA, NUNCA, NUNCA, NUNCA }; static readonly Col[] pulC = new Col[4]; static readonly bool[] pulL = new bool[4]; static int pulI;
    static int anK, anV; static float anT = NUNCA;   // anúncio no alto: 1 frase, 2 sequência que acabou, 3 especial pronto, 4 marco, 5 especial ligado
    static void Pulso(Col c, float espera, bool linha) { pulT[pulI] = -espera; pulC[pulI] = c; pulL[pulI] = linha; pulI = (pulI + 1) % 4; }
    static void Anuncia(int k, int v) { if (anT < .6f && k < anK) return; anK = k; anV = v; anT = 0; }
    static void Trilhos(int n, int c) { n = Qtd(n); float hw = LW * 2.5f + 8; for (int i = 0; i < n; i++) { float s = (i & 1) == 0 ? -1 : 1; Solta(cx + s * hw, hitY + R(-30, 20), R(0, 1) < .8f ? s : -s, R(.6f, 1.45f), R(300, 780), R(.4f, .8f), R(9, 15), c); } }
    static void FxReset()
    {
        for (int i = 0; i < part.Length; i++) part[i].life = 0; for (int l = 0; l < 5; l++) batT[l] = fecT[l] = errT[l] = fraT[l] = avT[l] = NUNCA; for (int i = 0; i < 4; i++) pulT[i] = NUNCA;
        spK = 0; ligaT = quebT = trT = anT = NUNCA;
    }
    static void FxEv(Ev e, int l, int v)
    {
        switch (e)
        {
            case Ev.Comeca: FxReset(); break;
            case Ev.Acerto:
                bool pf = (v & 1) != 0; batT[l] = 0; batK[l] = pf ? 0 : 1; batSp[l] = (v & 2) != 0; batCedo[l] = (v & 8) != 0; avT[l] = 0; avK[l] = batK[l]; errT[l] = NUNCA; Spark(l, pf ? 18 : 5, batSp[l]); break;
            case Ev.LongaFim: Fecho(l); break;
            case Ev.LongaSolta:   // soltar rente ao fim também vale como fecho
                if (hold[l] >= 0 && Now_ >= N[hold[l]].t + N[hold[l]].dur - .08) Fecho(l); else for (int i = Qtd(4); i > 0; i--) Solta(LX(l, 1) + R(-30, 30), hitY, R(-1, 1), R(.4f, 1.2f), R(60, 180), .4f, 8, 7); break;
            case Ev.Perdida: errT[l] = 0; errFora[l] = false; avT[l] = 0; avK[l] = 2; break;
            case Ev.Fora: if (errT[l] > .15f) for (int i = Qtd(5); i > 0; i--) Solta(LX(l, 1) + R(-40, 40), hitY, R(-1, 1), R(.3f, 1.1f), R(120, 260), .35f, 8, 7); errT[l] = 0; errFora[l] = true; avT[l] = 0; avK[l] = 3; break;
            case Ev.Quebra:
                quebT = 0; trT = 0; trA = v >= 25 ? 4 : 2.5f;
                for (int i = Qtd(v >= 25 ? 26 : 14); i > 0; i--) Solta(cx + R(-2.5f, 2.5f) * LW, hitY + R(-6, 6), R(-1, 1), R(.2f, 1.3f), R(60, 330), R(.4f, .8f), R(8, 15), i % 4 == 0 ? 6 : 7); break;
            case Ev.Mult: Pulso(Col.Mix(cOr, cHot, (v - 1) / 3f), 0, false); Trilhos(6 + v * 4, 6); break;
            case Ev.Marco: Pulso(cHot, 0, true); if (v >= 100) Pulso(cOr, .16f, true); Trilhos(v >= 100 ? 40 : 26, 6); break;
            case Ev.FraseOk: for (int i = 0; i < 5; i++) fraT[i] = -.055f * Math.Abs(i - l); Pulso(cSp, 0, false); Trilhos(14, 5); Anuncia(1, 0); break;
            case Ev.FrasePerdida: for (int i = Qtd(6); i > 0; i--) Solta(LX(l, 1) + R(-40, 40), hitY, R(-1, 1), R(.2f, 1), R(50, 160), .5f, 9, 5); break;
            case Ev.EspecialPronto: Pulso(cSp, .35f, true); break;
            case Ev.EspecialLiga: ligaT = 0; trT = 0; trA = 4; Pulso(cSp, 0, true); Pulso(cSp, .14f, true); Trilhos(48, 5); Anuncia(5, 0); break;
            case Ev.EspecialFim: Trilhos(14, 7); break;
        }
    }
    static void Fecho(int l) { fecT[l] = 0; Spark(l, 10, false); }
    static void FxStep(float fd)
    {
        fxT += fd; if (fxT > 1000) fxT -= 1000; shake = 0;
        for (int l = 0; l < 5; l++) { batT[l] += fd; fecT[l] += fd; errT[l] += fd; fraT[l] += fd; avT[l] += fd; }
        for (int i = 0; i < 4; i++) pulT[i] += fd; ligaT += fd; quebT += fd; trT += fd; anT += fd;
        spK += ((sp ? 1 : 0) - spK) * Math.Min(1, fd * 7);
        float ar = 1 - Math.Min(1, fd * 1.1f); bool vid = yt; float vx = Vx - 24, vy = Vy + Vh + 24;
        for (int i = 0; i < part.Length; i++)
        {
            if (part[i].life <= 0) continue; ref Pt p = ref part[i]; p.life -= fd; p.vy += (p.c == 7 ? 900 : 1500) * fd; p.vx *= ar; p.x += p.vx * fd; p.y += p.vy * fd;
            if (p.vy > 0 && p.y > p.chao) { p.vy *= -.34f; p.vx *= .6f; p.y = p.chao; p.chao = 9999; }   // quica uma vez
            if (vid && p.x > vx && p.y < vy) p.life = 0;   // o vídeo cobre esta área
        }
    }
    /// chamado antes de desenhar a pista: pode mexer em G.dx e G.dy (o placar é desenhado sem deslocamento)
    static void FxTremor()
    {
        G.dx = G.dy = 0; if (!tremor || trT >= TR || scr != Scr.Play) return; float k = 1 - trT / TR; k *= k * trA;
        G.dx = k * (float)Math.Cos(trT * 115); G.dy = k * .6f * (float)Math.Sin(trT * 150);
    }

    // ---------- desenho ----------
    static void Chama(float x, float y, float w, float h, float inclina, uint c) { w /= 2; G.Quad(ref G.chama, x - w + inclina, y - h, x + w + inclina, y - h, x + w, y, x - w, y, c, c, c, c); }
    static float Osc(float v, float f) { return .5f + .5f * (float)Math.Sin(fxT * v + f); }
    /// coroa de fogo em volta do receptor: alta nas beiradas e baixa no meio, por onde a nota chega
    static void Coroa(float x, float forca, float alt, Col c, int sem)
    {
        int n = efeitos >= 2 ? 3 : 2;
        for (int i = -n; i <= n; i++)
        {
            if (i == 0) continue; float u = (float)i / n, os = Osc(23 + i * 3, i * 2.1f + sem), h = alt * (.45f + .55f * Math.Abs(u)) * (.78f + .35f * os), px = x + u * 61, py = hitY + 26 - 15 * Math.Abs(u);
            Chama(px, py, 58, h, u * 15 + (os - .5f) * 12, G.C(c, .85f * forca, 1)); if (i == n || i == -n) Chama(px, py - 3, 30, h * .66f, u * 9 + (os - .5f) * 7, G.C(Col.Mix(c, cW, .5f), .75f * forca, 1));
        }
    }
    static void DrawFx()
    {
        bool jogo = scr == Scr.Play || scr == Scr.Pause && pausedFrom == Scr.Play; float hw = LW * 2.5f + 8;
        if (jogo) DrawTrilhos(hw);
        for (int l = 0; l < 5; l++)
        {
            float x = LX(l, 1), y = hitY;
            // erro: aro frio que apaga, sem luz
            float a = errT[l] / .34f; if (a < 1 && jogo) { float k = (1 - a) * (1 - a); G.Spr(ref G.onda, x, y + 1, LW * (1.12f - .14f * a), LW * .56f * (1.12f - .14f * a), G.C(errFora[l] ? cRed : cDim, k * .6f)); if (efeitos > 0 && !errFora[l]) G.Spr(ref G.fumaca, x, y - 6 - 26 * a, 62 + 46 * a, 40 + 30 * a, G.C(new Col(.36f, .31f, .30f), .5f * (1 - a))); }
            // nota longa acesa
            bool seg = jogo ? hold[l] >= 0 : scr == Scr.Rec && recAt[l] >= 0; Col lc = jogo && sp ? cSp : G.lane[l], fogo = jogo && sp ? cSp : Col.Mix(lc, cHot, .35f);
            if (seg) { float os = Osc(17, l); G.Spr(ref G.glow, x, y + 4, 230, 130, G.C(lc, .5f + .12f * os, 1)); if (efeitos > 0) Coroa(x, .75f, 78, fogo, l); G.Spr(ref G.onda, x, y, LW * (1.05f + .03f * os), LW * .525f * (1.05f + .03f * os), G.C(Col.Mix(lc, cW, .35f), .75f, 1)); G.Spr(ref G.solda, x, y - 3, 150, 40, G.C(cW, .5f + .3f * os, 1)); }
            // batida
            float t = batT[l]; Col c = batSp[l] || jogo && sp ? cSp : G.lane[l];
            if (batK[l] == 0 && t < .30f)
            {
                float q = t / .30f, k = 1 - q, e = 1 - k * k; if (!seg) G.Spr(ref G.glow, x, y + 6, 270, 150, G.C(c, .8f * k * k, 1));
                float s = .95f + .5f * e; G.Spr(ref G.onda, x, y, LW * s, LW * .5f * s, G.C(Col.Mix(c, cW, .45f), k * 1.0f, 1));
                if (efeitos > 0) Coroa(x, k, 128 * Math.Min(1, .5f + t / .07f) * (.45f + .55f * k), batSp[l] || jogo && sp ? cSp : Col.Mix(c, cHot, .35f), l);
                if (t < .13f) { float b = 1 - t / .13f; G.Spr(ref G.solda, x, y - 3, 170 + 90 * (1 - b), 62 * (.5f + .5f * b), G.C(cW, b, 1)); }
            }
            else if (batK[l] == 1 && t < .30f)
            {
                float q = t / .30f, k = 1 - q; G.Spr(ref G.glow, x, y + 4, 180, 96, G.C(c, .5f * k * k, 1)); G.Spr(ref G.onda, x, y, LW * 1.0f, LW * .5f, G.C(c, .55f * k, 1));
                float w = LW * .60f, h = LW * .30f, d = batCedo[l] ? -5 - 5 * q : 5 + 5 * q; uint cc = G.C(Col.Mix(c, cW, .7f), Math.Min(1, k * 1.5f), .6f);   // meia-lua do lado em que a nota estava
                if (batCedo[l]) G.Quad(ref G.cresc, x - w, y + d - h, x + w, y + d - h, x + w, y + d + h, x - w, y + d + h, cc, cc, cc, cc); else G.Quad(ref G.cresc, x - w, y + d + h, x + w, y + d + h, x + w, y + d - h, x - w, y + d - h, cc, cc, cc, cc);
            }
            // fecho da nota longa: o aro se fecha sobre o receptor
            a = fecT[l] / .32f; if (a < 1) { float k = 1 - a, s = 1.0f + .9f * k * k; G.Spr(ref G.onda, x, y, LW * s, LW * .5f * s, G.C(Col.Mix(lc, cW, .5f), Math.Min(1, a * 4) * Math.Min(1, k * 2), 1)); G.Spr(ref G.solda, x, y - 3, 250 * k + 60, 54 * k, G.C(Col.Mix(lc, cW, .7f), k, 1)); }
            // frase completa: a onda azul corre de receptor em receptor
            a = fraT[l] / .42f; if (a >= 0 && a < 1 && jogo) { float k = 1 - a, s = 1 + .5f * a; G.Spr(ref G.onda, x, y, LW * s, LW * .5f * s, G.C(cSp, k, 1)); G.Spr(ref G.glow, x, y, 190, 110, G.C(cSp, .55f * k * k, 1)); }
        }
        if (jogo && ligaT < .5f) { float q = ligaT / .5f, k = 1 - q, s = 180 + 860 * (1 - k * k); G.Spr(ref G.onda, cx, hitY, s, s * .27f, G.C(cSp, .75f * k, 1)); }
        if (jogo && quebT < .4f) { float k = 1 - quebT / .4f; G.Spr(ref G.solda, cx, hitY, hw * 2 * (1.1f - .2f * k), 26, G.C(cRed, .7f * k * k)); }
        for (int i = 0; i < part.Length; i++) if (part[i].life > 0) DrawPt(ref part[i]);
    }
    static void DrawPt(ref Pt p)
    {
        float k = p.life / p.max, v = (float)Math.Sqrt(p.vx * p.vx + p.vy * p.vy) + 1, ux = p.vx / v, uy = p.vy / v; uint u;
        if (p.c == 7) u = G.C(Col.Mix(new Col(.30f, .25f, .24f), new Col(.62f, .50f, .45f), k), Math.Min(1, k * 2) * .9f);
        else { Col b = p.c == 5 ? cSp : p.c == 6 ? cHot : Col.Mix(G.lane[p.c], cHot, .25f); b = k > .6f ? Col.Mix(b, cW, (k - .6f) * 2) : p.c == 5 ? b : Col.Mix(cRed, b, k / .6f); u = G.C(b, Math.Min(1, k * 1.8f), 1); }   // branca, cor, vermelha: metal esfriando
        float w = p.sz * (.20f + .20f * k), c = Math.Max(p.sz * 1.1f, Math.Min(66, v * .085f)), hx = p.x + ux * w, hy = p.y + uy * w, tx = hx - ux * c, ty = hy - uy * c, nx = -uy * w, ny = ux * w;
        G.Quad(ref G.fagulha, hx - nx, hy - ny, hx + nx, hy + ny, tx + nx, ty + ny, tx - nx, ty - ny, u, u, u, u);
    }
    static void DrawTrilhos(float hw)
    {
        // especial ligado: fogo azul nas bordas da pista, que baixa e bate devagar (2 por segundo) quando está acabando
        if (spK > .02f)
        {
            bool fim = sp && energy < .14f; float f = spK * (fim ? .45f + .4f * Osc(12.5f, 0) : 1); int n = efeitos == 0 ? 0 : efeitos == 1 ? 5 : 9; float z = .86f;
            for (int i = 0; i < n; i++)
            {
                for (int s = -1; s <= 1; s += 2) { float os = Osc(13 + i % 3 * 4, i * 1.9f + s), x = cx + s * hw / z, y = ZY(z) + 5 / z, h = (fim ? 54 : 84) / z * (.65f + .5f * os), a = f * Fade(z); Chama(x, y, 40 / z, h, s * 9 / z, G.C(cSp, .62f * a, 1)); Chama(x, y, 20 / z, h * .55f, s * 4 / z, G.C(cW, .55f * a, 1)); }
                z *= efeitos == 1 ? 1.38f : 1.19f;
            }
            for (int s = -1; s <= 1; s += 2) G.Line(cx + s * hw / 4.2f, ZY(4.2f), cx + s * hw / .82f, ZY(.82f), 5, 22, 0, G.C(cSp, .34f * f, 1));
        }
        // pulsos que sobem pelos trilhos
        for (int i = 0; i < 4; i++)
        {
            float q = pulT[i] / .55f; if (q < 0 || q >= 1) continue; float z = .84f * (float)Math.Pow(5.6, q), zb = Math.Max(.82f, z / 1.5f), a = Math.Min(1, (1 - q) * 2.2f), y = ZY(z), yb = ZY(zb); Col c = pulC[i];
            for (int s = -1; s <= 1; s += 2)
            {
                float x = cx + s * hw / z, xb = cx + s * hw / zb; G.Line(x, y, xb, yb, 14 / z, 14 / zb, G.C(c, a * .8f, 1), 0); G.Line(x, y, xb, yb, 5 / z, 5 / zb, G.C(cW, a * .6f, 1), 0); G.Spr(ref G.glow, x, y, 190 / z, 150 / z, G.C(c, a * .9f, 1));
            }
            if (pulL[i]) G.Spr(ref G.solda, cx, y, 2 * hw / z, 24 / z, G.C(c, a * .6f, 1));
        }
    }
    static void DrawAviso()
    {
        // junto da trilha, abaixo do receptor: as notas chegam por cima
        for (int l = 0; l < 5; l++)
        {
            float t = avT[l], d = avK[l] == 0 ? .42f : .5f; if (t >= d) continue; float a = Math.Min(1, (d - t) / .16f), x = LX(l, .97f), y = hitY + 42 - 5 * Math.Max(0, 1 - t / .06f);
            if (avK[l] == 0) G.Text(G.small, "PERFEITO", x, y, .84f, G.C(sp ? cSp : cHot, a), 1);
            else if (avK[l] == 1) G.Text(G.small, batCedo[l] ? "BOM, cedo" : "BOM, tarde", x, y, .78f, G.C(cW, .85f * a), 1);
            else G.Text(G.small, avK[l] == 2 ? "PERDEU" : "FORA", x, y, .74f, G.C(Col.Mix(cRed, cDim, .4f), .8f * a), 1);
        }
        // anúncio curto no céu, acima do fim da pista
        float D = anK == 4 || anK == 5 ? 1.25f : 1.0f; if (anT >= D) return;
        {
            float a = Math.Min(1, anT / .06f) * Math.Min(1, (D - anT) / .3f), k = 1 + .22f * Math.Max(0, 1 - anT / .13f), y = 176; Col c = anK == 4 ? cHot : anK == 2 ? cDim : cSp;
            if (anK == 2) { G.Text(G.small, tb.Z().S("Parou em ").I(anV), cx, y + 10, 1, G.C(c, .9f * a), 1); return; }
            float w = anK == 1 ? 380 : 520; G.Spr(ref G.glow, cx, y + 12, w, 130, G.C(anK == 4 ? cOr : cSp, .34f * a, 1)); G.Spr(ref G.solda, cx, y + 50, w * (.5f + .5f * Math.Min(1, anT / .2f)), 16, G.C(c, .9f * a, 1));
            if (anK == 4) { G.Text(G.med, tb.Z().I(anV).S(" SEGUIDAS"), cx, y - 22 * k + 14, k, G.C(cHot, a), 1); }
            else G.Text(G.med, anK == 1 ? "FRASE COMPLETA" : anK == 3 ? "ESPECIAL PRONTO" : "ESPECIAL!", cx, y - 22 * k + 14, k * (anK == 1 ? .66f : .86f), G.C(Col.Mix(cSp, cW, .3f), a), 1);
        }
    }
}
