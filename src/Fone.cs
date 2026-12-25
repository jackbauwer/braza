// "Você trocou de fone?": quando o atraso muda muito, os alinhamentos já feitos precisam saber se mudou o fone ou só a medida.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

static unsafe partial class Game
{
    class FoneA { public string rel, titulo; public int de; public bool bak; }
    const int FONEMIN = 30; static int foneV = int.MinValue; static readonly List<FoneA> foneL = new List<FoneA>(); static int foneTem = -1;
    const string FONEH = "dados/youtube/fone.txt";

    /// alinhamentos travados guardam o atraso que valia quando foram feitos; os outros não dizem nada e ficam de fora
    static List<FoneA> FoneLe()
    {
        List<FoneA> o = new List<FoneA>(); string d = P("dados/youtube"); if (!Directory.Exists(d)) return o;
        foreach (string f in Directory.GetFiles(d)) { string n = Path.GetFileName(f), b = n.EndsWith(".bak") ? n.Substring(0, n.Length - 4) : n; if (!b.EndsWith(".alinhamento.txt") && !b.EndsWith(".arquivo.txt")) continue; int a; if (!FoneAtr(File.ReadAllText(f), out a)) continue; string id = b.Substring(0, b.IndexOf('.')); foreach (SongInfo s in songs) if (s.vid == id) { o.Add(new FoneA { rel = YF(n), titulo = s.title, de = a, bak = b != n }); break; } }
        return o;
    }
    static bool FoneAtr(string x, out int a) { a = 0; bool t = false, tem = false; foreach (string l in x.Split('\n')) { if (l.StartsWith("travado")) t = true; else if (l.StartsWith("atraso ")) tem = int.TryParse(l.Substring(7).Trim(), out a); } return t && tem; }
    /// só na lista de músicas, e só quando o valor é novo: responder "depois" cala a pergunta até o jogo abrir de novo ou o atraso mudar
    static void FoneVe()
    {
        if (offYt == foneV || robo || hidden && Environment.GetEnvironmentVariable("BRASA_FONE") == null) return; foneV = offYt;
        try { foneL.Clear(); foneL.AddRange(FoneLe()); foreach (FoneA a in foneL) if (!a.bak && Math.Abs(a.de - offYt) > FONEMIN && Math.Abs(FoneSetas(a)) >= FONEMIN) { Guarda(a.rel, "anteriores"); Write(a.rel, FoneMuda(File.ReadAllText(P(a.rel)), offYt, 0)); a.de = offYt; } if (foneL.Exists(x => !x.bak && Math.Abs(x.de - offYt) > FONEMIN)) { scr = Scr.Fone; Audio.Sfx(Audio.sMove); } } catch (Exception e) { Log(e.ToString()); }
    }
    /// quanto a música já foi movida com as setas numa partida com o atraso de agora (ms): se foi, ela já está acertada de ouvido e não pode andar de novo
    static double FoneSetas(FoneA a)
    {
        string id = Path.GetFileName(a.rel); id = id.Substring(0, id.IndexOf('.')); double s = 0; if (!Directory.Exists(P("dados/partidas"))) return 0;
        foreach (string f in Directory.GetFiles(P("dados/partidas"), "*_yt_" + id + ".txt")) { double u = 0; foreach (string l in File.ReadAllLines(f)) { if (!l.StartsWith("M;") && !l.StartsWith("B;")) continue; string[] q = l.Split(';'); double at; if (q.Length > 3 && double.TryParse(q[3], NumberStyles.Float, Ci, out at) && Math.Abs(at - offYt) < 5) { double v = double.Parse(q[2], Ci); u = v == 0 ? 0 : u + v; } } s += u; }     // valor 0 é o Backspace: volta ao começo da partida
        return s;
    }
    /// troca o atraso de referência; com d diferente de zero, move também todos os pontos (segundos do vídeo)
    static string FoneMuda(string x, int novo, double d)
    {
        string[] l = x.Split('\n'); for (int i = 0; i < l.Length; i++) { if (l[i].StartsWith("atraso ")) l[i] = "atraso " + novo; else if (d != 0 && l[i].StartsWith("ponto ")) { string[] a = l[i].Trim().Split(' '); l[i] = "ponto " + a[1] + " " + (double.Parse(a[2], Ci) + d).ToString("F4", Ci); } }
        return string.Join("\n", l);
    }
    /// sim: as notas seguem o atraso novo. Não: a nota chega na linha no mesmo instante de antes, então o ponto anda o contrário da medida.
    static void FoneResp(bool sim)
    {
        try
        {
            string h = DateTime.Now.ToString("yyyy-MM-dd HH:mm", Ci) + ";" + (sim ? "sim" : "nao") + ";" + offYt; int n = 0; List<FoneA> feitos = new List<FoneA>();
            foreach (FoneA a in foneL) { if (a.de == offYt) continue; if (!a.bak) Guarda(a.rel, "anteriores"); h += ";" + Path.GetFileName(a.rel) + "=" + a.de; feitos.Add(a); }
            Write(FONEH, (File.Exists(P(FONEH)) ? File.ReadAllText(P(FONEH)) : "") + h + "\n");     // o histórico vem antes: se faltar luz no meio, desfazer ainda reconhece o que mudou
            foreach (FoneA a in feitos) { Write(a.rel, FoneMuda(File.ReadAllText(P(a.rel)), offYt, sim ? 0 : (a.de - offYt) / 1000.0)); if (!a.bak) n++; }
            Say((sim ? "Certo: fone novo. As músicas seguem o atraso novo" : "Certo: mesmo fone. " + n + (n == 1 ? " música mantém" : " músicas mantêm") + " as notas no lugar") + ". Em Opções, Z desfaz"); Audio.Sfx(Audio.sOk);
        }
        catch (Exception e) { Log(e.ToString()); Say("Não consegui salvar a resposta"); }
        foneTem = -1; scr = Scr.Menu;
    }
    static bool FoneTem { get { if (foneTem < 0) { foneTem = 0; try { if (File.Exists(P(FONEH))) foreach (string l in File.ReadAllLines(P(FONEH))) if (l.Length > 0 && !l.StartsWith("desfeita;")) foneTem = 1; } catch (Exception e) { Log(e.ToString()); } } return foneTem == 1; } }
    /// desfaz a última resposta pela conta inversa: ajustes feitos depois dela continuam. Música realinhada com outro atraso fica como está.
    static void FoneDesfaz()
    {
        if (!FoneTem) return; try
        {
            string[] l = File.ReadAllLines(P(FONEH)); int i = Array.FindLastIndex(l, x => x.Length > 0 && !x.StartsWith("desfeita;")); string[] a = l[i].Split(';'); int novo = int.Parse(a[2]), n = 0;
            for (int k = 3; k < a.Length; k++) { int q = a[k].LastIndexOf('='), de = int.Parse(a[k].Substring(q + 1)), at; string rel = YF(a[k].Substring(0, q)); if (!File.Exists(P(rel))) continue; string x = File.ReadAllText(P(rel)); if (!FoneAtr(x, out at) || at != novo) continue; if (!rel.EndsWith(".bak")) { Guarda(rel, "anteriores"); n++; } Write(rel, FoneMuda(x, de, a[1] == "sim" ? 0 : (novo - de) / 1000.0)); }
            l[i] = "desfeita;" + l[i]; Write(FONEH, string.Join("\n", l) + "\n"); Say("Resposta desfeita em " + n + (n == 1 ? " música" : " músicas") + ". A pergunta volta ao sair das opções"); Audio.Sfx(Audio.sOk);
        }
        catch (Exception e) { Log(e.ToString()); Say("Não consegui desfazer"); }
        foneTem = -1; foneV = int.MinValue;
    }
    static void FoneTecla(int vk, bool rep) { if (rep) return; if (vk == 'S') FoneResp(true); else if (vk == 'N') FoneResp(false); else if (vk == 27) { Audio.Sfx(Audio.sBack); scr = Scr.Menu; Say("Nada mudou. Pergunto de novo quando o jogo abrir"); } }
    static void FoneDica(ref float x, float y) { if (FoneTem) Hint("Z", "desfazer a resposta sobre o fone", ref x, y); }
    static void DrawFone()
    {
        Title("Você trocou de fone?"); float x = 90, y = 176, w = Math.Min(1180, G.VW - 180); List<FoneA> v = foneL.FindAll(q => !q.bak && Math.Abs(q.de - offYt) > FONEMIN); int m = Math.Min(4, v.Count); Panel(x, y, w, 96 + m * 38);
        G.TextFit(G.small, "O atraso agora é " + offYt + " ms. " + (v.Count == 1 ? "Esta música foi alinhada" : "Estas músicas foram alinhadas") + " com outro valor:", x + 34, y + 24, 1, MnC(cW, 1), w - 68);
        for (int i = 0; i < m; i++) { G.TextFit(G.small, v[i].titulo, x + 34, y + 68 + i * 38, 1, MnC(cHot, 1), w - 330); G.Text(G.small, tb.Z().S("alinhada com ").I(v[i].de).S(" ms"), x + w - 270, y + 68 + i * 38, 1, MnC(cDim, 1)); }
        y += 96 + m * 38 + 18; if (v.Count > m) { G.Text(G.small, tb.Z().S("e mais ").I(v.Count - m), x + 34, y - 6, 1, MnC(cDim, 1)); y += 34; }
        Panel(x, y, w, 104); float k = x + 34; k += MnTecla("S", k, y + 20) + 14; G.TextFit(G.small, "Sim, é outro fone", k, y + 20, 1.1f, MnC(cHot, 1), w - 120); G.TextFit(G.small, "As músicas passam a usar o atraso novo.", k, y + 58, 1, MnC(cW, .95f), w - 120);
        y += 118; Panel(x, y, w, 104); k = x + 34; k += MnTecla("N", k, y + 20) + 14; G.TextFit(G.small, "Não, é o mesmo fone. Só a medida mudou", k, y + 20, 1.1f, MnC(cHot, 1), w - 120); G.TextFit(G.small, "As notas ficam no mesmo lugar em relação ao som. Nada para refazer.", k, y + 58, 1, MnC(cW, .95f), w - 120);
        G.Text(G.small, "Guardo uma cópia antes. Dá para desfazer em Opções.", x, y + 124, 1, MnC(cDim, 1)); Hint("Esc", "decidir depois", ref x, G.VH - 84);
    }
}
