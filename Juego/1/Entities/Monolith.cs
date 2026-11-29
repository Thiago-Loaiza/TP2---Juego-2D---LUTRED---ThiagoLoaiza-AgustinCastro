using System;
using _1.Colisiones;
using LutredLibrary;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Audio;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;

namespace _1.Entities;

public enum ResultadoMonolith { Nada, Parreado, ParreadoJabalina, Golpe }

public sealed class Monolith
{
    public const int MaximoInstancias = 6;
    public const float RadioExplosion = 200f;
    private const float DistanciaObservacion = 235f;
    private const float DuracionAviso = 2f, DuracionCaida = 1.5f;
    private const float DuracionExplosion = 1f, DuracionRebote = 0.65f;
    private const float EscalaCuerpo = 0.65f;
    private const float DuracionPreparacionCaida = 1.25f;
    private enum Estado { Oculto, Observando, Avisando, Cayendo, Explosion, Rebote }
    private Estado _estado;
    private float _tiempo, _espera, _reloj, _rotacion;
    private const float DuracionObservacion = 5f;
    private const float DuracionFundidoEntrada = 0.5f;
    private Vector2 _posicion, _objetivo, _inicioCaida, _retrocesoCaida, _direccionRebote, _mirada;
    private Vector2 _centroAnterior;
    private float _anguloVuelo, _faseVuelo;
    private Texture2D _cuerpo, _ojo, _zona, _explosion;
    private SoundEffectInstance _alarma, _sonidoExplosion, _idle1, _idle2, _parried;
    private bool _segundoIdle;

    public Monolith(int indice) => _espera = 1f + indice * 0.8f + Random.Shared.NextSingle() * 0.6f;

    public void LoadContent(ContentManager content)
    {
        const string sprites = "Sprites/Enemies/Monolith/";
        const string sfx = "SFX/Entities/Monolith/";
        _cuerpo = content.Load<Texture2D>(sprites + "Monolith-Sheet");
        _ojo = content.Load<Texture2D>(sprites + "Monolith_Eye");
        _zona = content.Load<Texture2D>(sprites + "Zona-Sheet");
        Texture2D original = content.Load<Texture2D>(sprites + "Explosion");
        var pixeles = new Color[original.Width * original.Height];
        original.GetData(pixeles);
        for (int i = 0; i < pixeles.Length; i++)
        {
            Color pixel = pixeles[i];
            byte gris = (byte)Math.Clamp((int)MathF.Round(pixel.R * 0.299f + pixel.G * 0.587f + pixel.B * 0.114f), 0, 255);
            pixeles[i] = new Color(gris, gris, gris, pixel.A);
        }
        _explosion = new Texture2D(Core.GraphicsDevice, original.Width, original.Height);
        _explosion.SetData(pixeles);
        _alarma = Core.Audio.CreateSoundEffectInstance(content.Load<SoundEffect>(sfx + "Alarm"), volume: 1f, isLooped: true);
        _sonidoExplosion = Core.Audio.CreateSoundEffectInstance(content.Load<SoundEffect>(sfx + "Explosion"));
        _idle1 = Core.Audio.CreateSoundEffectInstance(content.Load<SoundEffect>(sfx + "Idle1"), volume: 0.65f);
        _idle2 = Core.Audio.CreateSoundEffectInstance(content.Load<SoundEffect>(sfx + "Idle2"), volume: 0.65f);
        _parried = Core.Audio.CreateSoundEffectInstance(content.Load<SoundEffect>(sfx + "Parried"));
    }

    private static Vector2 Normalizar(Vector2 vector, Vector2 alternativa) => vector.LengthSquared() > 0.0001f
        ? Vector2.Normalize(vector) : alternativa;

    private void Cambiar(Estado estado) { _estado = estado; _tiempo = 0f; }

    private void Ocultar()
    {
        Cambiar(Estado.Oculto);
        // La espera comienza al terminar la explosion o el rebote, antes de reaparecer.
        _espera = 7f + Random.Shared.NextSingle() * 3f;
    }

    private void Aparecer(Vector2 centro)
    {
        float angulo = Random.Shared.NextSingle() * MathHelper.TwoPi;
        _anguloVuelo = angulo;
        _faseVuelo = Random.Shared.NextSingle() * MathHelper.TwoPi;
        _centroAnterior = centro;
        _posicion = centro + new Vector2(MathF.Cos(angulo), MathF.Sin(angulo)) * DistanciaObservacion;
        _rotacion = 0f;
        _segundoIdle = false;
        Cambiar(Estado.Observando);
        Core.Audio.PlaySoundEffect(_idle1, restart: true);
    }

    private void Volar(Vector2 centro, Vector2 centroCamara, float dt)
    {
        // Hereda el desplazamiento real de Sinner, incluido correr y las mejoras.
        _posicion += centro - _centroAnterior;
        _anguloVuelo += dt * (0.72f + 0.35f * MathF.Sin(_reloj * 2.1f + _faseVuelo));
        float radio = DistanciaObservacion + (_estado == Estado.Avisando ? 65f : 0f)
            + 35f * MathF.Sin(_reloj * 2.7f + _faseVuelo);
        Vector2 destino = centro + new Vector2(MathF.Cos(_anguloVuelo) * radio,
            MathF.Sin(_anguloVuelo) * radio * 0.72f);
        _posicion = Vector2.Lerp(_posicion, destino, 1f - MathF.Exp(-7f * dt));
        // Mantener el sprite completo dentro de la vista, incluso con camara anticipada.
        float margen = 100f * EscalaCuerpo * MathF.Sqrt(2f) + 8f;
        Vector2 mitad = new(Game1.VistaPartida.Width * 0.5f - margen, Game1.VistaPartida.Height * 0.5f - margen);
        _posicion = Vector2.Clamp(_posicion, centroCamara - mitad, centroCamara + mitad);
        _centroAnterior = centro;
    }

    public ResultadoMonolith Update(GameTime gameTime, Sinner sinner, Vector2 centroCamara)
    {
        float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
        Vector2 centro = sinner.Colision.Centro;
        _reloj += dt;
        _tiempo += dt;
        _mirada = Normalizar(centro - _posicion, Vector2.Zero);
        switch (_estado)
        {
            case Estado.Oculto:
                if (_tiempo >= _espera)
                {
                    Aparecer(centro);
                    Volar(centro, centroCamara, dt);
                }
                break;
            case Estado.Observando:
                Volar(centro, centroCamara, dt);
                if (!_segundoIdle && _tiempo >= DuracionObservacion * 0.5f)
                {
                    _segundoIdle = true;
                    Core.Audio.PlaySoundEffect(_idle2, restart: true);
                }
                if (_tiempo >= DuracionObservacion)
                {
                    _objetivo = centro;
                    Cambiar(Estado.Avisando);
                    Core.Audio.StopSoundEffect(_idle1);
                    Core.Audio.StopSoundEffect(_idle2);
                    Core.Audio.PlaySoundEffect(_alarma, restart: true);
                }
                break;
            case Estado.Avisando:
                Volar(centro, centroCamara, dt);
                if (_alarma.State == SoundState.Stopped) Core.Audio.PlaySoundEffect(_alarma);
                _objetivo = centro;
                Apuntar(_objetivo);
                if (_tiempo >= DuracionAviso)
                {
                    _inicioCaida = _posicion;
                    _retrocesoCaida = _inicioCaida + Normalizar(_inicioCaida - _objetivo, Vector2.UnitY) * 150f;
                    Cambiar(Estado.Cayendo);
                }
                break;
            case Estado.Cayendo:
                if (_alarma.State == SoundState.Stopped) Core.Audio.PlaySoundEffect(_alarma);
                float progreso = Math.Clamp((_tiempo - DuracionPreparacionCaida) / (DuracionCaida - DuracionPreparacionCaida), 0f, 1f);
                Apuntar(_objetivo);
                _posicion = _tiempo < DuracionPreparacionCaida
                    ? Vector2.SmoothStep(_inicioCaida, _retrocesoCaida, _tiempo / DuracionPreparacionCaida)
                    : Vector2.Lerp(_retrocesoCaida, _objetivo, progreso * progreso);
                if (sinner.PuedeAvisarPrecipitacion && DuracionCaida - _tiempo <= Sinner.HorizontePrecipitacion)
                {
                    var futura = new CirculoColision(centro + sinner.VelocidadActual * Math.Max(0f, DuracionCaida - _tiempo), sinner.Colision.Radio);
                    if (futura.Toca(new CirculoColision(_objetivo, RadioExplosion))) sinner.AvisarPrecipitacion();
                }
                if (progreso >= 1f) return Impactar(sinner);
                break;
            case Estado.Explosion:
                if (_tiempo >= DuracionExplosion) Ocultar();
                break;
            case Estado.Rebote:
                _posicion += _direccionRebote * (600f * dt * Math.Max(0f, 1f - _tiempo / DuracionRebote));
                _rotacion += dt * 12f;
                if (_tiempo >= DuracionRebote) Ocultar();
                break;
        }
        _mirada = Normalizar((_estado == Estado.Cayendo ? _objetivo : centro) - _posicion, Vector2.Zero);
        return ResultadoMonolith.Nada;
    }

    private void Apuntar(Vector2 objetivo)
    {
        Vector2 direccion = Normalizar(objetivo - _posicion, Vector2.UnitY);
        _rotacion = MathF.Atan2(direccion.Y, direccion.X) - MathHelper.PiOver2;
    }

    private ResultadoMonolith Impactar(Sinner sinner)
    {
        Core.Audio.StopSoundEffect(_alarma);
        var cuerpo = new CirculoColision(_objetivo, 55f * EscalaCuerpo / 0.8f);
        bool jabalina = sinner.Jabalina?.Toca(cuerpo, _objetivo, this) == true;
        if (jabalina || (sinner.PuedeParrear && sinner.ColisionParry.Toca(cuerpo)))
        {
            Vector2 origen = jabalina ? sinner.Jabalina.Colision.Centro : sinner.ColisionParry.Centro;
            _direccionRebote = Normalizar(_objetivo - origen, Normalizar(_inicioCaida - _objetivo, Vector2.UnitX));
            Cambiar(Estado.Rebote);
            Core.Audio.PlaySoundEffect(_parried, restart: true);
            return jabalina ? ResultadoMonolith.ParreadoJabalina : ResultadoMonolith.Parreado;
        }
        Cambiar(Estado.Explosion);
        Core.Audio.PlaySoundEffect(_sonidoExplosion, restart: true);
        return sinner.Colision.Toca(new CirculoColision(_objetivo, RadioExplosion))
            ? ResultadoMonolith.Golpe : ResultadoMonolith.Nada;
    }

    public void DrawZona(SpriteBatch batch)
    {
        if (_estado != Estado.Avisando && _estado != Estado.Cayendo) return;
        int cuadro = (int)(_reloj / 0.1f) % 7;
        float pulso = 0.6f * (0.75f + 0.25f * MathF.Sin(_reloj * 12f));
        // La hoja de 400 tiene un contorno interior de aproximadamente 350 px.
        batch.Draw(_zona, _objetivo, new Rectangle(cuadro * 400, 0, 400, 400), Color.White * pulso,
            0f, new Vector2(200f), RadioExplosion / 175f, SpriteEffects.None, 0f);
    }

    public void Draw(SpriteBatch batch)
    {
        if (_estado == Estado.Oculto) return;
        if (_estado == Estado.Explosion)
        {
            float progreso = Math.Clamp(_tiempo / DuracionExplosion, 0f, 1f);
            int cuadroExplosion = Math.Min(7, (int)(progreso * 8));
            batch.Draw(_explosion, _objetivo, new Rectangle(cuadroExplosion * 48, 0, 48, 48),
                Color.White * (1f - MathHelper.SmoothStep(0f, 1f, Math.Clamp((progreso - 0.6f) / 0.4f, 0f, 1f))), 0f, new Vector2(24f),
                RadioExplosion * 2f / 48f, SpriteEffects.None, 0f);
            return;
        }
        int cuadro = (int)(_reloj / 0.12f) % 8;
        float alfa = _estado switch
        {
            Estado.Observando => MathHelper.SmoothStep(0f, 1f, Math.Clamp(_tiempo / DuracionFundidoEntrada, 0f, 1f)),
            Estado.Rebote => 1f - MathHelper.SmoothStep(0f, 1f, Math.Clamp(_tiempo / DuracionRebote, 0f, 1f)),
            _ => 1f
        };
        batch.Draw(_cuerpo, _posicion, new Rectangle(cuadro * 200, 0, 200, 200), Color.White * alfa,
            _rotacion, new Vector2(100f), EscalaCuerpo, SpriteEffects.None, 0f);
        // El ojo mira a Sinner durante el vuelo y al objetivo fijo durante la caida.
        Vector2 cabeza = new Vector2(cuadro is 1 or 2 or 3 ? 8f : cuadro is 5 or 6 or 7 ? -8f : 0f, -42f);
        Vector2 posicionOjo = _posicion + Vector2.Transform(cabeza * EscalaCuerpo, Matrix.CreateRotationZ(_rotacion))
            + _mirada * 18f * EscalaCuerpo;
        batch.Draw(_ojo, posicionOjo, null, Color.White * alfa, 0f,
            new Vector2(_ojo.Width, _ojo.Height) * 0.5f, EscalaCuerpo, SpriteEffects.None, 0f);
    }

    public void DetenerSonidos()
    {
        Core.Audio.StopSoundEffect(_alarma);
        Core.Audio.StopSoundEffect(_sonidoExplosion);
        Core.Audio.StopSoundEffect(_idle1);
        Core.Audio.StopSoundEffect(_idle2);
        Core.Audio.StopSoundEffect(_parried);
    }

    public void UnloadContent()
    {
        DetenerSonidos();
        foreach (var sonido in new[] { _alarma, _sonidoExplosion, _idle1, _idle2, _parried }) Core.Audio.ReleaseSoundEffect(sonido);
        _explosion?.Dispose();
    }
}
