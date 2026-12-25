// Sprites da pista, receptores e fundo.
using System;
using System.Collections.Generic;

static unsafe partial class G
{
    public static Reg chapa, trilho, trilhoLuz, risca, recepCor, tecla, teclaLuz;
    static float Hs(int x, int y, int s) { uint h = (uint)(x * 374761393 + y * 668265263 + s * 1274126177); h = (h ^ (h >> 13)) * 1274126177u; h ^= h >> 16; return (h & 0xFFFFFF) / 16777216f; }
    static int Md(int a, int b) { a %= b; return a < 0 ? a + b : a; }
    static float Lerp(float a, float b, float t) { return a + (b - a) * t; }
    static float Vn(float x, float y, int s)
    {
        int ix = (int)Math.Floor(x), iy = (int)Math.Floor(y); float fx = x - ix, fy = y - iy; fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy);
        return Lerp(Lerp(Hs(ix, iy, s), Hs(ix + 1, iy, s), fx), Lerp(Hs(ix, iy + 1, s), Hs(ix + 1, iy + 1, s), fx), fy);
    }
    static float Fbm(float x, float y, int s, int oct) { float v = 0, a = .5f, n = 0; for (int i = 0; i < oct; i++) { v += a * Vn(x, y, s + i); n += a; a *= .5f; x = x * 2.03f + 7.1f; y = y * 2.03f + 3.7f; } return v / n; }
    static float Caixa(float x, float y, float hx, float hy, float r) { float qx = Math.Abs(x) - hx + r, qy = Math.Abs(y) - hy + r, mx = Math.Max(qx, 0), my = Math.Max(qy, 0); return (float)Math.Sqrt(mx * mx + my * my) + Math.Min(Math.Max(qx, qy), 0) - r; }

    static void ArtePista()
    {
        // chapa de ferro batido: um ladrilho por trilha, emenda perfeita na vertical, com 8 px de sobra em volta (miolo de 144 x 160)
        const int NX = 5, NY = 14;
        chapa = Bake(160, 176, (float x, float y, out float r, out float g, out float b, out float a) =>
        {
            float u = x * 160 / 144, v = (y * 176 / 160 + 1) / 2; float px = (u + 1) / 2 * NX, py = v * NY; int ix = (int)Math.Floor(px), iy = (int)Math.Floor(py);
            float d1 = 9, d2 = 9, ox = 0, oy = 0, hc = 0;
            for (int j = -1; j <= 1; j++) for (int i = -1; i <= 1; i++)
                {
                    int cxi = ix + i, cyi = iy + j, wy = Md(cyi, NY); float qx = px - (cxi + .15f + .7f * Hs(cxi, wy, 3)), qy = py - (cyi + .15f + .7f * Hs(cxi, wy, 7)), d = (float)Math.Sqrt(qx * qx + qy * qy);
                    if (d < d1) { d2 = d1; d1 = d; ox = qx; oy = qy; hc = Hs(cxi, wy, 11); } else if (d < d2) d2 = d;
                }
            float bojo = Sm(0, .34f, d2 - d1), bx = ox * 2.6f - .10f, by_ = (oy - .20f) * 2.8f, k = .295f + bojo * (.15f * oy - .03f * ox + .045f * (hc - .5f)) + .11f * bojo * Math.Max(0, 1 - bx * bx - by_ * by_) + .035f * (1 - bojo);
            k += (Hs((int)((x + 1) * 160), (int)((v - (float)Math.Floor(v)) * 320), 5) - .5f) * .05f;
            float e = Math.Abs(u); k *= 1 - .78f * Sm(.93f, .985f, e); k += .13f * Sm(.85f, .91f, e) * (1 - Sm(.92f, .95f, e));   // chanfro junto da divisória
            r = k; g = k * .955f; b = k * .97f; a = 1;
        });
        { float m = 8f / AS; chapa.u0 += m; chapa.u1 -= m; chapa.v0 += m; chapa.v1 -= m; }
        // trilhos: só a seção transversal (x), -1 é o lado de fora
        trilho = Bake(64, 16, (float x, float y, out float r, out float g, out float b, out float a) =>
        {
            a = Sm(-1, -.88f, x) * (1 - Sm(.88f, 1, x)); float k = .13f;
            k += .42f * Sm(-.86f, -.74f, x) * (1 - Sm(-.70f, -.52f, x)); k += .16f * Sm(-.6f, -.3f, x) * (1 - Sm(-.28f, -.2f, x));
            k += .26f * Sm(.24f, .34f, x) * (1 - Sm(.40f, .62f, x)); k *= 1 - .85f * Sm(-.26f, -.16f, x) * (1 - Sm(.14f, .24f, x));
            r = k * a; g = k * .93f * a; b = k * .92f * a;
        });
        trilhoLuz = Bake(64, 16, (float x, float y, out float r, out float g, out float b, out float a) =>
        { float d = Math.Abs(x), v = Math.Max(0, 1 - d); r = g = b = a = Math.Min(1, (1 - Sm(.09f, .21f, d)) + .30f * v * v * v); });
        risca = Bake(16, 32, (float x, float y, out float r, out float g, out float b, out float a) =>
        { float c = 1 - Sm(.18f, .42f, Math.Abs(y + .22f)), s = 1 - Sm(.15f, .5f, Math.Abs(y - .42f)); a = Math.Max(c, s * .7f); r = g = b = c; });
        trilho.v0 = trilho.v1 = (trilho.v0 + trilho.v1) / 2; trilhoLuz.v0 = trilhoLuz.v1 = (trilhoLuz.v0 + trilhoLuz.v1) / 2; risca.u0 = risca.u1 = (risca.u0 + risca.u1) / 2;

        // receptor: colar de ferro (fixo), aro na cor da trilha e pistão que afunda
        recep = Bake(256, 128, (float x, float y, out float r, out float g, out float b, out float a) =>
        {
            float d = (float)Math.Sqrt(x * x + y * y), ny = d > .01f ? y / d : 0, nx = d > .01f ? x / d : 0; a = 1 - Sm(.95f, .985f, d);
            float k = .035f; float ch = Sm(.60f, .63f, d), f = Sm(.70f, .74f, d), o = Sm(.86f, .90f, d);
            k = Lerp(k, .10f + .16f * Math.Max(0, ny), ch);                                   // parede de dentro
            k = Lerp(k, .27f - .10f * ny + .05f * nx * nx + .025f * (float)Math.Sin(d * 190), f);   // face escovada
            k = Lerp(k, .24f - .34f * ny, o); if (k < .05f) k = .05f;                                // chanfro de fora
            float mk = Sm(.725f, .75f, d) * (1 - Sm(.95f, .97f, d)) * (1 - Sm(.06f, .09f, Math.Abs(y + .06f))); // marcas na altura exata do acerto
            r = Lerp(k, 1, mk) * a; g = Lerp(k * .95f, .86f, mk) * a; b = Lerp(k * .94f, .66f, mk) * a;
        });
        recepCor = Bake(192, 96, (float x, float y, out float r, out float g, out float b, out float a) =>
        { float d = (float)Math.Sqrt(x * x + y * y), v = 1 - Sm(.025f, .06f, Math.Abs(d - .665f)), h = Math.Max(0, 1 - Math.Abs(d - .665f) / .20f); a = Math.Min(1, v + .28f * h * h); r = g = b = a; });
        recepIn = Bake(192, 96, (float x, float y, out float r, out float g, out float b, out float a) =>
        {
            float d = (float)Math.Sqrt(x * x + y * y); a = 1 - Sm(.88f, .96f, d); float br = Sm(.66f, .74f, d), k = Lerp(.62f - .22f * y, .74f - .36f * y, br); k *= 1 - .35f * Sm(.60f, .66f, d) * (1 - br);
            float dx = x / .55f, dy = (y + .36f) / .20f; k += .22f * Math.Max(0, 1 - dx * dx - dy * dy); r = g = b = Math.Min(1, k) * a;
        });
        // tecla em relevo (112 x 104): corpo, face chanfrada e aro que recebe a cor da trilha
        tecla = Bake(112, 104, (float x, float y, out float r, out float g, out float b, out float a) =>
        {
            float px = x * 56, py = y * 52, corpo = Caixa(px, py, 52, 48, 15), face = Caixa(px, py + 6, 43, 36, 10); a = 1 - Sm(-1, 1, corpo);
            float k = .13f + .10f * Sm(-48, 0, -py) + .20f * (1 - Sm(0, 3, Math.Abs(corpo + 3))) * Sm(10, -50, py); if (py > 34) k *= .6f;
            float fc = 1 - Sm(-1, 1, face), kf = .175f - .055f * (py / 40) + .018f * (Hs((int)(px + 60), (int)(py * .25f + 60), 9) - .5f) * 2; k = Lerp(k, kf, fc); k -= .06f * (1 - Sm(0, 2.5f, Math.Abs(face))) ;
            r = k * a; g = k * .94f * a; b = k * .95f * a;
        });
        teclaLuz = Bake(112, 104, (float x, float y, out float r, out float g, out float b, out float a) =>
        { float f = Caixa(x * 56, y * 52 + 6, 43, 36, 10), v = 1 - Sm(.6f, 2.2f, Math.Abs(f)); if (f < 0) v += .16f * Sm(-26, 0, f); r = g = b = a = Math.Min(1, v); });
    }

    // Fundição no horizonte: chaminés em fração da largura e da altura (Embers anima o fogo das bocas).
    public static readonly float[] chamX = { .775f, .806f, .868f }, chamY = { .690f, .655f, .712f };
    static void BuildBg()
    {
        int w = W_, h = H_; byte[] d = new byte[w * h * 4]; float asp = (float)w / h;
        // relevo: do mais longe ao mais perto
        const int NR = 4; float[][] rg = new float[NR][]; float[] by = { .700f, .765f, .835f, .925f }, am = { .15f, .11f, .070f, .075f }, fq = { 2.6f, 2.1f, 2.4f, 1.7f };
        for (int i = 0; i < NR; i++)
        {
            rg[i] = new float[w];
            for (int x = 0; x < w; x++) { float q = (float)x / h * fq[i] + i * 13.7f, n = 1 - Math.Abs(2 * Fbm(q, i * 5.3f, 40 + i * 9, 6) - 1); n = i < 2 ? n * n : Sm(.22f, .80f, Fbm(q, 1, 90 + i, 6)); rg[i][x] = by[i] - am[i] * (n - .45f); }
        }
        // prédios e chaminés na terceira serra
        float[] casa = { .752f, .022f, .775f, .790f, .030f, .757f, .838f, .026f, .770f, .886f, .020f, .783f, .915f, .016f, .796f };
        float[] g3 = rg[2];
        for (int x = 0; x < w; x++) { float u = Math.Abs((float)x / w - .835f); g3[x] = Lerp(g3[x], .812f + .10f * u + .006f * (Fbm((float)x / h * 9, 3, 260, 4) - .5f), 1 - Sm(.10f, .30f, u)); }   // morro da fundição
        for (int i = 0; i < casa.Length; i += 3) for (int x = 0; x < w; x++) { float u = (float)x / w - casa[i]; if (Math.Abs(u) < casa[i + 1]) g3[x] = Math.Min(g3[x], casa[i + 2] + (i % 2 == 0 ? .010f * (u / casa[i + 1] + 1) : .014f * Math.Abs(u / casa[i + 1]))); }
        for (int i = 0; i < 3; i++) for (int x = 0; x < w; x++) { float u = Math.Abs((float)x / w - chamX[i]) * asp, bw = .0065f; if (u < bw * 1.35f) g3[x] = Math.Min(g3[x], chamY[i] + (u < bw ? .012f : 0)); }
        // fumaça e nuvens em baixa resolução, interpoladas
        const int S = 8; int fw = w / S + 3, fh = h / S + 3; float[] fu = new float[fw * fh];
        System.Threading.Tasks.Parallel.For(0, fh, y =>
        {
            for (int x = 0; x < fw; x++)
            {
                float X = (float)x * S / h, Y = (float)y * S / h, wx = Fbm(X * 1.3f, Y * 3, 200, 3); float n = Fbm(X * 1.5f + wx * 1.2f, Y * 5.2f + wx * .9f, 210, 5); float s = Sm(.44f, .74f, n);
                for (int i = 0; i < 3; i++) { float up = chamY[i] - Y; if (up > 0 && up < .42f) { float cx = chamX[i] * asp + up * up * 1.1f + (Fbm(up * 9, i * 3, 230, 3) - .5f) * up * .5f, wd = .010f + up * .16f, q = (X - cx) / wd; s += (float)Math.Exp(-q * q) * .75f * (1 - up / .42f) * (.45f + .9f * Fbm(X * 14, Y * 14, 240, 3)); } }
                fu[y * fw + x] = s;
            }
        });
        System.Threading.Tasks.Parallel.For(0, h, y =>
        {
            float v = (float)y / h, heat = Sm(.20f, .80f, v), fy = (float)y / S; int iy = (int)fy; fy -= iy; float ht2 = heat * heat, px1 = 1f / h;
            for (int x = 0; x < w; x++)
            {
                float u = (float)x / w, fx = (float)x / S; int ix = (int)fx, q = iy * fw + ix; fx -= ix;
                float s = Lerp(Lerp(fu[q], fu[q + 1], fx), Lerp(fu[q + fw], fu[q + fw + 1], fx), fy), lado = u - .62f, gl = ht2 * (1.06f - 1.05f * lado * lado);
                float r = .020f + .34f * gl, g = .019f + .115f * gl * gl, b = .040f + .030f * heat * (1 - .7f * heat);
                // nuvens: escuras no alto, acesas por baixo perto do horizonte
                r += s * (.020f + .20f * gl * heat); g += s * (.014f + .070f * gl * gl); b += s * (.022f + .012f * heat);
                if (v < .55f)
                {
                    int cs = Math.Max(10, h / 46), gx = x / cs, gy = y / cs; float p = Hs(gx, gy, 300);
                    if (p > .60f) { float sx = (gx + .15f + .7f * Hs(gx, gy, 301)) * cs, sy = (gy + .15f + .7f * Hs(gx, gy, 302)) * cs, rd = (p > .97f ? 1.5f : .95f) * h / 1080f, dd = (float)Math.Sqrt((x - sx) * (x - sx) + (y - sy) * (y - sy)), k = Math.Max(0, 1 - dd / (rd + .6f)) * (.10f + .9f * (p - .6f)) * (1 - v / .55f) * Math.Max(0, 1 - s * 1.3f); r += k * .95f; g += k * .88f; b += k; }
                }
                for (int i = 0; i < NR; i++)
                {
                    float up = v - rg[i][x], m = up * h + .5f; if (m <= 0) continue; if (m > 1) m = 1;
                    float lr, lg, lb, nev = Sm(0, .10f, up), rim = Math.Max(0, 1 - up / (px1 * 3.5f)) * (.75f + .5f * Hs(x / 3, i, 77));
                    if (i == 0) { lr = .150f + .16f * nev; lg = .046f + .050f * nev; lb = .038f + .012f * nev; rim *= .10f; }
                    else if (i == 1) { lr = .082f + .13f * nev; lg = .027f + .036f * nev; lb = .030f + .008f * nev; rim *= .13f; }
                    else if (i == 2) { lr = .036f + .050f * nev; lg = .015f + .013f * nev; lb = .020f + .004f * nev; rim *= .16f; }
                    else { float e = Sm(0, .09f, up); lr = .021f - .008f * e; lg = .011f - .004f * e; lb = .016f - .005f * e; rim *= .10f; }
                    rim *= .35f + .65f * Math.Max(0, 1 - 1.6f * lado * lado); r += (lr + rim - r) * m; g += (lg + rim * .36f - g) * m; b += (lb + rim * .10f - b) * m;
                }
                float nz = (Hs(x, y, 400) - .5f) / 255f * 1.5f; int o = (y * w + x) * 4; d[o] = B8(r + nz); d[o + 1] = B8(g + nz); d[o + 2] = B8(b + nz); d[o + 3] = 255;
            }
        });
        // janelas acesas da fundição
        for (int i = 0; i < casa.Length; i += 3) for (int j = 0; j < 5; j++) if (Hs(i, j, 500) > .35f)
                {
                    int jw = Math.Max(2, h / 300), jh = Math.Max(3, h / 210), x0 = (int)((casa[i] + casa[i + 1] * (-.7f + .35f * j)) * w), y0 = (int)((casa[i + 2] + .024f + .012f * (j & 1)) * h); float k = .55f + .45f * Hs(i, j, 501);
                    for (int y = y0; y < y0 + jh && y < h; y++) for (int x = x0; x < x0 + jw && x < w; x++) if ((float)y / h < rg[3][x]) { int o = (y * w + x) * 4; d[o] = B8(.95f * k); d[o + 1] = B8(.50f * k); d[o + 2] = B8(.16f * k); }
                }
        uint t; if (bgTex != 0) { t = bgTex; GL.glDeleteTextures(1, &t); }
        GL.glGenTextures(1, &t); bgTex = t; GL.glBindTexture(0x0DE1, t);
        GL.glTexParameteri(0x0DE1, 0x2800, 0x2600); GL.glTexParameteri(0x0DE1, 0x2801, 0x2600);
        GL.glTexParameteri(0x0DE1, 0x2802, 0x812F); GL.glTexParameteri(0x0DE1, 0x2803, 0x812F);
        fixed (byte* p = d) GL.glTexImage2D(0x0DE1, 0, 0x8058, w, h, 0, 0x1908, 0x1401, p);
    }
}
