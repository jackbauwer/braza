// Sprites de luz e efeitos.
using System;
using System.Collections.Generic;

static unsafe partial class G
{
    public static Reg fagulha, chama, solda, onda, cresc, fumaca;
    static void ArteFx()
    {
        glow = Bake(128, 128, (float x, float y, out float r, out float g, out float b, out float a) =>
        { float d = (float)Math.Sqrt(x * x + y * y); float v = Math.Max(0, 1 - d); r = g = b = a = v * v * v; });
        spark = Bake(64, 64, (float x, float y, out float r, out float g, out float b, out float a) =>
        { float d = (float)Math.Sqrt(x * x + y * y); float v = Math.Max(0, 1 - d); r = g = b = a = Math.Min(1, v * v * 2.6f); });
        ring = Bake(192, 96, (float x, float y, out float r, out float g, out float b, out float a) =>
        { float d = (float)Math.Sqrt(x * x + y * y); float v = 1 - Math.Abs(d - .82f) / .15f; v = Math.Max(0, v); r = g = b = a = v * v; });
        halo = Bake(192, 128, (float x, float y, out float r, out float g, out float b, out float a) =>
        { float d = (float)Math.Sqrt(x * x + y * y); float v = Math.Max(0, 1 - Math.Abs(d - .6f) / .4f); r = g = b = a = v * v * v; });
        lineR = Bake(32, 8, (float x, float y, out float r, out float g, out float b, out float a) =>
        { float v = 1 - Sm(.35f, .95f, Math.Abs(x)); r = g = b = a = v; });
        // fagulha: risco com a cabeça em cima e a cauda sumindo para baixo
        fagulha = Bake(28, 96, (float x, float y, out float r, out float g, out float b, out float a) =>
        {
            float v = (y + 1) / 2, w = v < .16f ? (float)Math.Sqrt(Math.Max(0, v / .16f)) : 1 - .8f * (v - .16f) / .84f; float d = Math.Abs(x) / Math.Max(.05f, w * .9f);
            float k = Math.Max(0, 1 - d); k = Math.Min(1, k * 1.6f) * (float)Math.Pow(1 - v, 1.3) * 1.25f; r = g = b = a = Math.Min(1, k);
        });
        // labareda: língua de fogo com a base arredondada e o miolo cheio
        chama = Bake(80, 144, (float x, float y, out float r, out float g, out float b, out float a) =>
        {
            float v = (y + 1) / 2, xx = x + .16f * (float)Math.Sin(v * 5.2f) * (1 - v); float w = .86f * (float)Math.Pow(v, .95) * (float)Math.Sqrt(Math.Max(0, 1 - Math.Pow(Math.Max(0, (v - .55f) / .45f), 2.4)));
            float d = Math.Abs(xx) / Math.Max(.02f, w), k = Math.Max(0, 1 - d); k = Math.Min(1, k * 1.5f) * Sm(0, .3f, v) * (.45f + .55f * Sm(.2f, .7f, v)) * (1 - Sm(.74f, 1, v)); r = g = b = a = k;
        });
        // solda: brilho curto e largo da batida
        solda = Bake(224, 72, (float x, float y, out float r, out float g, out float b, out float a) =>
        {
            float ax = Math.Abs(x), ay = Math.Abs(y), t = Math.Max(0, 1 - ax); float fio = Math.Max(0, 1 - ay / (.05f + .30f * t * t)) * t * t; float d = (float)Math.Sqrt(x * x * 6 + y * y), m = Math.Max(0, 1 - d);
            r = g = b = a = Math.Min(1, fio + m * m * 1.6f);
        });
        // onda: aro de choque, nítido por fora e difuso por dentro
        onda = Bake(256, 128, (float x, float y, out float r, out float g, out float b, out float a) =>
        {
            float d = (float)Math.Sqrt(x * x + y * y), v = d < .88f ? Math.Max(0, 1 - (.88f - d) / .42f) : Math.Max(0, 1 - (d - .88f) / .09f); r = g = b = a = d < .88f ? v * v * v * v : v * v;
        });
        // meia-lua de cima: acerto adiantado (virada para baixo, atrasado)
        cresc = Bake(192, 96, (float x, float y, out float r, out float g, out float b, out float a) =>
        {
            float d = (float)Math.Sqrt(x * x + y * y), v = Math.Max(0, 1 - Math.Abs(d - .86f) / .11f); r = g = b = a = Math.Min(1, v * 1.5f) * Sm(.05f, .75f, -y);
        });
        fumaca = Bake(80, 80, (float x, float y, out float r, out float g, out float b, out float a) =>
        {
            double an = Math.Atan2(y, x); float d = (float)Math.Sqrt(x * x + y * y) / (.80f + .10f * (float)Math.Sin(an * 3 + 1) + .07f * (float)Math.Sin(an * 5)); float v = Math.Max(0, 1 - d); r = g = b = a = v * v * (3 - 2 * v) * .9f;
        });
    }
}