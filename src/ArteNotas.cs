// Sprites das notas: discos forjados, redondos como o botão (aro de metal, corpo da cor da trilha, miolo incandescente).
using System;
using System.Collections.Generic;

static unsafe partial class G
{
    public static Reg notaFria, notaGelo, notaCoroa, notaPonta, notaFita, notaSeta, notaLuz;
    const float NTopo = -.14f, NMeia = .80f, NEsp = .24f;   // centro da face de cima, meia altura da face e espessura, em unidades do sprite

    static void ArteNotas()
    {
        for (int i = 0; i < 5; i++)
        {
            Col c = lane[i];
            gem[i] = Bake(224, 126, (float x, float y, out float r, out float g, out float b, out float a) => Gem(x, y, c, false, out r, out g, out b, out a));
        }
        notaFria = Bake(224, 126, (float x, float y, out float r, out float g, out float b, out float a) => Gem(x, y, new Col(.30f, .28f, .28f), true, out r, out g, out b, out a));
        gem[5] = notaFria;
        // aro de gelo por cima da nota: frase especial e especial ligado
        notaGelo = Bake(224, 126, (float x, float y, out float r, out float g, out float b, out float a) =>
        {
            float fy = (y - NTopo) / NMeia, d = Ling(x, fy), v = Sm(.82f, .85f, d) * (1 - Sm(.965f, 1f, d));
            float q = Faceta(x, fy), s = y > NTopo ? Lado(x, y) : 9; float w = (1 - Sm(.965f, 1f, s)) * Sm(.97f, 1f, d);
            float k = .62f + .42f * q; Col c = Col.Mix(new Col(.16f, .52f, .72f), new Col(.90f, 1f, 1f), k);
            float u = (y - NTopo - Beira(x)) / NEsp; Col e = Col.Mix(new Col(.30f, .74f, .92f), new Col(.05f, .20f, .32f), Sm(0f, 1f, u));
            r = c.r * v + e.r * w; g = c.g * v + e.g * w; b = c.b * v + e.b * w; a = Math.Min(1, v + w);
        });
        // cristais atrás da nota da frase
        notaCoroa = Bake(160, 64, (float x, float y, out float r, out float g, out float b, out float a) =>
        {
            r = g = b = a = 0; float h = (1 - y) * .5f;
            for (int i = -1; i <= 1; i++)
            {   // três lascas grossas, a do meio mais alta
                float alt = i == 0 ? .97f : .72f, px = x - i * .50f - i * .14f * h, lg = (i == 0 ? .27f : .24f) * Math.Min(1, (alt - h) / (alt * .62f)); if (h >= alt) continue;
                float v = 1 - Sm(lg - .03f, lg, Math.Abs(px)); if (v <= a) continue;
                float k = (px < -.02f ? 1.02f : .50f) * (.62f + .38f * h / alt); r = .60f * k * v; g = .92f * k * v; b = Math.Min(1, 1.10f * k) * v; a = v;
            }
        });
        // fim da nota longa: travessa de metal
        notaPonta = Bake(96, 32, (float x, float y, out float r, out float g, out float b, out float a) =>
        {
            float d = Math.Max(Math.Abs(y) / .86f, (Math.Abs(x) + .06f * Math.Abs(y)) / .95f); a = 1 - Sm(.90f, 1f, d);
            float n = 1 - Sm(.45f, .65f, Math.Abs(y)); float k = (.62f - .30f * y) * (1 - n) + n; r = g = b = k * a;
        });
        // corpo da nota longa: dois filetes e o veio quente no meio (só o perfil da largura importa)
        notaFita = Bake(64, 32, (float x, float y, out float r, out float g, out float b, out float a) =>
        {
            float q = Math.Abs(x); a = 1 - Sm(.86f, .98f, q); float fil = Sm(.58f, .68f, q), veio = 1 - Sm(.10f, .42f, q);
            r = g = b = a * Math.Min(1, .30f + .68f * fil + .42f * veio);
        });
        notaFita.v0 = notaFita.v1 = (notaFita.v0 + notaFita.v1) / 2;
        // luz do corpo: mesmo recorte sem emenda entre os trechos
        notaLuz = Bake(32, 32, (float x, float y, out float r, out float g, out float b, out float a) => { float v = Math.Max(0, 1 - Math.Abs(x)); r = g = b = a = v * v * (3 - 2 * v); });
        notaLuz.v0 = notaLuz.v1 = (notaLuz.v0 + notaLuz.v1) / 2;
        // marca que corre pelo corpo, apontando para a linha
        notaSeta = Bake(64, 48, (float x, float y, out float r, out float g, out float b, out float a) =>
        { float d = Math.Abs(y - .42f + .85f * Math.Abs(x)); float v = (1 - Sm(.14f, .34f, d)) * (1 - Sm(.70f, .92f, Math.Abs(x))); r = g = b = a = v; });
    }

    /// Distância à borda do disco: 0 no centro, 1 na borda.
    static float Ling(float x, float fy) { return (float)Math.Sqrt(x * x + fy * fy) / .95f; }
    static float Lado(float x, float y) { float s = y - NTopo; s = s < 0 ? 0 : s > NEsp ? NEsp : s; return Ling(x, (y - NTopo - s) / NMeia); }
    /// altura da beira da frente da face de cima, a partir do centro
    static float Beira(float x) { float q = x / .95f; q = 1 - q * q; return q <= 0 ? 0 : (float)Math.Sqrt(q) * .95f * NMeia; }
    /// luz que cada ponto do aro recebe: clara em cima e à esquerda
    static float Faceta(float x, float fy) { float n = Math.Max(.05f, (float)Math.Sqrt(x * x + fy * fy)); return .22f - .66f * fy / n - .20f * x / n; }
    // Nota: disco saído da forja.
    static void Gem(float x, float y, Col c, bool fria, out float r, out float g, out float b, out float a)
    {
        float fy = (y - NTopo) / NMeia, d = Ling(x, fy);
        a = 1 - Sm(.965f, 1f, Math.Min(d, Lado(x, y)));
        // lateral: ferro escuro com um veio aceso
        float u = (y - NTopo - Beira(x)) / NEsp, qx = Sm(.60f, .72f, Math.Abs(x)), sh = .40f - .12f * qx;
        Col k = Col.Mix(new Col(c.r * sh + .05f, c.g * sh + .04f, c.b * sh + .04f), new Col(.07f, .055f, .06f), Sm(.35f, 1f, u));
        if (!fria) { float v = 1 - Math.Abs(u - .40f) / .22f; if (v > 0) k = Col.Mix(k, Col.Mix(c, new Col(1, .95f, .8f), .25f), v * v * (.85f - .35f * qx)); }
        // aro de metal martelado
        float f = Faceta(x, fy), mt = .035f * (float)(Math.Sin(x * 31 + fy * 5) * Math.Sin(fy * 9 - x * 17)), l = .60f + .36f * f + mt;
        Col aro = fria ? new Col(l * .42f, l * .40f, l * .40f) : new Col(l * 1.02f, l * .97f, l * .92f);
        k = Col.Mix(k, aro, 1 - Sm(.965f, .995f, d));
        k = Col.Mix(k, new Col(c.r * .16f, c.g * .16f, c.b * .16f), 1 - Sm(.84f, .865f, d));
        // corpo facetado na cor da trilha
        float lc = .90f + .20f * f; Col corpo = new Col(c.r * lc, c.g * lc, c.b * lc); if (f > .5f) corpo = Col.Mix(corpo, new Col(1, 1, 1), (f - .5f) * .35f);
        k = Col.Mix(k, corpo, 1 - Sm(.80f, .825f, d));
        // rebaixo do miolo
        float reb = 1 - Sm(.42f, .46f, d);
        if (fria)
        {
            k = Col.Mix(k, new Col(.10f, .09f, .09f), reb * .75f); float tr = Math.Abs(x * .9f + fy * .16f + .07f * (float)Math.Sin(fy * 11)); k = Col.Mix(k, new Col(.03f, .025f, .03f), (1 - Sm(.015f, .04f, tr)) * (1 - Sm(.80f, .95f, d)));
        }
        else
        {
            k = Col.Mix(k, new Col(c.r * .34f, c.g * .34f, c.b * .34f), reb);
            k = Col.Mix(k, Col.Mix(new Col(1, 1, .95f), c, .05f + .40f * Sm(.08f, .34f, d)), 1 - Sm(.30f, .35f, d));
        }
        r = Math.Min(1, k.r) * a; g = Math.Min(1, k.g) * a; b = Math.Min(1, k.b) * a;
    }
}
