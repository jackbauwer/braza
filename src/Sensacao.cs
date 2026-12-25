// Sensação de jogo: contagem de entrada e volta, avisos e sons ligados aos acontecimentos da partida.
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

static partial class Game
{
    enum Av { Nada, Marco, Especial, Falta, Limpa, SegureR }
    static Av sen_avK, avP; static int avV, avPV; static float sen_avT, avDur;    // aviso na tela e o próximo da fila
    static bool jaEsp, jaLimpa, dicaR; static int prim;                   // prim: primeira nota que ainda vale
    static float sen_errT = 9, errG = .8f;                                    // som de erro: tempo desde o último e força atual
    const float SEGURA = .6f; static bool rOn; static float rT;           // recomeço: tecla R segurada
    [DllImport("user32")] static extern short GetAsyncKeyState(int k);

    static void Avisa(Av k, int v, float dur)
    {
        if (sen_avK == k && k != Av.Marco || avP == k) return;
        if (sen_avK != Av.Nada && sen_avT < avDur - .3f && sen_avK != Av.SegureR && sen_avK != Av.Falta && sen_avK != k) { if (avP != Av.Especial) { avP = k; avPV = v; } return; }
        sen_avK = k; avV = v; sen_avT = 0; avDur = dur;
    }

    static void SensEv(Ev e, int l, int v)
    {
        switch (e)
        {
            case Ev.Comeca:
                sen_avK = avP = Av.Nada; jaEsp = jaLimpa = false; rOn = false; rT = 0; sen_errT = 9; errG = .8f; prim = 0; while (prim < N.Length - 1 && st[prim] != 0) prim++; break;
            case Ev.Fora:   // em sequência vai ficando mais baixo; quase juntos, toca um só
                if (sen_errT < .14f) break; errG = sen_errT > 1.5f ? .8f : Math.Max(.3f, errG * .75f); sen_errT = 0; Audio.Sfx(Audio.sMiss, errG); break;
            case Ev.Quebra: if (sen_avK == Av.Marco) sen_avT = Math.Max(sen_avT, avDur - .15f); if (avP == Av.Marco) avP = Av.Nada; break;
            case Ev.Marco: Avisa(Av.Marco, v, 1.3f); Audio.Sfx(Audio.sMarco, .8f); break;
            case Ev.FraseOk: Audio.Sfx(Audio.sReady, .8f); break;
            case Ev.EspecialPronto: if (!jaEsp) { jaEsp = true; Avisa(Av.Especial, 0, 2.4f); } break;
            case Ev.EspecialLiga: if (sen_avK == Av.Especial) sen_avT = Math.Max(sen_avT, avDur - .15f); if (avP == Av.Especial) avP = Av.Nada; break;
            case Ev.Fim: rOn = false; Audio.Sfx(v == 0 && ghosts == 0 ? Audio.sFimOk : Audio.sFim); break;
        }
    }
    /// ESPAÇO sem energia bastante: diz quanto falta, em vez de não responder
    static void SensSemEnergia() { Avisa(Av.Falta, Math.Max(1, (int)Math.Ceiling((.5f - energy) / .25f - .01f)), 1.1f); }

    // ---------- segurar R recomeça ----------
    static void SensR(bool dn_) { if (dn_) { if (!retap) { rOn = true; rT = 0; } } else { if (rOn && rT < SEGURA) Avisa(Av.SegureR, 0, 1.2f); rOn = false; } }
    static void SensSolta() { rOn = false; rT = 0; }
    static void Recomeca() { SensSolta(); if (yt) Yt.Pause(); else Audio.StopSong(); OffSave(); Audio.Sfx(Audio.sOk); Begin(); }   // os mesmos passos de pausar e recomeçar

    static void SensStep(float fd)
    {
        sen_errT += fd;
        if (sen_avK != Av.Nada) { sen_avT += fd; if (sen_avT >= avDur) { sen_avK = Av.Nada; if (avP != Av.Nada) { sen_avK = avP; avV = avPV; sen_avT = 0; avDur = sen_avK == Av.Especial ? 2.4f : 1.3f; avP = Av.Nada; } } }
        if (scr != Scr.Play || retap) { rOn = false; rT = 0; return; }
        if (rOn && !hidden && GetAsyncKeyState('R') >= 0) rOn = false;   // o aviso de tecla solta pode ter ido para o vídeo
        if (rOn) { rT += fd; if (rT >= SEGURA) { Recomeca(); return; } } else rT = Math.Max(0, rT - fd * 4);
        if (!jaLimpa && first >= N.Length && hits > 0 && misses == 0 && ghosts == 0 && Now_ > lastNoteEnd + .25) { jaLimpa = true; Avisa(Av.Limpa, 0, 3f); }
        if (Now_ > N[Math.Min(prim, N.Length - 1)].t) dicaR = true;
    }

    // ---------- desenho ----------
    const int sen_TR = 30; static readonly float[] trC = MkTr(true), trS = MkTr(false);
    static float[] MkTr(bool c) { float[] r = new float[sen_TR]; for (int i = 0; i < sen_TR; i++) { double a = Math.PI * 2 * i / sen_TR - Math.PI / 2; r[i] = (float)(c ? Math.Cos(a) : Math.Sin(a)); } return r; }
    /// anel de brasas: q é a parte ainda acesa (0 a 1); a última acesa brilha mais
    static void Anel(float x, float y, float r, float q, Col c, float a)
    {
        float on = q * sen_TR; int ult = Math.Min(sen_TR - 1, (int)Math.Ceiling(on) - 1);
        for (int i = 0; i < sen_TR; i++)
        {
            float f = Math.Max(0, Math.Min(1, on - i)), k = trC[i], s = trS[i], w = 3 + 3 * f, r0 = r - 7 - 3 * f, r1 = r + 7 + 3 * f; uint u = G.C(Col.Mix(cDim, c, f), a * (.30f + .70f * f));
            G.Quad(ref G.white, x + k * r0 - s * w * .5f, y + s * r0 + k * w * .5f, x + k * r1 - s * w * .5f, y + s * r1 + k * w * .5f, x + k * r1 + s * w * .5f, y + s * r1 - k * w * .5f, x + k * r0 + s * w * .5f, y + s * r0 - k * w * .5f, u, u, u, u);
        }
        if (ult >= 0) { float gx = x + trC[ult] * r, gy = y + trS[ult] * r; G.Spr(ref G.glow, gx, gy, 90, 90, G.C(cOr, a * .9f, 1)); G.Spr(ref G.spark, gx, gy, 26, 26, G.C(cW, a, 1)); }
    }
    static readonly string[] nd = { "0", "1", "2", "3" };

    /// desenhado por último na partida, por cima do placar
    static void DrawSens(double t)
    {
        if (scr != Scr.Play) return; float y = G.VH * .42f, r = 72;
        if (rT > .08f)
        {
            float a = Math.Min(1, (rT - .08f) * 12); G.Spr(ref G.glow, cx, y, 420, 380, G.C(cBlk, .9f * a)); G.Spr(ref G.glow, cx, y, 420, 380, G.C(cBlk, .7f * a));
            Anel(cx, y, r, rT / SEGURA, cHot, a); G.Text(G.big, "R", cx, y - 32, .62f, G.C(cW, a), 1); G.Text(G.small, "Recomeçar", cx, y + r + 18, 1, G.C(cW, a), 1); return;
        }
        if (retap) return;
        if (!frozen) Contagem(t, y, r);
        if (!(yt && frozen)) Aviso();
    }
    static void Contagem(double t, float y, float r)
    {
        double t0 = N[Math.Min(prim, N.Length - 1)].t, alvo = Math.Max(t0, resumeT), f = alvo - t; bool volta = resumeT > t0; float passo = volta ? .5f : 1;   // a volta dura 1,5 s: três tempos de meio segundo
        if (f <= 0)
        {
            float k = (float)(-f / .28); if (k < 1 && efeitos > 0) G.Spr(ref G.ring, cx, y, 2 * r * (1 + k * .7f), 2 * r * (1 + k * .7f), G.C(cHot, (1 - k) * .55f, 1)); return;
        }
        if (f > 3 * passo + .25)
        {
            if (f < 4) return; float a = (float)Math.Min(1, (f - 4) * 3); G.Text(G.small, tb.Z().S("Primeira nota em ").I((long)Math.Ceiling(f)).S(" s"), cx, y - 14, 1.1f, G.C(cHot, a), 1);
            return;
        }
        float al = volta ? 1 : (float)Math.Min(1, (3 * passo + .25 - f) * 6); int d = Math.Max(1, Math.Min(3, (int)Math.Ceiling(f / passo))); float e = Math.Max(0, (float)(d * passo - f)), pop = (float)Math.Exp(-e * 11);
        float fim = d == 1 ? .55f : 1, da = al * (fim + (1 - fim) * pop);    // no último tempo as primeiras notas passam por trás: número mais leve
        G.Spr(ref G.glow, cx, y, 420, 380, G.C(cBlk, .85f * da)); if (efeitos > 0) G.Spr(ref G.glow, cx, y, 300, 280, G.C(cOr, .45f * pop * al, 1));
        Anel(cx, y, r, (float)Math.Min(1, f / (3 * passo)), cHot, al * (d == 1 ? .65f : 1));
        float kk = .86f * (1 + .35f * pop); G.Text(G.big, nd[d], cx, y - 49 * kk, kk, G.C(Col.Mix(cHot, cW, pop), da), 1);
        if (!volta && !dicaR) G.Text(G.small, "Segure R para recomeçar", cx, y + r + 22, 1, G.C(cDim, al * (float)Math.Min(1, Math.Max(0, f - .9) * 3)), 1);
    }
    /// ao lado da pista, na altura em que as notas ainda vêm longe: nunca por cima delas
    static void Aviso()
    {
        if (sen_avK == Av.Nada) return; float a = Math.Min(1, Math.Min(sen_avT * 12, (avDur - sen_avT) * 5)); if (a <= 0) return;
        float pop = (float)Math.Exp(-sen_avT * 9), x = cx - 196 - pop * 26, y = G.VH * .37f; Col c = sen_avK == Av.Especial ? cSp : sen_avK == Av.Falta || sen_avK == Av.SegureR ? cDim : cHot; bool forte = sen_avK == Av.Marco || sen_avK == Av.Especial || sen_avK == Av.Limpa;
        if (forte)
        {
            G.Spr(ref G.glow, x - 110, y + 40, 460, 240, G.C(cBlk, .8f * a)); if (efeitos > 0) G.Spr(ref G.glow, x - 90, y + 36, 420, 220, G.C(sen_avK == Av.Especial ? cSp : cOr, (.16f + .5f * pop) * a, 1));
            G.RectV(x + 14, sen_avK == Av.Marco ? y - 24 : y - 2, 4, sen_avK == Av.Marco ? 106 : 84, G.C(c, a), G.C(sen_avK == Av.Especial ? cSp : cRed, a * .5f));
        }
        switch (sen_avK)
        {
            case Av.Marco: G.Text(G.big, tb.Z().I(avV), x, y - 32, .74f, G.C(Col.Mix(c, cW, pop), a), 2); G.Text(G.small, "notas seguidas", x, y + 52, 1, G.C(cW, a), 2); break;
            case Av.Especial: G.Text(G.med, "Especial pronto", x, y, .8f, G.C(Col.Mix(c, cW, pop), a), 2); G.Text(G.small, "aperte ESPAÇO", x, y + 48, 1.1f, G.C(cW, a * (.8f + .2f * (float)Math.Sin(T * 8))), 2); break;
            case Av.Limpa: G.Text(G.med, "Sem falhas!", x, y, .9f, G.C(Col.Mix(c, cW, pop), a), 2); G.Text(G.small, "sequência completa", x, y + 50, 1, G.C(cW, a), 2); break;
            case Av.Falta: G.Text(G.small, "Especial ainda não", x, y + 8, 1, G.C(cW, a), 2); G.Text(G.small, avV == 1 ? "falta 1 trecho brilhante" : "faltam 2 trechos brilhantes", x, y + 40, 1, G.C(cSp, a), 2); break;
            case Av.SegureR: G.Text(G.small, "Segure R", x, y + 8, 1, G.C(cHot, a), 2); G.Text(G.small, "para recomeçar", x, y + 40, 1, G.C(cW, a), 2); break;
        }
    }
}
