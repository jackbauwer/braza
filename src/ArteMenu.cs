// Sprites dos menus: nome do jogo em metal quente, placas, teclas e ícones. Também as contas de texto que só os menus usam.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

static unsafe partial class G
{
    public static Reg mnLogo, mnLogoLuz, mnPlaca, mnFio, mnTecla, mnChama, mnBigorna, mnVideo, mnNota, mnTocar, mnSeta, mnCartao;
    const int MNW = 660, MNH = 170;   // tamanho do nome no atlas

    static void ArteMenu()
    {
        MnNome();
        // placa com dois cantos cortados e o fio de luz que a contorna
        mnPlaca = Bake(48, 48, (float x, float y, out float r, out float g, out float b, out float a) => { r = g = b = a = 1 - Sm(-.6f, .6f, MnCorte(x, y)); });
        mnFio = Bake(48, 48, (float x, float y, out float r, out float g, out float b, out float a) => { float d = MnCorte(x, y); r = g = b = a = Sm(-2.4f, -1.4f, d) * (1 - Sm(-.6f, .6f, d)); });
        // cartão da lista, já com o fio: três partes em vez de dezoito
        mnCartao = Bake(48, 80, (float x, float y, out float r, out float g, out float b, out float a) =>
        {
            float px = x * 24, py = y * 40, d = Math.Max(Math.Max(Math.Abs(px) - 23, Math.Abs(py) - 39), Math.Max(Math.Abs(px + py) - 49, Math.Abs(px - py) - 59) * .7071f), c = 1 - Sm(-.6f, .6f, d), fio = Sm(-2.4f, -1.4f, d) * c * .55f;
            a = c * (.84f + .16f * fio); r = .097f * c + .25f * fio; g = .074f * c + .18f * fio; b = .077f * c + .145f * fio;
        });
        mnTecla = Bake(48, 48, (float x, float y, out float r, out float g, out float b, out float a) =>
        {
            float px = x * 24, py = y * 24, d = MnRedondo(px, py, 23, 23, 8); a = 1 - Sm(-.6f, .6f, d); float t = MnRedondo(px, py + 2.5f, 21, 18.5f, 7), topo = 1 - Sm(-.6f, .6f, t);
            float v = (y + 1) * .5f, fio = Sm(-2.2f, -1.2f, t) * topo, k = .115f + .135f * (1 - v) * topo - .06f * (1 - topo);
            r = (k * 1.12f + fio * (.52f - .34f * v)) * a; g = (k + fio * (.42f - .29f * v)) * a; b = (k * .97f + fio * (.34f - .24f * v)) * a;
        });
        using (GraphicsPath p = new GraphicsPath())
        {
            p.AddBezier(54, 2, 58, 26, 88, 40, 86, 68); p.AddBezier(86, 68, 85, 88, 68, 99, 50, 99); p.AddBezier(50, 99, 30, 99, 14, 86, 14, 66); p.AddBezier(14, 66, 14, 50, 24, 42, 28, 30); p.AddBezier(28, 30, 32, 38, 36, 42, 40, 42); p.AddBezier(40, 42, 46, 32, 46, 16, 54, 2); p.CloseFigure();
            p.StartFigure(); p.AddBezier(52, 56, 54, 66, 64, 70, 64, 79); p.AddBezier(64, 79, 64, 87, 58, 91, 50, 91); p.AddBezier(50, 91, 42, 91, 37, 86, 37, 78); p.AddBezier(37, 78, 37, 69, 48, 67, 52, 56); p.CloseFigure(); mnChama = MnIcone(40, 46, p);
        }
        using (GraphicsPath p = new GraphicsPath()) { MnPol(p, 0, 1, 4, 32, 30, 32, 30, 24, 97, 24, 97, 42, 76, 46, 65, 57, 65, 68, 82, 77, 82, 88, 22, 88, 22, 77, 39, 68, 39, 57, 32, 48, 16, 45); mnBigorna = MnIcone(48, 48, p); }
        using (GraphicsPath p = new GraphicsPath()) { MnPol(p, 0, 1, 12, 17, 88, 17, 96, 25, 96, 75, 88, 83, 12, 83, 4, 75, 4, 25); MnPol(p, 0, 1, 40, 33, 68, 50, 40, 67); mnVideo = MnIcone(48, 48, p); }
        using (GraphicsPath p = new GraphicsPath(FillMode.Winding)) { p.AddEllipse(12, 62, 38, 28); MnPol(p, 0, 1, 41, 10, 50, 10, 50, 76, 41, 76); MnPol(p, 0, 1, 50, 10, 86, 24, 86, 46, 50, 32); mnNota = MnIcone(48, 48, p); }
        using (GraphicsPath p = new GraphicsPath()) { MnPol(p, 0, 1, 24, 12, 88, 50, 24, 88); mnTocar = MnIcone(40, 40, p); }
        using (GraphicsPath p = new GraphicsPath()) { MnPol(p, 0, 1, 50, 20, 90, 76, 10, 76); mnSeta = MnIcone(28, 28, p); }
    }
    static float MnCorte(float x, float y)   // distância até a borda, em pixels da placa de 48
    {
        float px = x * 24, py = y * 24, d = Math.Max(Math.Abs(px), Math.Abs(py)) - 23; return Math.Max(d, Math.Max(Math.Abs(px + py) - 34, Math.Abs(px - py) - 43) * .7071f);
    }
    static float MnRedondo(float x, float y, float w, float h, float q)
    {
        float ax = Math.Abs(x) - w + q, ay = Math.Abs(y) - h + q, mx = Math.Max(ax, 0), my = Math.Max(ay, 0); return (float)Math.Sqrt(mx * mx + my * my) + Math.Min(Math.Max(ax, ay), 0) - q;
    }
    static void MnPol(GraphicsPath p, float ox, float k, params int[] c)
    {
        PointF[] q = new PointF[c.Length / 2]; for (int i = 0; i < q.Length; i++) q[i] = new PointF(ox + c[i * 2] * k, c[i * 2 + 1] * k); p.StartFigure(); p.AddPolygon(q);
    }
    /// pinta o desenho com o dobro do tamanho e devolve só a cobertura, de 0 a 1
    static float[] MnMascara(int w, int h, GraphicsPath p, float ex, float ey, float ox, float oy)
    {
        float[] m = new float[w * h];
        using (Bitmap bm = new Bitmap(w, h, PixelFormat.Format32bppArgb)) using (Graphics gr = Graphics.FromImage(bm))
        {
            gr.SmoothingMode = SmoothingMode.AntiAlias; gr.PixelOffsetMode = PixelOffsetMode.HighQuality; gr.TranslateTransform(ox, oy); gr.ScaleTransform(ex, ey); gr.FillPath(Brushes.White, p);
            BitmapData bd = bm.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            for (int y = 0; y < h; y++) { byte* q = (byte*)bd.Scan0 + y * bd.Stride; for (int x = 0; x < w; x++) m[y * w + x] = q[x * 4 + 3] / 255f; }
            bm.UnlockBits(bd);
        }
        return m;
    }
    static Reg MnIcone(int w, int h, GraphicsPath p)
    {
        int w2 = w * 2, h2 = h * 2; float[] m = MnMascara(w2, h2, p, w2 / 100f, h2 / 100f, 0, 0);
        return Bake(w, h, (float x, float y, out float r, out float g, out float b, out float a) => { r = g = b = a = m[(int)((y + 1) * h) * w2 + (int)((x + 1) * w)]; });
    }
    static float MnRuido(float x, float y)
    {
        int ix = (int)Math.Floor(x), iy = (int)Math.Floor(y); float fx = x - ix, fy = y - iy; fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy);
        float a = MnSorte(ix, iy), b = MnSorte(ix + 1, iy), c = MnSorte(ix, iy + 1), d = MnSorte(ix + 1, iy + 1); return a + (b - a) * fx + (c - a) * fy + (a - b - c + d) * fx * fy;
    }
    static float MnSorte(int x, int y) { uint h = unchecked((uint)(x * 374761393 + y * 668265263)); h = (h ^ h >> 13) * 1274126177; h ^= h >> 16; return (h & 0xFFFF) / 65535f; }

    /// BRASA: letras próprias, de cantos cortados como chapa, com bisel, carepa escura em cima e metal quente embaixo
    static void MnNome()
    {
        int w = MNW * 2, h = MNH * 2; float[] m;
        using (GraphicsPath p = new GraphicsPath())
        {
            float o = 0; MnPol(p, o, 1, 0, 0, 60, 0, 76, 14, 76, 38, 66, 50, 78, 62, 78, 86, 62, 100, 0, 100); MnPol(p, o, 1, 24, 20, 49, 20, 53, 24, 53, 36, 49, 40, 24, 40); MnPol(p, o, 1, 24, 60, 50, 60, 55, 65, 55, 75, 50, 80, 24, 80);
            o = 87; MnPol(p, o, 1, 0, 0, 62, 0, 78, 14, 78, 47, 63, 61, 82, 100, 55, 100, 38, 64, 24, 64, 24, 100, 0, 100); MnPol(p, o, 1, 24, 20, 49, 20, 54, 25, 54, 39, 49, 44, 24, 44);
            o = 169; MnA(p, o); o = 258; MnPol(p, o, 1, 14, 0, 62, 0, 76, 14, 76, 30, 52, 30, 52, 24, 48, 20, 28, 20, 24, 24, 24, 36, 28, 40, 62, 40, 76, 54, 76, 86, 62, 100, 14, 100, 0, 86, 0, 70, 24, 70, 24, 76, 28, 80, 48, 80, 52, 76, 52, 64, 48, 60, 14, 60, 0, 46, 0, 14);
            MnA(p, 337); m = MnMascara(w, h, p, 2.95f, 2.95f, (w - 423 * 2.95f) / 2, (h - 295) / 2);
        }
        float[] d = new float[w * h];   // distância até a borda da letra
        for (int i = 0; i < d.Length; i++) d[i] = m[i] > .5f ? 99 : 0;
        for (int y = 1; y < h - 1; y++) for (int x = 1; x < w - 1; x++) { int i = y * w + x; if (d[i] > 0) d[i] = Math.Min(d[i], Math.Min(Math.Min(d[i - 1], d[i - w]) + 1, Math.Min(d[i - w - 1], d[i - w + 1]) + 1.414f)); }
        for (int y = h - 2; y > 0; y--) for (int x = w - 2; x > 0; x--) { int i = y * w + x; if (d[i] > 0) d[i] = Math.Min(d[i], Math.Min(Math.Min(d[i + 1], d[i + w]) + 1, Math.Min(d[i + w + 1], d[i + w - 1]) + 1.414f)); }
        const float bis = 13;
        mnLogo = Bake(MNW, MNH, (float x, float y, out float r, out float g, out float b, out float a) =>
        {
            int ix = Math.Max(3, Math.Min(w - 4, (int)((x + 1) * MNW))), iy = Math.Max(3, Math.Min(h - 4, (int)((y + 1) * MNH))), i = iy * w + ix; a = m[i]; r = g = b = 0; if (a <= 0) return;
            float gx = Math.Min(bis, d[i + 2]) - Math.Min(bis, d[i - 2]), gy = Math.Min(bis, d[i + 2 * w]) - Math.Min(bis, d[i - 2 * w]), luz = (gx * .45f + gy * .9f) * .25f;
            float v = Math.Max(0, Math.Min(1, (iy - 22f) / 295)), n = MnRuido(ix * .017f, iy * .017f) * .55f + MnRuido(ix * .041f, iy * .041f) * .3f + MnRuido(ix * .11f, iy * .11f) * .15f;
            float q = .16f + .74f * v + (n - .5f) * .5f; q = Math.Max(0, Math.Min(1, q)); Col c = q < .4f ? Col.Mix(new Col(.46f, .07f, .035f), new Col(.93f, .24f, .06f), q / .4f) : q < .7f ? Col.Mix(new Col(.93f, .24f, .06f), new Col(1, .54f, .13f), (q - .4f) / .3f) : Col.Mix(new Col(1, .54f, .13f), new Col(1, .87f, .52f), (q - .7f) / .3f);
            float n2 = MnRuido(ix * .026f + 40, iy * .034f + 7) * .6f + MnRuido(ix * .075f + 9, iy * .075f) * .28f + MnRuido(ix * .2f, iy * .2f) * .12f, lim = .47f + .30f * v;
            float crosta = Sm(lim, lim + .05f, n2), fenda = Math.Max(0, 1 - Math.Abs(n2 - lim) / .014f); c = Col.Mix(c, new Col(.20f + .1f * n, .085f, .065f), crosta * .8f); c = Col.Mix(c, new Col(1, .66f, .22f), fenda * .6f);
            float k = Math.Max(0, -luz) * .8f, s = Math.Max(0, luz) * .34f; c = Col.Mix(c, new Col(c.r * .42f, c.g * .16f, c.b * .12f), Math.Min(1, k)); r = Math.Min(1, c.r + s) * a; g = Math.Min(1, c.g + s * .62f) * a; b = Math.Min(1, c.b + s * .34f) * a;
        });
        // a mesma forma desfocada, para a luz que pulsa por trás
        int lw = 184, lh = 68; float[] l = new float[lw * lh], t = new float[lw * lh];
        for (int y = 0; y < lh; y++) for (int x = 0; x < lw; x++) { int sx = (int)((x + .5f) / lw * w * 1.2f - w * .1f), sy = (int)((y + .5f) / lh * h * 1.75f - h * .375f); l[y * lw + x] = sx < 0 || sy < 0 || sx >= w || sy >= h ? 0 : m[sy * w + sx]; }
        for (int z = 0; z < 3; z++) { MnBorra(l, t, lw, lh, 1, 0); MnBorra(t, l, lw, lh, 0, 1); }
        mnLogoLuz = Bake(lw, lh, (float x, float y, out float r, out float g, out float b, out float a) => { float bo = Math.Max(Math.Abs(x), Math.Abs(y)); r = g = b = a = l[Math.Min(lh - 1, (int)((y + 1) * lh / 2)) * lw + Math.Min(lw - 1, (int)((x + 1) * lw / 2))] * (1 - Sm(.86f, 1, bo)); });
    }
    static void MnA(GraphicsPath p, float o) { MnPol(p, o, 1, 28, 0, 58, 0, 86, 100, 61, 100, 55, 79, 31, 79, 25, 100, 0, 100); MnPol(p, o, 1, 39, 30, 47, 30, 51, 59, 35, 59); }
    static void MnBorra(float[] a, float[] b, int w, int h, int ex, int ey)
    {
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) { float s = 0; for (int k = -4; k <= 4; k++) { int X = x + k * ex, Y = y + k * ey; if (X >= 0 && Y >= 0 && X < w && Y < h) s += a[Y * w + X]; } b[y * w + x] = s / 9; }
    }

    // ---------- desenho ----------
    static uint MnMeio(uint a, uint b, float t)
    {
        int k = (int)(t * 256); uint r = 0; for (int s = 0; s < 32; s += 8) { int p = (int)(a >> s & 255), q = (int)(b >> s & 255); r |= (uint)(p + ((q - p) * k >> 8)) << s; } return r;
    }
    /// moldura em nove partes: os cantos não esticam. q: canto na tela; f: canto na figura (0 a 0,5); a cor vai de ce, à esquerda, até cd
    public static void MnNove(ref Reg r, float x, float y, float w, float h, float q, float f, uint ce, uint cd)
    {
        q = Math.Min(q, Math.Min(w, h) / 2); float du = r.u1 - r.u0, dv = r.v1 - r.v0;
        for (int i = 0; i < 3; i++)
        {
            float xa = i == 0 ? 0 : i == 1 ? q : w - q, xb = i == 0 ? q : i == 1 ? w - q : w; if (xb - xa < .01f) continue; uint ca = MnMeio(ce, cd, xa / w), cb = MnMeio(ce, cd, xb / w); if (ca == 0 && cb == 0) continue;
            for (int j = 0; j < 3; j++)
            {
                float ya = j == 0 ? 0 : j == 1 ? q : h - q, yb = j == 0 ? q : j == 1 ? h - q : h; if (yb - ya < .01f) continue;
                Reg s = r; s.u0 = r.u0 + du * (i == 0 ? 0 : i == 1 ? f : 1 - f); s.u1 = r.u0 + du * (i == 0 ? f : i == 1 ? 1 - f : 1); s.v0 = r.v0 + dv * (j == 0 ? 0 : j == 1 ? f : 1 - f); s.v1 = r.v0 + dv * (j == 0 ? f : j == 1 ? 1 - f : 1);
                Quad(ref s, x + xa, y + ya, x + xb, y + ya, x + xb, y + yb, x + xa, y + yb, ca, cb, cb, ca);
            }
        }
    }
    /// três partes lado a lado, para figuras que já têm a altura certa
    public static void MnTres(ref Reg r, float x, float y, float w, float h, float q, float f, uint ce, uint cd)
    {
        float du = r.u1 - r.u0; q = Math.Min(q, w / 2); uint ca = MnMeio(ce, cd, q / w), cb = MnMeio(ce, cd, 1 - q / w); Reg s = r; s.u1 = r.u0 + du * f; Quad(ref s, x, y, x + q, y, x + q, y + h, x, y + h, ce, ca, ca, ce);
        s.u0 = s.u1; s.u1 = r.u1 - du * f; Quad(ref s, x + q, y, x + w - q, y, x + w - q, y + h, x + q, y + h, ca, cb, cb, ca); s.u0 = s.u1; s.u1 = r.u1; Quad(ref s, x + w - q, y, x + w, y, x + w, y + h, x + w - q, y + h, cb, cd, cd, cb);
    }
    /// fatia vertical de uma figura, de a até b (0 a 1), com uma cor em cada lado
    public static void MnFatia(ref Reg r, float x, float y, float w, float h, float a, float b, uint ca, uint cb)
    { Reg s = r; s.u0 = r.u0 + (r.u1 - r.u0) * a; s.u1 = r.u0 + (r.u1 - r.u0) * b; Quad(ref s, x + w * a, y, x + w * b, y, x + w * b, y + h, x + w * a, y + h, ca, cb, cb, ca); }
    /// seta: 0 cima, 1 direita, 2 baixo, 3 esquerda
    public static void MnSetaD(int d, float x, float y, float t, uint c)
    {
        t /= 2; float l = x - t, r = x + t, a = y - t, b = y + t;
        if (d == 0) Quad(ref mnSeta, l, a, r, a, r, b, l, b, c, c, c, c); else if (d == 1) Quad(ref mnSeta, r, a, r, b, l, b, l, a, c, c, c, c); else if (d == 2) Quad(ref mnSeta, l, b, r, b, r, a, l, a, c, c, c, c); else Quad(ref mnSeta, l, b, l, a, r, a, r, b, c, c, c, c);
    }
    public static float MnLarg(FontX f, string s, float k) { float w = 0; for (int i = 0; i < s.Length; i++) w += f.g[Idx(f, s[i])].adv; return w * k; }
    /// texto quebrado em linhas nas palavras; a última linha permitida ganha reticências. Devolve quantas linhas usou
    public static int MnParag(FontX f, string s, float x, float y, float k, uint c, float maxW, float alt, int max)
    {
        int i = 0, n = 0; fixed (char* p = s) while (i < s.Length && n < max)
            {
                while (i < s.Length && s[i] == ' ') i++; if (i >= s.Length) break;
                float w = 0; int e = i, corte = -1; while (e < s.Length) { w += f.g[Idx(f, s[e])].adv * k; if (w > maxW) break; if (s[e] == ' ') corte = e; e++; }
                if (e >= s.Length) { Text(f, p + i, s.Length - i, x, y, k, c, 0); return n + 1; }
                if (n == max - 1) { float rt = f.g[Idx(f, '…')].adv * k; w = 0; int z = i; while (z < s.Length && w + f.g[Idx(f, s[z])].adv * k + rt <= maxW) { w += f.g[Idx(f, s[z])].adv * k; z++; } Text(f, p + i, z - i, x, y, k, c, 0); Text(f, "…", x + w, y, k, c, 0); return max; }
                if (corte < 0) corte = Math.Max(e, i + 1); Text(f, p + i, corte - i, x, y, k, c, 0); i = corte; y += alt; n++;
            }
        return n;
    }
}
