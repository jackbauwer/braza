// Sprites do placar e resultado.
using System;
using System.Collections.Generic;

static unsafe partial class G
{
    public static Reg hudChapa, hudContorno, hudLing, hudTubo, hudNucleo, hudSelo, hudAro;
    /// distância em px até a borda de uma chapa de cantos cortados (hw, hh: meia largura e altura; c: corte)
    static float Corte(float x, float y, float hw, float hh, float c)
    { x = Math.Abs(x) * hw; y = Math.Abs(y) * hh; return Math.Min(Math.Min(hw - x, hh - y), (hw + hh - c - x - y) * .7071f); }
    static void ArteHud()
    {
        // chapa de ferro (desenhada em 9 partes por Chapa)
        hudChapa = Bake(96, 96, (float x, float y, out float r, out float g, out float b, out float a) =>
        {
            float d = Corte(x, y, 47, 47, 18); a = Sm(0, 1.2f, d);
            float l = .062f + .025f * (1 - y) * .5f;                               // miolo escuro
            float bis = Sm(0, 1, d) * (1 - Sm(3.5f, 5, d)); l += bis * (.20f - .15f * y);  // bisel: claro em cima
            l *= 1 - .75f * Sm(4.5f, 6, d) * (1 - Sm(7, 9, d));                        // sulco
            r = l * 1.12f * a; g = l * .96f * a; b = l * a;
        });
        hudContorno = Bake(96, 96, (float x, float y, out float r, out float g, out float b, out float a) =>
        { float d = Corte(x, y, 47, 47, 18), q = (d - 6.5f) / 2.2f, h = (d - 7) / 9; float v = (float)(Math.Exp(-q * q) + .35 * Math.Exp(-h * h)) * Sm(0, 2, d); r = g = b = a = Math.Min(1, v); });
        // lingote em tons de cinza: a cor vem de quem desenha
        hudLing = Bake(56, 40, (float x, float y, out float r, out float g, out float b, out float a) =>
        { float d = Corte(x, y, 27, 19, 7); a = Sm(0, 1.4f, d); float v = .78f - .14f * y; float bi = 1 - Sm(3, 6, d); v += bi * (y < 0 ? .30f : -.32f) * Math.Abs(y); v += .16f * (1 - Sm(0, .8f, Math.Abs(y + .12f))) * (1 - Sm(.3f, .9f, Math.Abs(x))); v = Math.Max(.12f, Math.Min(1, v)); r = g = b = v * a; });
        // moldura do medidor do especial
        hudTubo = Bake(40, 256, (float x, float y, out float r, out float g, out float b, out float a) =>
        {
            float d = Corte(x, y, 19.5f, 127.5f, 10); a = Sm(0, 1.2f, d); float s = Sm(6, 7.5f, d), l = .20f - .16f * x; l *= .7f + .3f * Sm(0, 3, d); l += .16f * (float)Math.Exp(-(d - 2.4f) * (d - 2.4f));
            r = (l * 1.05f * (1 - s) + .018f * s) * a; g = (l * (1 - s) + .035f * s) * a; b = (l * 1.06f * (1 - s) + .052f * s) * a;
        });
        // cristal da têmpera: facetas em cinza
        hudNucleo = Bake(76, 100, (float x, float y, out float r, out float g, out float b, out float a) =>
        {
            float ax = Math.Abs(x), ay = Math.Abs(y), e = 1 - ax * .98f - ay * .98f; a = Sm(0, .05f, e); float k = 1 - ax * 1.9f - ay * .98f;
            float v = k > 0 ? (y < 0 ? .92f : .62f) + (x < 0 ? .08f : -.06f) : (x < 0 ? (y < 0 ? .72f : .40f) : (y < 0 ? .50f : .26f));
            v += .35f * (1 - Sm(0, .05f, Math.Abs(k))) + .3f * (1 - Sm(.03f, .10f, e)); v = Math.Min(1, v); r = g = b = v * a;
        });
        // selo do resultado: ferro batido, borda irregular
        hudSelo = Bake(250, 250, (float x, float y, out float r, out float g, out float b, out float a) =>
        {
            float d = (float)Math.Sqrt(x * x + y * y), an = (float)Math.Atan2(y, x), R = .945f + .018f * (float)Math.Sin(an * 3 + 1) + .014f * (float)Math.Sin(an * 7 + 2) + .008f * (float)Math.Sin(an * 13);
            a = 1 - Sm(R - .014f, R, d); float lz = d > .001f ? (-y * .8f - x * .5f) / d : 0;
            float l = .115f; float bi = Sm(.80f, .83f, d); l += bi * (.10f + .11f * lz * Sm(R - .10f, R, d));
            float sul = 1 - Sm(.012f, .04f, Math.Abs(d - .79f)); l *= 1 - .8f * sul; l += .10f * -lz * (1 - Sm(.01f, .03f, Math.Abs(d - .745f)));
            float m = (float)(Math.Sin(x * 17 + 3 * Math.Sin(y * 9)) * Math.Sin(y * 15 + 2 * Math.Sin(x * 11 + 1))); l += .022f * m * (1 - bi) + .018f * m * bi; l *= .72f + .28f * d;
            float da = an * 24 / 6.2832f; da = (da - (float)Math.Floor(da) - .5f) / 24 * 6.2832f * .875f; float rb = (float)Math.Sqrt(da * da + (d - .875f) * (d - .875f)); l += .16f * (1 - Sm(.012f, .022f, rb)) - .07f * (1 - Sm(.022f, .036f, rb)) * Sm(.012f, .022f, rb);
            l = Math.Max(.01f, l); r = l * 1.14f * a; g = l * .96f * a; b = l * .95f * a;
        });
        // anel de brasa do selo (luz)
        hudAro = Bake(200, 200, (float x, float y, out float r, out float g, out float b, out float a) =>
        {
            float d = (float)Math.Sqrt(x * x + y * y), an = (float)Math.Atan2(y, x), q = (d - .79f) / .016f, h = (d - .79f) / .075f;
            float v = (float)(Math.Exp(-q * q) + .42 * Math.Exp(-h * h)) * (.80f + .20f * (float)Math.Sin(an * 5 + 2 * Math.Sin(an * 3))); r = g = b = a = Math.Min(1, v * (1 - Sm(.94f, 1, d)));
        });
    }
    /// desenha um sprite em 9 partes: os cantos (k do lado do sprite) ficam com o tamanho cb na tela
    public static void Nove(ref Reg s, float x, float y, float w, float h, float cb, uint c, float k = .3f)
    {
        cb = Math.Min(cb, Math.Min(w, h) / 2); float du = (s.u1 - s.u0) * k, dv = (s.v1 - s.v0) * k;
        for (int j = 0; j < 3; j++) for (int i = 0; i < 3; i++)
            {
                Reg p = s; float x0 = i == 0 ? x : i == 1 ? x + cb : x + w - cb, x1 = i == 0 ? x + cb : i == 1 ? x + w - cb : x + w, y0 = j == 0 ? y : j == 1 ? y + cb : y + h - cb, y1 = j == 0 ? y + cb : j == 1 ? y + h - cb : y + h;
                if (x1 - x0 < .01f || y1 - y0 < .01f) continue;
                p.u0 = i == 0 ? s.u0 : i == 1 ? s.u0 + du : s.u1 - du; p.u1 = i == 0 ? s.u0 + du : i == 1 ? s.u1 - du : s.u1; p.v0 = j == 0 ? s.v0 : j == 1 ? s.v0 + dv : s.v1 - dv; p.v1 = j == 0 ? s.v0 + dv : j == 1 ? s.v1 - dv : s.v1;
                Quad(ref p, x0, y0, x1, y0, x1, y1, x0, y1, c, c, c, c);
            }
    }
}
