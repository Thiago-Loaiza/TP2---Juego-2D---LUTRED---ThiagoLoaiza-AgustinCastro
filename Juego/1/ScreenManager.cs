using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace _1;

// Resoluciones de dibujo y presentacion; las coordenadas del mundo no cambian.
public static class ScreenManager
{
    public const int AnchoOriginal = 1280;
    public const int AltoOriginal = 720;
    public const int AnchoArcade = 800;
    public const int AltoArcade = 600;

    public static bool Nativo => Game1.Arcade;
    public static int AnchoVirtual => Nativo ? 960 : AnchoOriginal;
    public static int AltoVirtual => AltoOriginal;
    public static int AnchoVentana => Nativo ? AnchoArcade : AnchoOriginal;
    public static int AltoVentana => Nativo ? AltoArcade : AltoOriginal;
    public static Viewport Vista => new(0, 0, AnchoVirtual, AltoVirtual);
    // En Arcade las letras pasan de 960x720 a 800x600. El filtrado
    // lineal conserva trazos finos que PointClamp puede descartar.
    public static SamplerState FiltroInterfaz => Nativo ? SamplerState.LinearClamp : SamplerState.PointClamp;

    public static Rectangle AreaPresentacion(int ancho, int alto)
    {
        float escala = Math.Min(ancho / (float)AnchoVirtual, alto / (float)AltoVirtual);
        int w = Math.Max(1, (int)Math.Round(AnchoVirtual * escala));
        int h = Math.Max(1, (int)Math.Round(AltoVirtual * escala));
        return new Rectangle((ancho - w) / 2, (alto - h) / 2, w, h);
    }

    // Recorta el centro de un fondo panoramico, sin estirar sus figuras.
    public static Rectangle RecortarFondo(Rectangle origen)
    {
        if (!Nativo) return origen;
        int ancho = origen.Height * AnchoVirtual / AltoVirtual;
        return new Rectangle(origen.X + (origen.Width - ancho) / 2, origen.Y, ancho, origen.Height);
    }
}
