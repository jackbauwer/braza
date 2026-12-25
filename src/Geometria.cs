// Geometria da pista. CONGELADA: o alinhamento das músicas foi feito a olho com estas contas (ver YT_ em Alinhar.cs).
using System;
using System.Collections.Generic;

static partial class Game
{
    static float hitY = 925, hz = 80, cx; const float LW = 134, ZF = 5.2f, ZN = .82f;
    static float LX(int l, float z) { return cx + (l - 2) * LW / z; }
    static float ZY(float z) { return hz + (hitY - hz) / z; }
    static float ZT(double d) { float z = 1 + (float)(d / approach) * 4.2f; return z < .80f ? .80f : z; }
    static float Fade(float z) { float f = (5.2f - z) / .8f; return f < 0 ? 0 : f > 1 ? 1 : f; }
}
