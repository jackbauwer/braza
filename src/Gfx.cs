// Janela + desenho 2D em lote: tudo sai de um atlas só, em uma ou duas chamadas por quadro.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Runtime.InteropServices;

struct Col
{
    public float r, g, b;
    public Col(float r, float g, float b) { this.r = r; this.g = g; this.b = b; }
    public static Col Hex(uint h) { return new Col(((h >> 16) & 255) / 255f, ((h >> 8) & 255) / 255f, (h & 255) / 255f); }
    public static Col Mix(Col a, Col b, float t) { return new Col(a.r + (b.r - a.r) * t, a.g + (b.g - a.g) * t, a.b + (b.b - a.b) * t); }
}

struct Reg { public float u0, v0, u1, v1; public int x, y, w, h; }
struct Glyph { public Reg reg; public float adv, ox; }
class FontX { public float px, line, top; public short[] map = new short[65536]; public Glyph[] g = new Glyph[4096]; public int n = 1; }

// Texto montado sem alocar memória (nada de string por quadro).
unsafe class TB
{
    public char[] c = new char[256]; public int n;
    public TB Z() { n = 0; return this; }
    public TB S(string s) { for (int i = 0; i < s.Length && n < 250; i++) c[n++] = s[i]; return this; }
    public TB C(char ch) { if (n < 250) c[n++] = ch; return this; }
    public TB I(long v, bool sep = false)
    {
        if (v < 0) { C('-'); v = -v; }
        char* t = stackalloc char[40]; int k = 0, d = 0;
        do { if (sep && d > 0 && d % 3 == 0) t[k++] = '.'; t[k++] = (char)('0' + (int)(v % 10)); v /= 10; d++; } while (v > 0);
        while (k > 0) C(t[--k]);
        return this;
    }
    public TB F1(double v) { long q = (long)Math.Round(Math.Abs(v) * 10); if (v < 0 && q > 0) C('-'); I(q / 10); C(','); I(q % 10); return this; }
    public TB I2(int v) { if (v < 10) C('0'); I(v); return this; }
}

static unsafe partial class G
{
    [StructLayout(LayoutKind.Sequential)] public struct Vtx { public float x, y, u, v; public uint c; }
    public static IntPtr hwnd, dc, rc;
    public static int W_, H_;
    public static float VW = 1920, VH = 1080, sc = 1;   // tela virtual com 1080 de altura
    static Vtx* vb; static int n; const int CAP = 65536;
    static uint tex, bgTex; static int AS;
    static byte[] atlas; static int px_, py_, rowH;
    public static FontX small, med, big;
    public static Reg white, glow, ring, spark, lineR, recep, recepIn, halo;
    public static Reg[] gem = new Reg[6];
    static delegate* unmanaged[Stdcall]<int, int> swapInterval;
    static delegate* unmanaged[Stdcall]<uint, void> genMip;
    public static string glInfo = "";
    public static int drawn;

    public static void InitGL(IntPtr h)
    {
        hwnd = h; dc = W.GetDC(h);
        W.PFD p = new W.PFD(); p.nSize = (ushort)sizeof(W.PFD); p.nVersion = 1; p.dwFlags = 4 | 32 | 1; p.cColorBits = 32;
        int f = W.ChoosePixelFormat(dc, &p);
        if (f == 0 || W.SetPixelFormat(dc, f, &p) == 0) throw new Exception("SetPixelFormat falhou");
        rc = GL.wglCreateContext(dc);
        if (rc == IntPtr.Zero || GL.wglMakeCurrent(dc, rc) == 0) throw new Exception("Não foi possível iniciar o OpenGL");
        glInfo = GL.Str(0x1F01) + " | " + GL.Str(0x1F02);
        swapInterval = (delegate* unmanaged[Stdcall]<int, int>)GL.wglGetProcAddress("wglSwapIntervalEXT");
        genMip = (delegate* unmanaged[Stdcall]<uint, void>)GL.wglGetProcAddress("glGenerateMipmap");
        vb = (Vtx*)Marshal.AllocHGlobal(CAP * sizeof(Vtx));
        GL.glDisable(0x0B71); GL.glEnable(0x0BE2); GL.glBlendFunc(1, 0x0303); GL.glEnable(0x0DE1);
        GL.glEnableClientState(0x8074); GL.glEnableClientState(0x8078); GL.glEnableClientState(0x8076);
        GL.glPixelStorei(0x0CF5, 1); GL.glPixelStorei(0x0D05, 1);
        SetVsync(false);
    }
    public static bool SetVsync(bool on) { return swapInterval != null && swapInterval(on ? 1 : 0) != 0; }

    static uint fbo;
    /// Teste oculto: desenha em um framebuffer próprio, na resolução do monitor, sem mostrar a janela.
    public static void Offscreen(int w, int h)
    {
        var gen = (delegate* unmanaged[Stdcall]<int, uint*, void>)GL.wglGetProcAddress("glGenFramebuffers");
        var bind = (delegate* unmanaged[Stdcall]<uint, uint, void>)GL.wglGetProcAddress("glBindFramebuffer");
        var att = (delegate* unmanaged[Stdcall]<uint, uint, uint, uint, int, void>)GL.wglGetProcAddress("glFramebufferTexture2D");
        var chk = (delegate* unmanaged[Stdcall]<uint, uint>)GL.wglGetProcAddress("glCheckFramebufferStatus");
        uint t, f; GL.glGenTextures(1, &t); GL.glBindTexture(0x0DE1, t); GL.glTexParameteri(0x0DE1, 0x2801, 0x2601);
        GL.glTexImage2D(0x0DE1, 0, 0x8058, w, h, 0, 0x1908, 0x1401, null);
        gen(1, &f); fbo = f; bind(0x8D40, f); att(0x8D40, 0x8CE0, 0x0DE1, t, 0);
        if (chk(0x8D40) != 0x8CD5) throw new Exception("framebuffer de teste incompleto");
    }

    // ---------- atlas ----------
    static void Alloc(int w, int h, out int x, out int y)
    {
        const int pad = 6;
        if (px_ + w + pad > AS) { px_ = pad; py_ += rowH + pad; rowH = 0; }
        if (py_ + h + pad > AS) throw new AtlasFull();
        x = px_; y = py_; px_ += w + pad; if (h > rowH) rowH = h;
    }
    static Reg MkReg(int x, int y, int w, int h)
    {
        Reg r; r.x = x; r.y = y; r.w = w; r.h = h; float k = 1f / AS;
        r.u0 = x * k; r.v0 = y * k; r.u1 = (x + w) * k; r.v1 = (y + h) * k; return r;
    }
    delegate void Px(float x, float y, out float r, out float g, out float b, out float a); // x,y em -1..1, saída pré-multiplicada
    static Reg Bake(int w, int h, Px f)
    {
        int x0, y0; Alloc(w, h, out x0, out y0);
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
            {
                float R = 0, Gg = 0, B = 0, A = 0;
                for (int s = 0; s < 4; s++)
                {
                    float r, g, b, a; f((x + .25f + (s & 1) * .5f) / w * 2 - 1, (y + .25f + (s >> 1) * .5f) / h * 2 - 1, out r, out g, out b, out a);
                    R += r; Gg += g; B += b; A += a;
                }
                int o = ((y0 + y) * AS + x0 + x) * 4;
                atlas[o] = B8(R / 4); atlas[o + 1] = B8(Gg / 4); atlas[o + 2] = B8(B / 4); atlas[o + 3] = B8(A / 4);
            }
        return MkReg(x0, y0, w, h);
    }
    static byte B8(float v) { return (byte)(v <= 0 ? 0 : v >= 1 ? 255 : v * 255 + .5f); }
    static float Sm(float a, float b, float x) { float t = (x - a) / (b - a); t = t < 0 ? 0 : t > 1 ? 1 : t; return t * t * (3 - 2 * t); }

    public static readonly Col[] lane = { Col.Hex(0x2FD36B), Col.Hex(0xFF3B47), Col.Hex(0xFFD21F), Col.Hex(0x3A9BFF), Col.Hex(0xFF8A1E) };
    public static readonly Col special = Col.Hex(0xBFF4FF);

    public static void Build(int w, int h, HashSet<char> extra)
    {
        try { BuildAt(w, h, extra, 2048); } catch (AtlasFull) { BuildAt(w, h, extra, 4096); }
    }
    class AtlasFull : Exception { public AtlasFull() : base("atlas cheio") { } }
    static void BuildAt(int w, int h, HashSet<char> extra, int size)
    {
        W_ = Math.Max(w, 320); H_ = Math.Max(h, 200); sc = H_ / 1080f;
        if (W_ / sc < 1440) sc = W_ / 1440f;            // telas estreitas: garante largura mínima
        VW = W_ / sc; VH = H_ / sc;
        AS = size; atlas = new byte[AS * AS * 4]; px_ = 6; py_ = 6; rowH = 0;
        white = Bake(8, 8, (float x, float y, out float r, out float g, out float b, out float a) => { r = g = b = a = 1; });
        white.u0 = white.u1 = (white.u0 + white.u1) / 2; white.v0 = white.v1 = (white.v0 + white.v1) / 2;
        ArteFx(); ArteNotas(); ArtePista(); ArteHud(); ArteMenu();
        small = MkFont(26, extra); med = MkFont(44, extra); big = MkFont(104, null, true);

        uint t; if (tex != 0) { t = tex; GL.glDeleteTextures(1, &t); }
        GL.glGenTextures(1, &t); tex = t; GL.glBindTexture(0x0DE1, tex);
        GL.glTexParameteri(0x0DE1, 0x2800, 0x2601); GL.glTexParameteri(0x0DE1, 0x2801, genMip != null ? 0x2703 : 0x2601);
        GL.glTexParameteri(0x0DE1, 0x2802, 0x812F); GL.glTexParameteri(0x0DE1, 0x2803, 0x812F); GL.glTexParameteri(0x0DE1, 0x813D, 3);
        fixed (byte* p = atlas) GL.glTexImage2D(0x0DE1, 0, 0x8058, AS, AS, 0, 0x1908, 0x1401, p);
        if (genMip != null) genMip(0x0DE1);
        atlas = null; BuildBg();
        GL.glViewport(0, 0, W_, H_);
        GL.glMatrixMode(0x1701); GL.glLoadIdentity(); GL.glOrtho(0, VW, VH, 0, -1, 1); GL.glMatrixMode(0x1700); GL.glLoadIdentity();
    }


    static FontX MkFont(float vpx, HashSet<char> extra, bool ascii = false)
    {
        FontX f = new FontX(); float px = Math.Max(8, vpx * sc); f.px = vpx;
        string fam = "Segoe UI";
        foreach (FontFamily ff in FontFamily.Families) if (ff.Name == "Bahnschrift") fam = "Bahnschrift";
        List<char> cs = new List<char>(); for (char c = ' '; c < 127; c++) cs.Add(c); if (ascii) cs.AddRange("ÁÂÃÇÉÊÍÓÔÕÚáâãçéêíóôõú×"); else for (char c = (char)161; c < 256; c++) cs.Add(c);
        if (!ascii) foreach (char c in "–—‘’“”•…←→↑↓×") if (!cs.Contains(c)) cs.Add(c);
        if (extra != null) foreach (char c in extra) if (c >= 256 && !char.IsSurrogate(c) && !char.IsControl(c) && cs.Count < 900 && !cs.Contains(c)) cs.Add(c);
        using (Font font = new Font(fam, px, FontStyle.Regular, GraphicsUnit.Pixel))
        using (Bitmap one = new Bitmap(8, 8, PixelFormat.Format32bppArgb))
        using (Graphics mg = Graphics.FromImage(one))
        using (StringFormat sf = new StringFormat(StringFormat.GenericTypographic))
        {
            sf.FormatFlags |= StringFormatFlags.MeasureTrailingSpaces | StringFormatFlags.NoClip;
            mg.TextRenderingHint = TextRenderingHint.AntiAlias;
            int lh = (int)Math.Ceiling(font.GetHeight(mg)) + 2; f.line = lh / sc;
            int up = (int)(px * .22f) + 1; lh += up; f.top = up / sc;   // folga para acentos em maiúsculas
            int bw = (int)(px * 2.5f) + 16;
            using (Bitmap bmp = new Bitmap(bw, lh, PixelFormat.Format32bppArgb))
            using (Graphics gr = Graphics.FromImage(bmp))
            {
                gr.TextRenderingHint = TextRenderingHint.AntiAlias; int mgx = (int)(px * .12f) + 2;
                foreach (char c in cs)
                {
                    string s = c.ToString(); float adv = mg.MeasureString(s, font, 10000, sf).Width;
                    gr.Clear(Color.Transparent); gr.DrawString(s, font, Brushes.White, mgx, up, sf);
                    int w = Math.Min(bw, (int)Math.Ceiling(adv) + mgx * 2), x0, y0; Alloc(w, lh, out x0, out y0);
                    BitmapData bd = bmp.LockBits(new Rectangle(0, 0, bw, lh), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
                    for (int y = 0; y < lh; y++)
                    {
                        byte* p = (byte*)bd.Scan0 + y * bd.Stride;
                        for (int x = 0; x < w; x++) { byte v = p[x * 4 + 3]; int o = ((y0 + y) * AS + x0 + x) * 4; atlas[o] = atlas[o + 1] = atlas[o + 2] = atlas[o + 3] = v; }
                    }
                    bmp.UnlockBits(bd);
                    Glyph gl; gl.reg = MkReg(x0, y0, w, lh); gl.adv = adv / sc; gl.ox = mgx / sc;
                    f.g[f.n] = gl; f.map[c] = (short)f.n; f.n++;
                }
            }
        }
        f.map[160] = f.map[' '];
        return f;
    }


    // ---------- quadro ----------
    public static void Begin()
    {
        n = 0; drawn = 0;
        GL.glDisable(0x0BE2);
        Put(0, 0, 0, 0, uint.MaxValue); Put(VW, 0, 1, 0, uint.MaxValue); Put(VW, VH, 1, 1, uint.MaxValue); Put(0, VH, 0, 1, uint.MaxValue);
        Flush(bgTex);
        GL.glEnable(0x0BE2);
    }
    static void Flush(uint t)
    {
        if (n == 0) return;
        GL.glBindTexture(0x0DE1, t);
        GL.glVertexPointer(2, 0x1406, sizeof(Vtx), &vb->x); GL.glTexCoordPointer(2, 0x1406, sizeof(Vtx), &vb->u); GL.glColorPointer(4, 0x1401, sizeof(Vtx), &vb->c);
        GL.glDrawArrays(7, 0, n); drawn += n / 4; n = 0;
    }
    public static void End() { Flush(tex); }
    public static void Swap() { W.SwapBuffers(dc); }

    public static float dx, dy;   // deslocamento da pista (tremor)
    static void Put(float x, float y, float u, float v, uint c) { Vtx* q = vb + n++; q->x = x + dx; q->y = y + dy; q->u = u; q->v = v; q->c = c; }
    /// add=0: mistura normal; add=1: luz somada
    public static uint C(Col c, float a, float add = 0)
    {
        if (a <= 0) return 0; if (a > 1) a = 1;
        return (uint)(Math.Min(1, c.r) * a * 255 + .5f) | (uint)(Math.Min(1, c.g) * a * 255 + .5f) << 8 | (uint)(Math.Min(1, c.b) * a * 255 + .5f) << 16 | (uint)(a * (1 - add) * 255 + .5f) << 24;
    }
    public static void Quad(ref Reg r, float x0, float y0, float x1, float y1, float x2, float y2, float x3, float y3, uint c0, uint c1, uint c2, uint c3)
    {
        if (n + 4 > CAP) Flush(tex);
        Put(x0, y0, r.u0, r.v0, c0); Put(x1, y1, r.u1, r.v0, c1); Put(x2, y2, r.u1, r.v1, c2); Put(x3, y3, r.u0, r.v1, c3);
    }
    public static void Rect(float x, float y, float w, float h, uint c) { Quad(ref white, x, y, x + w, y, x + w, y + h, x, y + h, c, c, c, c); }
    public static void RectV(float x, float y, float w, float h, uint t, uint b) { Quad(ref white, x, y, x + w, y, x + w, y + h, x, y + h, t, t, b, b); }
    public static void RectH(float x, float y, float w, float h, uint l, uint r) { Quad(ref white, x, y, x + w, y, x + w, y + h, x, y + h, l, r, r, l); }
    public static void Spr(ref Reg r, float cx, float cy, float w, float h, uint c) { w /= 2; h /= 2; Quad(ref r, cx - w, cy - h, cx + w, cy - h, cx + w, cy + h, cx - w, cy + h, c, c, c, c); }
    /// linha com bordas suaves
    public static void Line(float x0, float y0, float x1, float y1, float w0, float w1, uint c0, uint c1)
    { Quad(ref lineR, x0 - w0, y0, x0 + w0, y0, x1 + w1, y1, x1 - w1, y1, c0, c0, c1, c1); }

    static int Idx(FontX f, char c) { int i = f.map[c]; return i == 0 ? f.map['?'] : i; }
    public static float Text(FontX f, char* s, int len, float x, float y, float k, uint c, int al)
    {
        float w = 0; if (al != 0) { for (int i = 0; i < len; i++) w += f.g[Idx(f, s[i])].adv * k; x -= al == 1 ? w / 2 : w; }
        float x0 = x; if (k == 1) { x = (float)Math.Round(x * sc) / sc; y = (float)Math.Round(y * sc) / sc; }
        y -= f.top * k;
        for (int i = 0; i < len; i++)
        {
            fixed (Glyph* g = &f.g[Idx(f, s[i])])
            {
                float gx = x - g->ox * k; if (k == 1) gx = (float)Math.Round(gx * sc) / sc;
                float gw = g->reg.w / sc * k, gh = g->reg.h / sc * k;
                if (s[i] != ' ') Quad(ref g->reg, gx, y, gx + gw, y, gx + gw, y + gh, gx, y + gh, c, c, c, c);
                x += g->adv * k;
            }
        }
        return x - x0;
    }
    public static float Text(FontX f, string s, float x, float y, float k, uint c, int al = 0) { fixed (char* p = s) return Text(f, p, s.Length, x, y, k, c, al); }
    public static float Text(FontX f, TB t, float x, float y, float k, uint c, int al = 0) { fixed (char* p = t.c) return Text(f, p, t.n, x, y, k, c, al); }
    /// texto cortado com reticências para caber em maxW
    public static void TextFit(FontX f, string s, float x, float y, float k, uint c, float maxW)
    {
        fixed (char* p = s)
        {
            float w = 0; int i = 0; float dots = f.g[Idx(f, '…')].adv * k;
            for (; i < s.Length; i++) { float a = f.g[Idx(f, s[i])].adv * k; if (w + a + (i < s.Length - 1 ? dots : 0) > maxW) break; w += a; }
            Text(f, p, i, x, y, k, c, 0); if (i < s.Length) Text(f, "…", x + w, y, k, c, 0);
        }
    }

    public static void Shot(string path)
    {
        byte[] d = new byte[W_ * H_ * 4]; GL.glReadBuffer(fbo != 0 ? 0x8CE0u : 0x0405u);
        fixed (byte* p = d) GL.glReadPixels(0, 0, W_, H_, 0x80E1, 0x1401, p);
        using (Bitmap b = new Bitmap(W_, H_, PixelFormat.Format32bppRgb))
        {
            BitmapData bd = b.LockBits(new Rectangle(0, 0, W_, H_), ImageLockMode.WriteOnly, PixelFormat.Format32bppRgb);
            for (int y = 0; y < H_; y++) Marshal.Copy(d, (H_ - 1 - y) * W_ * 4, bd.Scan0 + y * bd.Stride, W_ * 4);
            b.UnlockBits(bd); b.Save(path, ImageFormat.Png);
        }
    }
}
