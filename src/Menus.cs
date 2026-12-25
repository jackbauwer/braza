// Menus, opções, carregamento, calibragem e telas do YouTube.
using System;
using System.Collections.Generic;

static partial class Game
{
    // ---------- elementos comuns (Hint, Panel e Title também servem ao Alinhar, ao Tab e ao Resultado) ----------
    static float mnT = 1, mnE = 1, mnA = 1; static Scr mnScr = Scr.Play; static bool mnNovo = true;   // entrada da tela: tempo, avanço suave, opacidade; mnNovo: posições ainda não acertadas
    static uint MnC(Col c, float a, float add = 0) { return G.C(c, a * mnA, add); }
    static float MnVai(float v, float alvo, float vel) { return mnNovo ? alvo : v + (alvo - v) * (1 - (float)Math.Exp(-dt * vel)); }
    static readonly Col mnFer = new Col(.115f, .088f, .092f), mnBor = new Col(.46f, .33f, .27f);

    static float MnTecla(string k, float x, float y)
    {
        bool seta = k[0] >= '←' && k[0] <= '↓'; float x0 = x;
        if (seta) { for (int i = 0; i < k.Length; i++) { G.MnTres(ref G.mnTecla, x, y - 5, 38, 38, 13, .34f, MnC(cW, 1), MnC(cW, 1)); G.MnSetaD(k[i] == '↑' ? 0 : k[i] == '→' ? 1 : k[i] == '↓' ? 2 : 3, x + 19, y + 11.5f, 17, MnC(cHot, 1)); x += 41; } return x - 3 - x0; }
        float w = G.MnLarg(G.small, k, .92f), c = Math.Max(38, w + 24); G.MnTres(ref G.mnTecla, x, y - 5, c, 38, 13, .34f, MnC(cW, 1), MnC(cW, 1)); G.Text(G.small, k, x + c / 2, y + 1.5f, .92f, MnC(cHot, 1), 1); return c;
    }
    static void Hint(string k, string d, ref float x, float y) { x += MnTecla(k, x, y) + 9; x += G.Text(G.small, d, x, y, 1, MnC(Col.Mix(cDim, cW, .35f), 1)) + (G.VW < 1600 ? 12 : 22); }
    static void Panel(float x, float y, float w, float h)
    {
        uint a = MnC(cBlk, .84f), b = MnC(cBlk, .66f); G.RectV(x, y, w, h, a, b); G.RectH(x, y, w, 1.5f, MnC(cOr, .55f), MnC(cOr, .04f)); G.RectH(x, y + h - 1.5f, w, 1.5f, MnC(mnBor, .5f), MnC(mnBor, .05f)); G.RectV(x, y, 4, h, MnC(cHot, 1), MnC(cRed, .9f)); G.RectH(x - 16, y, 16, h, 0, MnC(cOr, .12f, 1));
    }
    static void Title(string s) { float w = G.Text(G.big, s, 90, 50, .62f, MnC(cW, 1)); G.RectH(90, 136, Math.Max(260, w), 3, MnC(cHot, 1), 0); G.Spr(ref G.glow, 130, 137, 260, 46, MnC(cOr, .30f, 1)); }
    static void MnPlaca(float x, float y, float w, float h, float a) { G.MnNove(ref G.mnPlaca, x, y, w, h, 14, .3f, MnC(mnFer, a), MnC(cBlk, a * .92f)); G.MnNove(ref G.mnFio, x, y, w, h, 14, .3f, MnC(mnBor, .55f), MnC(mnBor, .16f)); }
    static void MnSel(float x, float y, float w, float h)
    {
        float p = .5f + .5f * (float)Math.Sin(T * 3); G.MnNove(ref G.mnPlaca, x, y, w, h, 14, .3f, MnC(new Col(.80f, .30f, .06f), .92f), MnC(new Col(.26f, .075f, .04f), .88f)); G.MnNove(ref G.mnFio, x, y, w, h, 14, .3f, MnC(cHot, 1), MnC(cOr, .5f));
        G.Spr(ref G.glow, x + 6, y + h / 2, 120, h * 1.7f, MnC(cOr, .20f + .10f * p, 1));
    }
    static readonly string[] mnTipo = { "Original do jogo", "Vídeo do YouTube", "Arquivo da sua pasta" };
    static int MnTipo(SongInfo s) { return s.vid != null ? 1 : s.path == null ? 0 : 2; }
    static readonly Col[] mnCor = { Col.Hex(0xFFC45A), Col.Hex(0xFF6A4A), Col.Hex(0xD9B79A) };
    static void MnIcone(int t, float x, float y, float s, float a) { uint c = MnC(mnCor[t], a); if (t == 0) G.Spr(ref G.mnBigorna, x, y, s, s, c); else if (t == 1) G.Spr(ref G.mnVideo, x, y, s, s, c); else G.Spr(ref G.mnNota, x, y, s, s, c); }
    static Col MnCorDif(int d) { return d == 0 ? cHot : Col.Mix(cHot, cRed, d / 3f); }
    /// uma chama acesa por nível: de 1, no Fácil, a 4, no Expert
    static void MnChamas(int d, float x, float y, float s, float a) { Col c = a >= 1 ? cHot : MnCorDif(d); for (int i = 0; i < 4; i++) G.Spr(ref G.mnChama, x + (i + .5f) * s, y, s * .94f, s * 1.08f, i <= d ? MnC(c, a) : MnC(a >= 1 ? cW : cDim, .17f * a)); }
    static void MnBarra(float x, float y, float w, float h, float f, bool viva)
    {
        f = Math.Max(0, Math.Min(1, f)); G.Rect(x - 1, y - 1, w + 2, h + 2, MnC(mnBor, .30f)); G.Rect(x, y, w, h, MnC(cBlk, 1)); if (f > 0) G.RectH(x, y, w * f, h, MnC(viva ? cRed : mnBor, 1), MnC(viva ? cHot : cDim, viva ? 1 : .8f)); if (viva && f > 0) G.Spr(ref G.glow, x + w * f, y + h / 2, 54, 54, MnC(cOr, .55f, 1));
    }

    // ---------- recordes: a chave é uma string, então só é montada quando algo muda ----------
    static bool MnRec(SongInfo s, int d, out Rec r)
    {
        bool v = s.vid != null; return v && recs.TryGetValue(s.id + ":guitarra|" + d, out r) || recs.TryGetValue(s.id + (v ? ":gravado" : AutoKey(s)) + "|" + d, out r) || v && (recs.TryGetValue(s.id + ":rapido|" + d, out r) || recs.TryGetValue(s.id + ":arquivo|" + d, out r));
    }
    static readonly int[] recK = { -1, -1, -1, -1 }; static readonly bool[] recH = new bool[4]; static readonly Rec[] recV = new Rec[4];
    static Rec[] mnLV = new Rec[0]; static bool[] mnLH = new bool[0]; static int mnLD = -1; static SongInfo mnL0;
    static void MnLista()
    {
        if (recK[0] >= 0 && mnL0 == songs[0] && mnLD == diff && mnLH.Length == songs.Count) return;
        if (mnL0 != songs[0]) recK[0] = recK[1] = recK[2] = recK[3] = -1; mnL0 = songs[0]; mnLD = diff; if (mnLH.Length != songs.Count) { mnLH = new bool[songs.Count]; mnLV = new Rec[songs.Count]; }
        for (int i = 0; i < songs.Count; i++) mnLH[i] = MnRec(songs[i], diff, out mnLV[i]);
    }

    // ---------- menu principal ----------
    static float mnSel, mnDif;
    static void MnNome(float x, float y, float k)
    {
        float w = 600 * k, h = 154.5f * k, p = .5f + .5f * (float)Math.Sin(T * 1.7) * (float)Math.Sin(T * .63 + 1); G.Spr(ref G.glow, x + w * .5f, y + h * .62f, w * 1.7f, h * 2.6f, G.C(cRed, .20f + .08f * p, 1));
        G.Spr(ref G.mnLogoLuz, x + w / 2, y + h / 2, w * 1.2f, h * 1.75f, G.C(cOr, .42f + .22f * p, 1)); G.Spr(ref G.mnLogo, x + w / 2, y + h / 2, w, h, G.C(new Col(1, 1, 1), 1)); if (efeitos == 0) return;
        float o = (float)(T * .28 % 1) * 1.9f - .45f;   // onda de calor que atravessa as letras
        for (int i = 0; i < 14; i++) { float a = i / 14f, b = (i + 1) / 14f, da = (a - o) * 6, db = (b - o) * 6, ca = (float)Math.Exp(-da * da), cb = (float)Math.Exp(-db * db); if (ca + cb > .02f) G.MnFatia(ref G.mnLogo, x, y, w, h, a, b, G.C(cHot, ca * .6f, 1), G.C(cHot, cb * .6f, 1)); }
    }
    static void DrawMenu()
    {
        MnLista(); MnNome(74, 30, 1); G.dx = (1 - mnE) * -26;
        const float rh = 80, ly = 246; float lx = 90, lw = G.VW * .53f; int n = songs.Count, vis = Math.Max(3, (int)((G.VH - 172 - ly) / rh)); float want = Math.Max(0, Math.Min(n - vis, cur - vis / 2));
        if (Math.Abs(scroll - want) > 4) scroll = want + (scroll > want ? 4 : -4); scroll = MnVai(scroll, want, 22); if (Math.Abs(mnSel - cur) > 4) mnSel = cur + (mnSel > cur ? 4 : -4); mnSel = MnVai(mnSel, cur, 22);
        G.Text(G.small, "MÚSICAS", lx, ly - 38, .92f, MnC(cOr, 1)); G.Text(G.small, tb.Z().I(cur + 1).S(" de ").I(n), lx + lw, ly - 38, .92f, MnC(cDim, 1), 2);
        int i0 = Math.Max(0, (int)Math.Floor(scroll)), i1 = Math.Min(n - 1, (int)Math.Floor(scroll) + vis); float a0 = mnA;
        for (int z = 0; z < 2; z++)   // primeiro as placas, depois a seleção e os textos: a seleção desliza por baixo das letras
        {
            if (z == 1) { mnA = a0; MnSel(lx, ly + Math.Max(0, Math.Min(vis - 1, mnSel - scroll)) * rh, lw, rh - 8); }
            for (int i = i0; i <= i1; i++)
            {
                float y = ly + (i - scroll) * rh, f = Math.Max(ly - y, y - (ly + (vis - 1) * rh)) / (rh * .45f); f = f < 0 ? 1 : 1 - f; if (f <= .01f) continue; mnA = a0 * f; if (z == 0) { G.MnTres(ref G.mnCartao, lx, y, lw, rh - 8, 15, .34f, MnC(new Col(1, 1, 1), 1), MnC(new Col(.35f, .33f, .36f), .95f)); continue; }
                bool s = i == cur; SongInfo q = songs[i]; int t = MnTipo(q); if (s) G.Spr(ref G.glow, lx + 44, y + 36, 110, 90, MnC(cBlk, .55f)); MnIcone(t, lx + 44, y + 36, 38, s ? 1 : .8f); float fim = lx + lw - 24;
                if (mnLH[i]) { G.Text(G.small, tb.Z().F1(mnLV[i].pct).C('%'), fim, y + 11, 1.05f, MnC(cHot, s ? 1 : .85f), 2); G.Text(G.small, tb.Z().I(mnLV[i].score, true), fim, y + 40, .8f, MnC(s ? cW : cDim, .9f), 2); fim -= 130; }
                G.TextFit(G.small, q.title, lx + 86, y + 10, 1.12f, MnC(s ? cW : Col.Mix(cDim, cW, .5f), 1), fim - lx - 92); G.Text(G.small, mnTipo[t], lx + 86, y + 42, .8f, MnC(s ? cHot : cDim, .95f));
            }
        }
        mnA = a0; if (n > vis) { float th = vis * rh - 8, bh = Math.Max(40, th * vis / n), by = (th - bh) * scroll / (n - vis); G.Rect(lx + lw + 9, ly, 5, th, MnC(cBlk, .7f)); G.RectV(lx + lw + 9, ly + by, 5, bh, MnC(cHot, 1), MnC(cRed, 1)); }

        // música escolhida
        float rx = lx + lw + 44, rw = G.VW - rx - 90, yy = ly; SongInfo m = songs[cur]; int tp = MnTipo(m); Panel(rx, ly, rw, 526);
        MnIcone(tp, rx + 42, ly + 32, 32, 1); G.Text(G.small, mnTipo[tp], rx + 68, ly + 19, .92f, MnC(mnCor[tp], 1)); bool dois = G.MnLarg(G.med, m.title, .78f) > rw - 52; G.MnParag(G.med, m.title, rx + 26, ly + (dois ? 60 : 68), dois ? .68f : .78f, MnC(cW, 1), rw - 52, 38, 2);
        yy = ly + 144; const float dh = 74; mnDif = MnVai(mnDif, diff, 22); MnSel(rx + 14, yy + mnDif * dh, rw - 28, dh - 6);
        for (int d = 0; d < 4; d++, yy += dh)
        {
            bool s = d == diff; G.Text(G.small, dn[d], rx + 36, yy + 8, 1.1f, MnC(s ? cW : Col.Mix(cDim, cW, .3f), 1)); MnChamas(d, rx + 35, yy + 49, 19, s ? 1 : .75f);
            if (recK[d] != cur) { recK[d] = cur; recH[d] = MnRec(m, d, out recV[d]); }
            float e = rx + rw - 34; if (!recH[d]) { G.Text(G.small, "sem recorde", e, yy + 19, .88f, MnC(s ? cW : cDim, .75f), 2); continue; }
            G.Text(G.small, tb.Z().I(recV[d].score, true), e, yy + 7, 1.12f, MnC(cHot, 1), 2); G.Text(G.small, tb.Z().F1(recV[d].pct).S("%  ·  sequência ").I(recV[d].combo), e, yy + 39, .8f, MnC(s ? cW : cDim, .95f), 2);
        }
        yy = ly + 452; G.Rect(rx + 26, yy, rw - 52, 1.5f, MnC(mnBor, .4f)); float kx = rx + 26 + MnTecla("Enter", rx + 26, yy + 24) + 14; G.Text(G.small, tb.Z().S(tp == 1 ? "Abrir o vídeo no " : "Jogar no ").S(dn[diff]), kx, yy + 22, 1.15f, MnC(cW, 1));
        // como acrescentar músicas
        yy = ly + 552; G.Text(G.small, "ACRESCENTAR MÚSICAS", rx, yy, .92f, MnC(cOr, 1)); kx = rx; yy += 42; Hint("V", "link copiado do YouTube", ref kx, yy); kx = rx; yy += 46; Hint("F", "abrir a pasta", ref kx, yy); Hint("F5", "atualizar", ref kx, yy);
        float x = 90, yb = G.VH - 84; Hint("↑↓", "música", ref x, yb); Hint("←→", "dificuldade", ref x, yb); Hint("Enter", "jogar", ref x, yb); Hint("O", "opções", ref x, yb); Hint("Esc", "sair", ref x, yb); G.dx = 0; mnNovo = false;
    }

    static void DrawLoading()
    {
        bool demo = songs[cur].path == null && !yt; float w = Math.Min(1100, G.VW - 180), x0 = (G.VW - w) / 2, y = G.VH * .34f; MnNome(G.VW / 2 - 210, y - 170, .7f); Panel(x0, y, w, 260); int t = MnTipo(songs[cur]); MnIcone(t, x0 + 54, y + 48, 40, 1);
        G.Text(G.small, mnTipo[t], x0 + 88, y + 36, .95f, MnC(mnCor[t], 1)); G.TextFit(G.med, songs[cur].title, x0 + 34, y + 84, .95f, MnC(cW, 1), w - 68); G.Text(G.small, demo ? "Acendendo a forja…" : ldP < .4f ? "Lendo a música…" : "Criando o mapa de notas…", x0 + 34, y + 156, 1, MnC(cDim, 1));
        float bx = x0 + 34, bw = w - 68; if (demo) { MnBarra(bx, y + 204, bw, 14, 0, false); float p = (.5f + .5f * (float)Math.Sin(T * 3)) * (bw - 240); G.RectH(bx + p, y + 204, 120, 14, MnC(cRed, .1f), MnC(cHot, 1)); G.RectH(bx + p + 120, y + 204, 120, 14, MnC(cHot, 1), MnC(cRed, .1f)); }
        else { MnBarra(bx, y + 204, bw, 14, ldP, true); G.Text(G.small, tb.Z().I((int)(ldP * 100)).C('%'), bx + bw, y + 156, 1, MnC(cHot, 1), 2); }
        float x = 90; Hint("Esc", "cancelar", ref x, G.VH - 84); mnNovo = false;
    }

    // ---------- opções ----------
    static readonly string[] on = { "Atraso nos arquivos locais", "Atraso no YouTube", "Ajuste automático na partida", "Medir atraso com batidas", "Tempo de queda das notas", "Volume da música", "Volume dos efeitos", "Limite de FPS", "Tela cheia", "Mostrar FPS", "Efeitos na partida", "Tremor da tela", "Voltar" };
    static readonly string[] onD = {
        "Compensa o atraso do som nas músicas do jogo e nos seus arquivos. Fones Bluetooth costumam atrasar. Se você toca junto com o som e o jogo diz que foi tarde, aumente. Na partida, ← e → também ajustam.",
        "O mesmo ajuste, só para as músicas com vídeo do YouTube. Fones Bluetooth atrasam o som.",
        "O jogo corrige o atraso aos poucos, pelos seus acertos. Desligado é mais estável. Não mexe nas músicas que seguem a guitarra.",
        "Você bate Espaço junto com 16 batidas e o jogo calcula o atraso do seu som. Aperte Enter para começar.",
        "Quanto a nota demora para chegar à linha. Menos tempo deixa as notas mais rápidas e mais espaçadas. A barra mostra a velocidade.",
        "Volume da música e do vídeo durante a partida.",
        "Volume dos sons do jogo, como o de tecla errada e o do especial.",
        "Quantos quadros por segundo o jogo desenha. Um limite deixa o computador mais frio e silencioso.",
        "Usa o monitor inteiro ou abre em uma janela. A tecla F11 faz o mesmo em qualquer tela.",
        "Mostra os quadros por segundo no canto da tela durante a partida.",
        "Quantidade de faíscas e clarões. Com poucos, a pista fica mais limpa.",
        "A tela pode tremer em momentos da partida. Desligue se incomodar.",
        "Salva as mudanças e volta para a lista de músicas." };
    static readonly string[] onG = { "ATRASO", "JOGO E SOM", "IMAGEM" }; static readonly int[] onI = { 0, 4, 7, 12 };
    static float mnOY, mnOH = 330; static readonly float[] mnCh = new float[13];
    static void MnChave(float x, float y, float v, bool s)   // liga e desliga
    {
        G.MnTres(ref G.mnPlaca, x, y, 60, 28, 9, .3f, Mistura(v, s, 0), Mistura(v, s, 1)); G.MnTres(ref G.mnFio, x, y, 60, 28, 9, .3f, MnC(s ? cHot : mnBor, .8f), MnC(s ? cHot : mnBor, .8f)); G.Spr(ref G.mnPlaca, x + 17 + 26 * v, y + 14, 26, 20, MnC(Col.Mix(cDim, cHot, v), .5f + .5f * v));
    }
    static uint Mistura(float v, bool s, int l) { return MnC(Col.Mix(mnFer, l == 0 ? cRed : cOr, v * (s ? .9f : .6f)), 1); }
    static void DrawOptions()
    {
        G.dx = (1 - mnE) * -26; Title("Opções"); const float rh = 48, topo = 162, cab = 38, vao = 12; float x = 90, w = Math.Min(980, G.VW * .55f), y = topo, vx = x + w - 28, bx = vx - Math.Min(380, w * .43f);
        for (int g = 0; g < 3; g++) { float h = cab + (onI[g + 1] - onI[g]) * rh + 8; Panel(x, y, w, h); G.Text(G.small, onG[g], x + 24, y + 9, .85f, MnC(cOr, 1)); y += h + vao; }
        int gs = optSel < 4 ? 0 : optSel < 7 ? 1 : optSel < 12 ? 2 : 3; float sy = topo + optSel * rh + gs * (cab + 8 + vao) + (gs < 3 ? cab : 0); if (Math.Abs(mnOY - sy) > 150) mnOY = sy + (mnOY > sy ? 150 : -150); mnOY = MnVai(mnOY, sy, 22); MnPlaca(x, y, 240, rh, .8f); MnSel(gs == 3 ? x : x + 12, mnOY, gs == 3 ? 240 : w - 24, rh);
        y = topo; for (int i = 0; i < 13; i++, y += rh)
        {
            if (i == 4 || i == 7 || i == 12) y += 8 + vao; if (i == 0 || i == 4 || i == 7) y += cab;
            bool s = i == optSel; float ty = y + 11, by = y + 18; G.Text(G.small, on[i], x + 32, ty, 1.05f, MnC(s ? cW : Col.Mix(cDim, cW, .4f), 1)); uint cv = MnC(s ? cHot : Col.Mix(cDim, cW, .4f), 1); tb.Z(); float vw = 110;
            switch (i)
            {
                case 0: case 1: { int o = i == 0 ? offLocal : offYt; float bw = vx - vw - bx, zr = bx + bw * 200 / 700, p = bx + bw * (o + 200) / 700f; G.Rect(bx, by + 4, bw, 4, MnC(mnBor, .5f)); if (o != 0) G.Rect(Math.Min(zr, p), by + 4, Math.Abs(p - zr), 4, MnC(s ? cOr : cDim, .9f)); G.Rect(zr - 1, by - 2, 2, 16, MnC(cW, .5f)); G.Spr(ref G.mnPlaca, p, by + 6, 12, 22, MnC(s ? cHot : cDim, 1)); tb.I(o).S(" ms"); break; }
                case 2: tb.S(autoCal ? "ligado" : "desligado"); break;
                case 4: MnBarra(bx, by, vx - vw - bx, 12, (3.5f - approach) / 2.8f, s); tb.F1(approach).S(" s"); break;
                case 5: MnBarra(bx, by, vx - vw - bx, 12, Audio.songVol, s); tb.I((int)Math.Round(Audio.songVol * 100)).C('%'); break;
                case 6: MnBarra(bx, by, vx - vw - bx, 12, Audio.sfxVol, s); tb.I((int)Math.Round(Audio.sfxVol * 100)).C('%'); break;
                case 7: if (fpsLim == 0) tb.S("sem limite"); else if (fpsLim < 0) tb.S("igual ao monitor"); else tb.I(fpsLim); break;
                case 8: tb.S(full ? "ligada" : "desligada"); break;
                case 9: tb.S(showFps ? "ligado" : "desligado"); break;
                case 10: for (int k = 0; k < 3; k++) G.Spr(ref G.mnChama, bx + 12 + k * 26, y + 24, 24, 27, k <= efeitos ? MnC(s ? cHot : cOr, s ? 1 : .8f) : MnC(cDim, .18f)); tb.S(efeitos == 0 ? "poucos" : efeitos == 1 ? "médios" : "todos"); break;
                case 11: tb.S(tremor ? "ligado" : "desligado"); break;
            }
            if (i == 3) MnTecla("Enter", vx - 84, y + 10); else if (i < 12) G.Text(G.small, tb, vx, ty, 1.05f, cv, 2);
            if (i == 2 || i == 8 || i == 9 || i == 11) { bool v = i == 2 ? autoCal : i == 8 ? full : i == 9 ? showFps : tremor; mnCh[i] = MnVai(mnCh[i], v ? 1 : 0, 24); MnChave(bx, y + 10, mnCh[i], s); }
        }
        // o que a opção escolhida faz
        float px = x + w + 40, pw = G.VW - px - 90; Panel(px, topo, pw, mnOH); G.MnParag(G.med, on[optSel], px + 28, topo + 24, .72f, MnC(cHot, 1), pw - 56, 36, 2); float py = topo + 28 + (G.MnLarg(G.med, on[optSel], .72f) > pw - 56 ? 86 : 50); int ln = G.MnParag(G.small, onD[optSel], px + 28, py, 1, MnC(cW, .95f), pw - 56, 35, 11); mnOH = MnVai(mnOH, py + ln * 35 + 24 - topo, 24);
        G.Text(G.small, "Tudo fica salvo quando você volta.", px, topo + mnOH + 16, .9f, MnC(cDim, 1));
        x = 90; Hint("↑↓", "escolher", ref x, G.VH - 84); if (optSel == 3) Hint("Enter", "começar", ref x, G.VH - 84); else if (optSel < 12) Hint("←→", "mudar", ref x, G.VH - 84); FoneDica(ref x, G.VH - 84); Hint("Esc", "voltar", ref x, G.VH - 84); G.dx = 0; mnNovo = false;
    }

    static float mnPul;
    static void DrawCalib()
    {
        G.dx = (1 - mnE) * -26; Title("Medir o atraso"); float x = 90, y = 190, w = Math.Min(1180, G.VW - 180);
        if (!calDone)
        {
            Panel(x, y, w, 470); G.MnParag(G.med, "Aperte Espaço junto com cada batida que você ouvir.", x + 34, y + 30, .85f, MnC(cW, 1), w - 68, 46, 2); G.MnParag(G.small, "Siga só o som, de olhos fechados se ajudar. As três primeiras batidas são para pegar o ritmo.", x + 34, y + 96, 1, MnC(cDim, 1), w - 68, 34, 2);
            float p = (w - 68) / 16; mnPul = Math.Max(0, mnPul - (float)dt * 4); if (nTap != mnTocs) { mnTocs = nTap; if (nTap > 0) mnPul = 1; }
            for (int i = 0; i < 16; i++) { float cx_ = x + 34 + p * (i + .5f), s = 46 + (i == nTap - 1 ? 16 * mnPul : 0); if (i < nTap) G.Spr(ref G.glow, cx_, y + 250, 110, 110, MnC(cOr, .4f + (i == nTap - 1 ? .5f * mnPul : 0), 1)); G.Spr(ref G.mnChama, cx_, y + 250, s, s * 1.15f, i < nTap ? MnC(Col.Mix(cOr, cHot, i / 15f), 1) : MnC(cDim, .2f)); }
            float k = x + 34; G.Text(G.med, tb.Z().I(nTap).S(" de 16"), k, y + 330, 1, MnC(cHot, 1)); k = x + 34; Hint("Espaço", "bater", ref k, y + 408); x = 90; Hint("Esc", "cancelar", ref x, G.VH - 84); G.dx = 0; mnNovo = false; return;
        }
        Panel(x, y, w, 430); G.Text(G.small, "ATRASO MEDIDO", x + 34, y + 28, 1, MnC(cOr, 1)); G.Text(G.big, tb.Z().I(calRes).S(" ms"), x + 34, y + 62, 1.1f, MnC(cHot, 1)); float bw = w - 68, z = x + 34 + bw * 200 / 700, m = x + 34 + bw * Math.Max(0, Math.Min(700, calRes + 200)) / 700f; G.Rect(x + 34, y + 226, bw, 6, MnC(mnBor, .5f)); G.Rect(Math.Min(z, m), y + 226, Math.Abs(m - z), 6, MnC(cOr, 1)); G.Rect(z - 1, y + 216, 2, 26, MnC(cW, .6f)); G.Text(G.small, "0", z, y + 246, .85f, MnC(cDim, 1), 1); G.Spr(ref G.glow, m, y + 229, 90, 90, MnC(cOr, .7f, 1)); G.MnNove(ref G.mnPlaca, m - 8, y + 212, 16, 34, 5, .3f, MnC(cHot, 1), MnC(cHot, 1));
        G.Text(G.small, tb.Z().S("Variação entre as batidas: ±").I((int)Math.Round(calVar)).S(" ms"), x + 34, y + 300, 1, MnC(cW, .95f)); G.MnParag(G.small, calVar > 35 ? "As batidas variaram bastante. Repita para um resultado mais confiável." : "Batidas firmes. Pode usar este valor.", x + 34, y + 340, 1, MnC(calVar > 35 ? cRed : cHot, 1), w - 68, 34, 2);
        Hint("Enter", "usar este valor", ref x, G.VH - 84); Hint("R", "repetir", ref x, G.VH - 84); Hint("Esc", "descartar", ref x, G.VH - 84); G.dx = 0; mnNovo = false;
    }
    static int mnTocs;

    // ---------- menu do vídeo ----------
    static readonly bool[] mnPode = new bool[12]; static double mnPodeT = -9; static float mnYY, mnYH; static int mnRS = -1, mnRD; static SongInfo mnRM; static bool mnRH; static Rec mnRV; static readonly string[] mnSuf = { ":gravado|", ":rapido|", "", "", "", "", ":guitarra|", "", ":arquivo|", "", "", "" };
    static bool MnJoga(int i) { return i < 2 || i == 6 || i == 8; }
    /// moldura em volta do vídeo; por dentro só aparece enquanto ele não abre
    static void MnMoldura()
    {
        float x = Vx, y = Vy, w = Vw, h = Vh, d = G.dx; G.dx = 0; G.Rect(x, y, w, h, MnC(cBlk, .9f)); G.Rect(x - 3, y - 3, w + 6, 3, MnC(mnBor, .8f)); G.Rect(x - 3, y + h, w + 6, 3, MnC(cOr, .8f)); G.Rect(x - 3, y, 3, h, MnC(mnBor, .8f)); G.Rect(x + w, y, 3, h, MnC(mnBor, .8f)); G.Spr(ref G.mnVideo, x + w / 2, y + h / 2, 84, 84, MnC(cDim, .35f)); G.dx = d;
    }
    static void DrawYtMenu()
    {
        G.dx = (1 - mnE) * -26; if (T - mnPodeT > .2 || mnNovo) { mnPodeT = T; for (int i = 0; i < 12; i++) mnPode[i] = YOk(i); }
        MnIcone(1, 110, 66, 40, 1); G.TextFit(G.med, songs[cur].title, 146, 38, .85f, MnC(cW, 1), G.VW - 236); string s = Yt.Fail != null ? Yt.Fail : Yt.Err != 0 ? YtErr(Yt.Err) : null; MnMoldura();
        if (s != null) G.TextFit(G.small, s, 146, 84, 1, MnC(cRed, 1), Vx - 186); else if (Yt.Duration > 0) { int d = (int)Yt.Duration; G.Text(G.small, tb.Z().S("Vídeo do YouTube  ·  ").I(d / 60).C(':').I2(d % 60), 146, 84, .95f, MnC(cDim, 1)); } else G.Text(G.small, "Abrindo o vídeo…", 146, 84, .95f, MnC(cHot, 1));
        int[] od = yOrd; float w = Vx - 130, topo = 146, total = 0, sy = topo, sh = 50; for (int k = 0; k < od.Length; k++) { int i = od[k]; float h = !mnPode[i] ? 38 : MnJoga(i) ? 78 : 50; if (i == ySel) { sy = topo + 8 + total; sh = h; } total += h; }
        Panel(90, topo, w, total + 16); if (Math.Abs(mnYY - sy) > 170) mnYY = sy + (mnYY > sy ? 170 : -170); mnYY = MnVai(mnYY, sy, 22); mnYH = MnVai(mnYH, sh, 22);
        for (int z = 0; z < 2; z++)
        {
            float y = topo + 8; if (z == 1) MnSel(102, mnYY + 2, w - 24, mnYH - 4);
            for (int k = 0; k < od.Length; k++)
            {
                int i = od[k]; bool e = i == ySel, ok = mnPode[i], jo = MnJoga(i); float h = !ok ? 38 : jo ? 78 : 50, dir = 90 + w - 32; if (z == 0) { if (ok && jo) MnPlaca(102, y + 2, w - 24, h - 4, .95f); y += h; continue; }
                if (!ok) { G.Text(G.small, yo[i], 168, y + 6, .88f, MnC(cDim, .55f)); G.Text(G.small, i == 11 ? "nada a desfazer" : i == 8 ? "falta escolher o arquivo" : "ainda não existe", dir, y + 7, .8f, MnC(cDim, .55f), 2); }
                else if (jo) { G.Spr(ref G.glow, 136, y + 39, 90, 90, MnC(cOr, e ? .7f : .25f, 1)); G.Spr(ref G.mnTocar, 136, y + 39, 36, 36, MnC(e ? cW : cHot, 1)); G.TextFit(G.med, yo[i], 168, y + 21, .74f, MnC(cW, e ? 1 : .88f), w - 270); G.Text(G.small, dn[diff], dir, y + 16, .95f, MnC(e ? cW : Col.Mix(cDim, cW, .4f), 1), 2); MnChamas(diff, dir - 72, y + 55, 18, e ? 1 : .7f); }
                else G.Text(G.small, yo[i], 168, y + 11, 1.05f, MnC(e ? cW : Col.Mix(cDim, cW, .45f), 1)); y += h;
            }
        }
        string a = "", b = "";
        if (ySel == 1 || ySel == 2) { a = "O mapa rápido segue só a batida que você marcar, não a melodia."; b = "Se o andamento da música variar, as notas se afastam. Na partida, aperte T e bata de novo."; }
        else if (ySel == 3 || ySel == 0) { a = "O vídeo toca e você marca as notas com A S J K L."; b = "Segurar cria nota longa; teclas juntas viram acorde. As quatro dificuldades saem daí."; }
        else if (ySel == 11) { a = undoTxt; b = "O alinhamento de agora fica guardado."; }
        else if (ySel >= 8) { a = "O mapa sai de um arquivo seu, da pasta musicas. O som é o do vídeo."; b = "Na primeira vez, você bate o ritmo para alinhar os dois."; }
        else if (ySel == 7) { a = "Você toca de ouvido e o jogo encaixa as notas na música inteira."; b = "Faça uma vez por vídeo. O resultado fica salvo e o anterior é guardado."; }
        else if (ySel == 6) { a = mapT.pts.Count == 0 ? "Na primeira vez, o jogo alinha a música com você." : mapT.travado ? "Alinhamento salvo e travado. A partida começa direto." : "Alinhamento do jeito antigo. Recomendo refazer em Alinhar música."; b = "Notas e cores seguem a guitarra da música."; }
        else if (ySel == 4) { a = "Tira este vídeo da lista de músicas."; b = "Os mapas ficam guardados, caso você cole o link de novo."; }
        else if (ySel == 5) a = "Volta para a lista de músicas.";
        // embaixo do vídeo: dificuldade, recorde e explicação do item
        float px = Vx, pw = Vw, py = Vy + Vh + 26, ce = (pw - 24) / 4; Panel(px, py, pw, 340); G.Text(G.small, "DIFICULDADE", px + 24, py + 14, .85f, MnC(cOr, 1)); mnDif = MnVai(mnDif, diff, 22); MnSel(px + 14 + mnDif * ce, py + 46, ce - 4, 72);
        for (int d = 0; d < 4; d++) { float mx = px + 14 + (d + .5f) * ce - 2; G.Text(G.small, dn[d], mx, py + 56, .95f, MnC(d == diff ? cW : cDim, 1), 1); MnChamas(d, mx - 36, py + 97, 18, d == diff ? 1 : .7f); }
        if (mnRS != ySel || mnRD != diff || mnRM != songs[cur] || mnNovo) { mnRS = ySel; mnRD = diff; mnRM = songs[cur]; mnRH = mnSuf[ySel].Length > 0 ? recs.TryGetValue(songs[cur].id + mnSuf[ySel] + diff, out mnRV) : MnRec(songs[cur], diff, out mnRV); }
        G.Text(G.small, "Recorde", px + 24, py + 136, .95f, MnC(cDim, 1)); if (mnRH) { float rw = G.Text(G.small, tb.Z().F1(mnRV.pct).S("%  ·  sequência ").I(mnRV.combo), px + pw - 24, py + 137, .85f, MnC(cDim, 1), 2); G.Text(G.small, tb.Z().I(mnRV.score, true), px + pw - 40 - rw, py + 134, 1.1f, MnC(cHot, 1), 2); } else G.Text(G.small, "ainda não tem", px + pw - 24, py + 136, .95f, MnC(cDim, .8f), 2);
        G.Rect(px + 24, py + 176, pw - 48, 1.5f, MnC(mnBor, .4f)); int ln = G.MnParag(G.small, a, px + 24, py + 190, .95f, MnC(cW, 1), pw - 48, 31, 2); G.MnParag(G.small, b, px + 24, py + 196 + ln * 31, .95f, MnC(Col.Mix(cDim, cW, .4f), 1), pw - 48, 31, 4 - ln);
        float x = 90; Hint("↑↓", "escolher", ref x, G.VH - 84); Hint("←→", "dificuldade", ref x, G.VH - 84); Hint("Enter", "confirmar", ref x, G.VH - 84); Hint("Esc", "voltar", ref x, G.VH - 84); G.dx = 0; mnNovo = false;
    }

    // ---------- bater o tempo ----------
    static void DrawTap()
    {
        G.dx = (1 - mnE) * -26; bool arq = tabAlign && mapA.file != null; int meta = tabAlign ? 12 : 16, n = tapL.Count; float w = Vx - 130, y = 146, iw = w - 68; MnIcone(1, 110, 66, 40, 1); G.TextFit(G.med, songs[cur].title, 146, 44, .85f, MnC(cW, 1), G.VW - 236); MnMoldura();
        Panel(90, y, w, 546); G.MnParag(G.med, arq ? "Bata Espaço nas notas da música" : "Bata Espaço no tempo da música", 124, y + 26, .85f, MnC(cHot, 1), iw, 44, 2);
        G.MnParag(G.small, arq ? "Bata junto com as notas que você ouvir, desde o começo. Com 12 batidas ou mais, aperte Enter." : "Comece quando a batida entrar. Este mapa segue a batida, não a melodia.", 124, y + 90, 1, MnC(cW, .92f), iw, 34, 3);
        float p = T - lastTap < .25 ? (float)(1 - (T - lastTap) / .25) : 0, k = 1.35f + .12f * p; if (p > 0) G.Spr(ref G.glow, n < 10 ? 162 : 192, y + 300, 420, 330, MnC(cOr, p * .7f, 1)); G.Text(G.small, "BATIDAS", 124, y + 206, .92f, MnC(cOr, 1)); float nw = G.Text(G.big, tb.Z().I(n), 124, y + 236 - 6 * p, k, MnC(cW, 1)); if (n < meta) G.Text(G.med, tb.Z().S("de ").I(meta), 124 + nw + 22, y + 318, .9f, MnC(cDim, 1));
        float c = Math.Min(48, iw / meta); for (int i = 0; i < meta; i++) { float g = i == n - 1 ? 10 * p : 0; G.Spr(ref G.mnChama, 124 + c * (i + .5f), y + 432, c * .78f + g, c * .9f + g, i < n ? MnC(Col.Mix(cOr, cHot, (float)i / meta), 1) : MnC(cDim, .2f)); }
        if (frozen) G.Text(G.small, Waiting(), 124, y + 486, 1, MnC(cHot, .7f + .3f * (float)Math.Sin(T * 5))); else if (n >= meta) G.Text(G.small, arq || tabAlign ? "Já dá para alinhar. Aperte Enter." : "Quanto mais batidas, mais preciso. Enter termina.", 124, y + 486, 1, MnC(cHot, 1));
        if (fit != null)
        {
            float px = Vx, py = Vy + Vh + 26, dr = (float)fit.DriftAt(Math.Max(Yt.Duration, 60)) * 1000; bool d = n >= 8 && !tabAlign; Panel(px, py, Vw, d ? 220 : 132); G.Text(G.small, "ANDAMENTO", px + 28, py + 18, .85f, MnC(cOr, 1)); float q = G.Text(G.med, tb.Z().F1(60 / fit.per), px + 28, py + 52, 1.1f, MnC(cW, 1)); G.TextFit(G.small, "batidas por minuto", px + 42 + q, py + 70, .95f, MnC(cDim, 1), Vw - q - 60);
            if (d) { G.Text(G.small, "Desvio provável no fim da música", px + 28, py + 134, .95f, MnC(cDim, 1)); G.Text(G.small, tb.Z().S("até ").I((long)Math.Min(9999, dr)).S(" ms"), px + 28, py + 170, 1.1f, MnC(dr > 120 ? cRed : cW, 1)); }
        }
        float x = 90; Hint("Espaço", "bater", ref x, G.VH - 84); Hint("Backspace", "zerar", ref x, G.VH - 84); if (tabAlign) Hint("Enter", "alinhar e jogar", ref x, G.VH - 84); else if (n >= 16) Hint("Enter", "terminar e jogar", ref x, G.VH - 84); Hint("Esc", "pausar", ref x, G.VH - 84); G.dx = 0; mnNovo = false;
    }

    // ---------- criar mapa tocando ----------
    static readonly double[] noBeats = new double[0];
    static void DrawRec()
    {
        DrawBoard(Now_, noBeats); G.TextFit(G.small, songs[cur].title, 56, 34, 1, G.C(cW, .95f), G.VW - 620); G.Spr(ref G.spark, 66, 81, 34, 34, G.C(cRed, .55f + .45f * (float)Math.Sin(T * 5), 1)); G.Text(G.small, "Criando mapa", 88, 66, 1, G.C(cRed, 1));
        for (int i = recN.Count - 1; i >= 0; i--) { double a = clock - offF / 1000 - recN[i].t; if (a > 1.2) break; float z = 1 + (float)a * 3; G.Spr(ref G.gem[recN[i].lane], LX(recN[i].lane, z), ZY(z), LW / z, LW * .5625f / z, G.C(new Col(1, 1, 1), 1 - (float)a / 1.2f)); }   // as notas criadas sobem pela pista
        DrawFx(); G.Text(G.small, "NOTAS", 56, G.VH - 330, 1, G.C(cOr, 1)); G.Text(G.big, tb.Z().I(recN.Count), 56, G.VH - 304, .8f, G.C(cW, 1)); int s = (int)Math.Max(0, clock); G.Text(G.small, "TEMPO", 56, G.VH - 206, 1, G.C(cOr, 1)); G.Text(G.med, tb.Z().I(s / 60).C(':').I2(s % 60), 56, G.VH - 176, .9f, G.C(cW, 1));
        if (frozen) G.Text(G.small, Waiting(), cx, G.VH * .42f, 1.1f, G.C(cHot, 1), 1);
        // instruções embaixo do vídeo, à direita da pista
        float x = Vx + 30, y = Vy + Vh + 26, w = Vw - 30; Panel(x, y, w, 166); G.Text(G.small, "Toque o que você ouvir", x + 28, y + 18, 1.05f, G.C(cW, 1)); float kx = x + 28; for (int l = 0; l < 5; l++) { if (press[l] > 0) G.Spr(ref G.glow, kx + 19, y + 80, 100, 100, G.C(G.lane[l], press[l] * .8f, 1)); kx += MnTecla(kn[l], kx, y + 66) + 10; G.Rect(kx - 44, y + 103, 30, 3, G.C(G.lane[l], 1)); } kx = x + 28; Hint("Esc", "salvar ou descartar", ref kx, y + 122);
    }

    static void MenuStep(float fd)
    {
        if (scr != mnScr) { mnScr = scr; mnNovo = true; mnT = scr == Scr.Menu || scr == Scr.Loading || scr == Scr.Options || scr == Scr.Calib || scr == Scr.YtMenu || scr == Scr.Tap ? 0 : 1; }
        if (mnT < 1) { mnT = Math.Min(1, mnT + fd * 6.5f); float q = 1 - mnT; mnE = 1 - q * q * q; mnA = mnE; } else mnE = mnA = 1;
    }
}
