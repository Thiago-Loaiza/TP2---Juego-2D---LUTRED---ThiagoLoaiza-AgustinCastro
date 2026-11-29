using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace LutredLibrary.Graphics;

public sealed class Camara2D
{
    public Vector2 Posicion { get; private set; }
    private Vector2 _anticipacion;

    public void Seguir(Vector2 objetivo)
    {
        _anticipacion = Vector2.Zero;
        Posicion = objetivo;
    }

    public void Seguir(Vector2 objetivo, Vector2 desplazamiento, float segundos, bool anticipar)
    {
        if (!anticipar) { Seguir(objetivo); return; }
        Vector2 destino = desplazamiento.LengthSquared() > 0.0001f
            ? Vector2.Normalize(desplazamiento) * 160f : Vector2.Zero;
        float suavizado = 1f - System.MathF.Exp(-9f * segundos);
        _anticipacion = Vector2.Lerp(_anticipacion, destino, suavizado);
        Posicion = objetivo + _anticipacion;
    }

    public Matrix ObtenerTransformacion(Viewport viewport)
    {
        return Matrix.CreateTranslation(-Posicion.X, -Posicion.Y, 0f)
            * Matrix.CreateTranslation(viewport.Width * 0.5f, viewport.Height * 0.5f, 0f);
    }
}
