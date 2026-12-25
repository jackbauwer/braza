// Lê mp3, m4a, flac, wav, wma etc. pelo Media Foundation do Windows e entrega PCM 44100 Hz estéreo.
using System;

static unsafe class Decode
{
    static void* Vt(void* p, int i) { return (*(void***)p)[i]; }
    static void Rel(void* p) { if (p != null) ((delegate* unmanaged[Stdcall]<void*, uint>)Vt(p, 2))(p); }
    static void Chk(int hr, string m) { if (hr < 0) throw new Exception(m + " (0x" + hr.ToString("X8") + ")"); }
    static bool up;
    static readonly object lk = new object();
    public const int MAXSEC = 20 * 60;

    public static short[] File(string path, Func<bool> cancel)
    {
        lock (lk) { W.CoInitializeEx(IntPtr.Zero, 0); if (!up) { Chk(W.MFStartup(0x00020070, 0), "Media Foundation indisponível"); up = true; } }
        void* rd = null, ty = null, cur = null;
        Guid kMajor = new Guid("48eba18e-f8c9-4687-bf11-0a74c9f96a8f"), kSub = new Guid("f7e34c9a-42e8-4714-b74b-cb29d72c35e5");
        Guid vAudio = new Guid("73647561-0000-0010-8000-00AA00389B71"), vFloat = new Guid("00000003-0000-0010-8000-00aa00389b71");
        Guid kCh = new Guid("37e48bf5-645e-4c5b-89de-ada9e29b696a"), kRate = new Guid("5faeeae7-0290-4c31-9e8a-c534f68d9dba");
        const uint AUDIO = 0xFFFFFFFD, ALL = 0xFFFFFFFE;
        try
        {
            Chk(W.MFCreateSourceReaderFromURL(path, IntPtr.Zero, &rd), "O Windows não conseguiu abrir este arquivo");
            var sel = (delegate* unmanaged[Stdcall]<void*, uint, int, int>)Vt(rd, 4);
            sel(rd, ALL, 0); Chk(sel(rd, AUDIO, 1), "Arquivo sem áudio");
            Chk(W.MFCreateMediaType(&ty), "Media Foundation");
            var setG = (delegate* unmanaged[Stdcall]<void*, Guid*, Guid*, int>)Vt(ty, 24); setG(ty, &kMajor, &vAudio); setG(ty, &kSub, &vFloat);
            Chk(((delegate* unmanaged[Stdcall]<void*, uint, uint*, void*, int>)Vt(rd, 7))(rd, AUDIO, null, ty), "Formato de áudio não suportado");
            uint ch = 0, rate = 0;
            var read = (delegate* unmanaged[Stdcall]<void*, uint, uint, uint*, uint*, long*, void**, int>)Vt(rd, 9);
            float[] buf = new float[1 << 21]; int n = 0;
            while (true)
            {
                if (cancel != null && cancel()) return null;
                uint si, fl; long ts; void* smp = null, mb = null;
                Chk(read(rd, AUDIO, 0, &si, &fl, &ts, &smp), "Erro ao decodificar");
                if (ch == 0 || (fl & 0x20) != 0)
                {
                    Rel(cur); cur = null; Chk(((delegate* unmanaged[Stdcall]<void*, uint, void**, int>)Vt(rd, 6))(rd, AUDIO, &cur), "Formato");
                    var g32 = (delegate* unmanaged[Stdcall]<void*, Guid*, uint*, int>)Vt(cur, 7); uint c2, r2; g32(cur, &kCh, &c2); g32(cur, &kRate, &r2);
                    if (n > 0 && (c2 != ch || r2 != rate)) { Rel(smp); throw new Exception("O formato do áudio muda no meio do arquivo"); }
                    ch = c2; rate = r2; if (ch == 0 || rate == 0) { Rel(smp); throw new Exception("Formato de áudio inválido"); }
                }
                if (smp != null)
                {
                    int hr = ((delegate* unmanaged[Stdcall]<void*, void**, int>)Vt(smp, 41))(smp, &mb);
                    if (hr >= 0)
                    {
                        byte* p; uint mx, len;
                        if (((delegate* unmanaged[Stdcall]<void*, byte**, uint*, uint*, int>)Vt(mb, 3))(mb, &p, &mx, &len) >= 0)
                        {
                            int c = (int)(len / 4); if (n + c > buf.Length) Array.Resize(ref buf, Math.Max(buf.Length * 2, n + c));
                            System.Runtime.InteropServices.Marshal.Copy((IntPtr)p, buf, n, c); n += c;
                            ((delegate* unmanaged[Stdcall]<void*, int>)Vt(mb, 4))(mb);
                        }
                        Rel(mb);
                    }
                    Rel(smp);
                }
                if ((fl & 1) != 0) throw new Exception("Arquivo de áudio com defeito");
                if ((fl & 2) != 0) break;
                if (n / ch / rate > MAXSEC) throw new Exception("Música longa demais (limite de 20 minutos)");
            }
            return Resample(buf, n, (int)ch, (int)rate);
        }
        finally { Rel(cur); Rel(ty); Rel(rd); }
    }

    static short S16(double v) { v *= 32767; return (short)(v > 32767 ? 32767 : v < -32768 ? -32768 : Math.Round(v)); }

    static short[] Resample(float[] b, int n, int ch, int rate)
    {
        int fr = n / ch; if (fr < rate) throw new Exception("Música curta demais");
        float[] l = new float[fr], r = new float[fr];
        for (int i = 0; i < fr; i++)
        {
            float a = b[i * ch], c = ch > 1 ? b[i * ch + 1] : a;
            if (ch >= 5) { float m = b[i * ch + 2] * .7f; a = (a + m) * .7f; c = (c + m) * .7f; }
            l[i] = a; r[i] = c;
        }
        float pk = 0; for (int i = 0; i < fr; i++) { pk = Math.Max(pk, Math.Max(Math.Abs(l[i]), Math.Abs(r[i]))); }
        float g = pk > 1 ? 1 / pk : 1;
        if (rate == Audio.RATE) { short[] o0 = new short[fr * 2]; for (int i = 0; i < fr; i++) { o0[i * 2] = S16(l[i] * g); o0[i * 2 + 1] = S16(r[i] * g); } return o0; }
        // sinc com janela, tabela de fases
        const int T = 32, PH = 512; double fc = Math.Min(1.0, (double)Audio.RATE / rate) * .95; float[] tab = new float[(PH + 1) * T];
        for (int p = 0; p <= PH; p++)
        {
            double sum = 0;
            for (int k = 0; k < T; k++)
            {
                double x = k - (T / 2 - 1) - (double)p / PH, w = .5 + .5 * Math.Cos(Math.PI * Math.Max(-1, Math.Min(1, x / (T / 2))));
                double s = Math.Abs(x) < 1e-9 ? fc : Math.Sin(Math.PI * x * fc) / (Math.PI * x); tab[p * T + k] = (float)(s * w); sum += s * w;
            }
            for (int k = 0; k < T; k++) tab[p * T + k] /= (float)sum;
        }
        long on = (long)fr * Audio.RATE / rate; short[] o = new short[on * 2]; double step = (double)rate / Audio.RATE;
        for (long i = 0; i < on; i++)
        {
            double pos = i * step; int ip = (int)pos; int ph = (int)((pos - ip) * PH + .5); int s0 = ip - (T / 2 - 1); float a = 0, c = 0; int tb = ph * T;
            for (int k = 0; k < T; k++) { int q = s0 + k; if (q < 0 || q >= fr) continue; float w = tab[tb + k]; a += l[q] * w; c += r[q] * w; }
            o[i * 2] = S16(a * g); o[i * 2 + 1] = S16(c * g);
        }
        return o;
    }
}
