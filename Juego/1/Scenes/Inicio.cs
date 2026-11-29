using System;
using System.Collections.Generic;
using Gum.Forms.Controls;
using Gum.Wireframe;
using LutredLibrary;
using LutredLibrary.Scenes;
using LutredLibrary.Graphics;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using MonoGameGum;
using _1.UI;

namespace _1.Scenes;

public class Inicio : Escena
{
    private readonly Action<Escena> _cambiarEscena;
    private BotonAnimado _jugar;
    private BotonAnimado _opciones;
    private BotonAnimado _records;
    private ListaOpciones _listaOpciones;
    private BotonAnimado _botonMusica;
    private BotonAnimado _botonCreditos;
    private BotonAnimado _botonControles;
    private BotonAnimado _botonSalir, _botonMisc;
    private ModalControles _controles;
    public bool ControlesAbiertos => _controles?.Abierto == true;
    public void CerrarControles() => _controles?.Cerrar();
    public void DibujarControles() => _controles?.Draw();
    private BotonAnimado _volver;
    private Panel _panelInicio;
    private Panel _panelOpciones;
    private SpriteFont _fuenteOpciones;
    private MarcoNinePatchAnimado _marcoAvisoArcade;
    private float _tiempoAvisoArcade;
    private static bool _controlesArcadeVistos;
    private const float DuracionMantenerControles = 2.5f;
    private static readonly Keys[] BotonesArcade = { Keys.Space, Keys.H, Keys.J, Keys.B, Keys.N, Keys.M };
    private Keys? _botonMantenido;
    private float _tiempoMantenerControles;
    private bool _bloquearHastaSoltar;
    private bool _aceptarPendiente;
    private readonly RepeticionNavegacion _verticalArcade = new(), _horizontalArcade = new();
    private const float DuracionFase = 0.28f;
    private const float DesplazamientoTransicion = 90f;
    private bool _enTransicion;
    private bool _entrando;
    private bool _destinoOpciones;
    private bool _abrirCreditos;
    private bool _abrirRecords;
    private bool _abrirMisc;
    private bool _iniciarPrevia;
    private const float DuracionOscurecimiento = 0.85f;
    private Texture2D _pixelFundido;
    private float _tiempoTransicion;
    private float _opacidadInterfaz = 1f;
    private float _desplazamientoInterfaz;
    public bool OpcionesAbiertas => _panelOpciones?.IsVisible == true;
    public bool EnTransicion => _enTransicion;
    private AnimatedSprite _titulo;
    private AnimatedSprite _fondoInicio;
    private Texture2D _hojaBoton;
    private Texture2D _hojaCreditos;
    private Texture2D _hojaMusica;
    private Texture2D _hojaMusicaSilenciada;
    private Texture2D _hojaMisc;
    private readonly List<BotonAnimado> _botones = new();
    private KeyboardState _tecladoAnterior = Keyboard.GetState();

    public Inicio(Action<Escena> cambiarEscena, bool animarEntrada = false)
    {
        _cambiarEscena = cambiarEscena;
        if (animarEntrada)
        {
            _enTransicion = true;
            _entrando = true;
            _opacidadInterfaz = 0f;
            _desplazamientoInterfaz = DesplazamientoTransicion;
        }
    }

    protected override void LoadContent()
    {
        _pixelFundido = new Texture2D(Core.GraphicsDevice, 1, 1);
        _pixelFundido.SetData(new[] { Color.White });
        Texture2D hojaFondo = Content.Load<Texture2D>("Backgrounds/Sprite-Fondo1-Sheet");
        var cuadrosFondo = new List<TextureRegion>();
        for (int x = 0; x < hojaFondo.Width; x += 1280)
            cuadrosFondo.Add(new TextureRegion(hojaFondo, x, 0, 1280, 720));
        _fondoInicio = new AnimatedSprite(new Animation(cuadrosFondo, TimeSpan.FromSeconds(0.12)));
        _fuenteOpciones = Content.Load<SpriteFont>("Fonts/PMingLiU Regular/Opciones");
        if (Game1.Arcade)
        {
            _marcoAvisoArcade = new MarcoNinePatchAnimado(Content.Load<Texture2D>("Sprites/UI/Cuadro-Sheet"), 9);
        }
        _hojaBoton = Content.Load<Texture2D>("Sprites/UI/Buttons/Button-Sheet");
        _hojaCreditos = Content.Load<Texture2D>("Sprites/UI/Buttons/Buttons_50x50/Button-Credits-Sheet");
        _hojaMusica = Content.Load<Texture2D>("Sprites/UI/Buttons/Buttons_50x50/Button-Music-Sheet");
        _hojaMusicaSilenciada = Content.Load<Texture2D>("Sprites/UI/Buttons/Buttons_50x50/Button-Music-NO-Sheet");
        _hojaMisc = Content.Load<Texture2D>("Sprites/UI/Buttons/Buttons_50x50/Button-Misc-Sheet");
        Texture2D hojaTitulo = Content.Load<Texture2D>("Sprites/UI/Titulo-Sheet");
        var cuadrosTitulo = new List<TextureRegion>();
        for (int i = 0; i < 16; i++)
        {
            cuadrosTitulo.Add(new TextureRegion(hojaTitulo, i * 800, 0, 800, 400));
        }
        _titulo = new AnimatedSprite(new Animation(cuadrosTitulo, TimeSpan.FromSeconds(0.12)))
        {
            Origin = new Vector2(400, 200)
        };
    }

    public override void Initialize()
    {
        base.Initialize();

        var panel = new Panel();
        _panelInicio = panel;
        panel.Dock(Dock.Fill);
        panel.AddToRoot();

        _jugar = AgregarBoton(panel, "Jugar", -50);
        _jugar.Click += Jugar;
        _opciones = AgregarBoton(panel, "Opciones", 85);
        _opciones.Click += AbrirOpciones;
        _records = AgregarBoton(panel, "Records", 220);
        _records.Click += AbrirRecords;

        // Musica, Misc, Creditos y Controles, con 12 px de separacion.
        _botonMusica = AgregarBotonInferior(panel,
            OpcionesJuego.SilenciarMusica ? _hojaMusicaSilenciada : _hojaMusica, -210);
        _botonMusica.Click += CambiarMusica;
        _botonMisc = AgregarBotonInferior(panel, _hojaMisc, -148);
        _botonMisc.Click += AbrirMisc;
        _botonCreditos = AgregarBotonInferior(panel, _hojaCreditos, -86);
        _botonCreditos.Click += AbrirCreditos;
        _botonControles = AgregarBotonInferior(panel,
            Content.Load<Texture2D>("Sprites/UI/Buttons/Buttons_50x50/ButtonQUE-Sheet"), -24, 6);
        _botonControles.Click += AbrirControles;
        _controles = new ModalControles();
        if (Game1.Arcade)
        {
            _botonSalir = new BotonAnimado(_hojaBoton, 400, 200, 9,
                TimeSpan.FromSeconds(0.12), new Rectangle(32, 32, 336, 136))
            { Text = "Salir", Width = 150, Height = 60 };
            _botonSalir.Anchor(Anchor.BottomLeft);
            _botonSalir.X = 24;
            _botonSalir.Y = -24;
            _botonSalir.Click += SalirArcade;
            panel.AddChild(_botonSalir);
            _botones.Add(_botonSalir);
        }

        _panelOpciones = new Panel();
        _panelOpciones.Dock(Dock.Fill);
        _panelOpciones.AddToRoot();
        _listaOpciones = new ListaOpciones(incluirFun: true);
        _volver = AgregarBoton(_panelOpciones, "Volver", 240);
        _volver.Click += Volver;
        _panelOpciones.IsVisible = false;
        _jugar.IsFocused = true;
        _panelInicio.Y = _desplazamientoInterfaz;
        foreach (BotonAnimado boton in _botones)
        {
            boton.Opacidad = _opacidadInterfaz;
            boton.Update(new GameTime());
        }
    }

    private void SalirArcade(object sender, EventArgs args)
    {
        if (Game1.Arcade && !_enTransicion && !OpcionesAbiertas && !ControlesAbiertos)
            Core.Instance.Exit();
    }

    private void AbrirOpciones(object sender, EventArgs args)
    {
        IniciarTransicion(true);
    }

    private void AbrirCreditos(object sender, EventArgs args)
    {
        if (_enTransicion) return;
        _abrirCreditos = true;
        _enTransicion = true;
        _entrando = false;
        _tiempoTransicion = 0f;
        foreach (BotonAnimado boton in _botones) boton.IsFocused = false;
    }

    private void Volver(object sender, EventArgs args) => CerrarOpciones();

    private void AbrirMisc(object sender, EventArgs args)
    {
        if (_enTransicion) return;
        _abrirMisc = true;
        _enTransicion = true;
        _entrando = false;
        _tiempoTransicion = 0f;
        foreach (BotonAnimado boton in _botones) boton.IsFocused = false;
    }

    private void AbrirRecords(object sender, EventArgs args)
    {
        if (_enTransicion) return;
        _abrirRecords = true;
        _enTransicion = true;
        _entrando = false;
        _tiempoTransicion = 0f;
        foreach (BotonAnimado boton in _botones) boton.IsFocused = false;
    }

    private void CambiarMusica(object sender, EventArgs args)
    {
        if (_enTransicion) return;
        OpcionesJuego.SilenciarMusica = !OpcionesJuego.SilenciarMusica;
        _botonMusica.CambiarHoja(OpcionesJuego.SilenciarMusica ? _hojaMusicaSilenciada : _hojaMusica);
    }

    public void CerrarOpciones()
    {
        IniciarTransicion(false);
    }

    private void IniciarTransicion(bool haciaOpciones)
    {
        if (_enTransicion || haciaOpciones == OpcionesAbiertas) return;
        _enTransicion = true;
        _entrando = false;
        _destinoOpciones = haciaOpciones;
        _tiempoTransicion = 0f;
        foreach (BotonAnimado boton in _botones) boton.IsFocused = false;
        _listaOpciones.SincronizarEntrada();
    }

    private void AbrirControles(object sender, EventArgs args)
    {
        if (_enTransicion || OpcionesAbiertas || ControlesAbiertos) return;
        if (Game1.Arcade) _controlesArcadeVistos = true;
        _bloquearHastaSoltar = true;
        _aceptarPendiente = false;
        _botonMantenido = null;
        _tiempoMantenerControles = 0f;
        foreach (BotonAnimado boton in _botones)
        {
            boton.IsFocused = false;
            boton.IsEnabled = false;
        }
        _controles.Abrir();
    }

    private void ActualizarEntradaArcade(GameTime tiempo, KeyboardState teclado)
    {
        if (!Game1.Arcade) return;
        bool habilitado = Core.Instance.IsActive && !_enTransicion && !OpcionesAbiertas && !ControlesAbiertos;
        if (!habilitado)
        {
            _botonMantenido = null;
            _tiempoMantenerControles = 0f;
            _aceptarPendiente = false;
            _verticalArcade.Reiniciar();
            _horizontalArcade.Reiniciar();
            return;
        }
        bool hayBoton = Array.Exists(BotonesArcade, tecla => teclado.IsKeyDown(tecla));
        if (_bloquearHastaSoltar)
        {
            if (hayBoton) return;
            _bloquearHastaSoltar = false;
        }

        if (_botonMantenido.HasValue && teclado.IsKeyUp(_botonMantenido.Value))
        {
            _botonMantenido = null;
            _tiempoMantenerControles = 0f;
        }
        if (!_botonMantenido.HasValue)
            foreach (Keys tecla in BotonesArcade)
                if (teclado.IsKeyDown(tecla)) { _botonMantenido = tecla; break; }

        if (teclado.IsKeyDown(Keys.Space) && _tecladoAnterior.IsKeyUp(Keys.Space)) _aceptarPendiente = true;
        if (_botonMantenido.HasValue)
        {
            _tiempoMantenerControles = Math.Min(DuracionMantenerControles,
                _tiempoMantenerControles + (float)tiempo.ElapsedGameTime.TotalSeconds);
            if (_tiempoMantenerControles >= DuracionMantenerControles)
            {
                AbrirControles(this, EventArgs.Empty);
                return;
            }
        }

        int vertical = _verticalArcade.Update(tiempo, RepeticionNavegacion.Arriba(teclado), RepeticionNavegacion.Abajo(teclado), !hayBoton);
        int horizontal = _horizontalArcade.Update(tiempo, RepeticionNavegacion.Izquierda(teclado), RepeticionNavegacion.Derecha(teclado), !hayBoton);
        var superiores = new[] { _jugar, _opciones, _records };
        var inferiores = new[] { _botonSalir, _botonMusica, _botonMisc, _botonCreditos, _botonControles };
        BotonAnimado actual = _botones.Find(b => b.IsFocused && b != _volver) ?? _jugar;
        int arriba = Array.IndexOf(superiores, actual), abajo = Array.IndexOf(inferiores, actual);
        BotonAnimado nuevo = actual;
        if (vertical != 0)
        {
            if (arriba >= 0)
            {
                if (vertical > 0) nuevo = arriba < 2 ? superiores[arriba + 1] : _botonMusica;
                else if (arriba > 0) nuevo = superiores[arriba - 1];
            }
            else if (abajo >= 0 && vertical < 0) nuevo = _records;
        }
        if (horizontal != 0)
        {
            if (abajo >= 0) nuevo = inferiores[Math.Clamp(abajo + horizontal, 0, inferiores.Length - 1)];
            else nuevo = horizontal < 0 ? _botonSalir : _botonMusica;
        }
        if (nuevo != actual || !actual.IsFocused)
        {
            foreach (BotonAnimado boton in _botones) boton.IsFocused = false;
            nuevo.IsFocused = true;
        }
        // Confirmar al soltar Espacio: una pulsacion larga nunca activa el boton del menu.
        bool aceptar = _aceptarPendiente && teclado.IsKeyUp(Keys.Space);
        if (aceptar) _aceptarPendiente = false;
        if (!aceptar && !(teclado.IsKeyDown(Keys.Enter) && _tecladoAnterior.IsKeyUp(Keys.Enter))) return;
        if (nuevo == _jugar) Jugar(this, EventArgs.Empty);
        else if (nuevo == _opciones) AbrirOpciones(this, EventArgs.Empty);
        else if (nuevo == _records) AbrirRecords(this, EventArgs.Empty);
        else if (nuevo == _botonSalir) SalirArcade(this, EventArgs.Empty);
        else if (nuevo == _botonMusica) CambiarMusica(this, EventArgs.Empty);
        else if (nuevo == _botonMisc) AbrirMisc(this, EventArgs.Empty);
        else if (nuevo == _botonCreditos) AbrirCreditos(this, EventArgs.Empty);
        else if (nuevo == _botonControles) AbrirControles(this, EventArgs.Empty);
    }

    private BotonAnimado AgregarBotonInferior(Panel panel, Texture2D hoja, float x, int cuadros = 9)
    {
        var boton = new BotonAnimado(hoja, 50, 50, cuadros, TimeSpan.FromSeconds(0.12))
        {
            Text = "",
            Width = 50,
            Height = 50
        };
        boton.Anchor(Anchor.BottomRight);
        boton.X = x;
        boton.Y = -24;
        panel.AddChild(boton);
        _botones.Add(boton);
        return boton;
    }
    private BotonAnimado AgregarBoton(Panel panel, string texto, float y)
    {
        var boton = new BotonAnimado(_hojaBoton, 400, 200, 9,
            TimeSpan.FromSeconds(0.12), new Rectangle(32, 32, 336, 136))
        {
            Text = texto,
            Width = 320,
            Height = 130
        };
        boton.Anchor(Anchor.Center);
        boton.Y = y;
        panel.AddChild(boton);
        _botones.Add(boton);
        return boton;
    }

    private void Jugar(object sender, EventArgs args)
    {
        if (_enTransicion) return;
        _iniciarPrevia = true;
        _enTransicion = true;
        _tiempoTransicion = 0f;
        foreach (BotonAnimado boton in _botones) boton.IsEnabled = false;
    }

    public override void Update(GameTime gameTime)
    {
        _fondoInicio.Update(gameTime);
        if (OpcionesAbiertas || ControlesAbiertos) _tiempoAvisoArcade = 0f;
        else _tiempoAvisoArcade += (float)gameTime.ElapsedGameTime.TotalSeconds;
        _titulo.Update(gameTime);
        if (_iniciarPrevia)
        {
            _tiempoTransicion += (float)gameTime.ElapsedGameTime.TotalSeconds;
            if (_tiempoTransicion >= DuracionOscurecimiento)
            {
                var mejoras = new _1.Progression.EstadoMejoras(Game1.FastTrack, Game1.HyperFastTrack);
                if (OpcionesJuego.SaltarPrologo) Previa.IniciarRun(_cambiarEscena, mejoras);
                else _cambiarEscena(new Previa(_cambiarEscena, mejoras));
            }
            return;
        }
        if (ControlesAbiertos)
        {
            _controles.Update(gameTime);
            if (!ControlesAbiertos)
            {
                foreach (BotonAnimado boton in _botones) boton.IsEnabled = true;
                _botonControles.IsFocused = true;
                _tecladoAnterior = Keyboard.GetState();
                _bloquearHastaSoltar = true;
            }
            return;
        }
        if (_enTransicion)
        {
            _tiempoTransicion += (float)gameTime.ElapsedGameTime.TotalSeconds;
            if (_tiempoTransicion >= DuracionFase)
            {
                if (_abrirMisc)
                {
                    _cambiarEscena(new Misc(_cambiarEscena));
                    return;
                }
                if (_abrirRecords)
                {
                    _cambiarEscena(new Records(_cambiarEscena));
                    return;
                }
                if (_abrirCreditos)
                {
                    _cambiarEscena(new Creditos(_cambiarEscena));
                    return;
                }
                if (!_entrando)
                {
                    _panelInicio.IsVisible = !_destinoOpciones;
                    _panelOpciones.IsVisible = _destinoOpciones;
                    _panelInicio.Y = 0;
                    _panelOpciones.Y = 0;
                    _entrando = true;
                    _tiempoTransicion = 0f;
                }
                else
                {
                    _enTransicion = false;
                    if (!_destinoOpciones) _opciones.IsFocused = true;
                    _listaOpciones.SincronizarEntrada();
                }
            }
            float t = Math.Clamp(_tiempoTransicion / DuracionFase, 0f, 1f);
            float suave = t * t * (3f - 2f * t);
            _opacidadInterfaz = _entrando ? suave : 1f - suave;
            _desplazamientoInterfaz = DesplazamientoTransicion * (_entrando ? 1f - suave : suave);
        }
        else
        {
            _opacidadInterfaz = 1f;
            _desplazamientoInterfaz = 0f;
        }
        (_panelOpciones.IsVisible ? _panelOpciones : _panelInicio).Y = _desplazamientoInterfaz;
        foreach (BotonAnimado boton in _botones) boton.Opacidad = _opacidadInterfaz;
        foreach (BotonAnimado boton in _botones) boton.Update(gameTime);
        bool ratonEnLista = AreaListaOpciones.Contains(Game1.RatonVirtual().Position);
        if (OpcionesAbiertas && ratonEnLista && Game1.RatonVirtual().LeftButton == ButtonState.Pressed)
            _volver.IsFocused = false;
        _listaOpciones.Update(gameTime, AreaListaOpciones,
            OpcionesAbiertas && !_enTransicion, usarTab: true);
        var teclado = Keyboard.GetState();
        ActualizarEntradaArcade(gameTime, teclado);
        if (OpcionesAbiertas && !_enTransicion)
        {
            _volver.IsFocused = _listaOpciones.ReanudarSeleccionado;
            if (_listaOpciones.ReanudarSeleccionado && Core.Instance.IsActive
                && ((teclado.IsKeyDown(Keys.Enter) && _tecladoAnterior.IsKeyUp(Keys.Enter))
                || (teclado.IsKeyDown(Keys.Space) && _tecladoAnterior.IsKeyUp(Keys.Space))))
                CerrarOpciones();
        }
        _tecladoAnterior = teclado;
        _botonMusica.CambiarHoja(OpcionesJuego.SilenciarMusica ? _hojaMusicaSilenciada : _hojaMusica);
    }

    private Rectangle AreaListaOpciones
    {
        get
        {
            var vista = Game1.VistaPartida;
            float escala = Math.Min(vista.Width / 1280f, vista.Height / 720f);
            return new Rectangle((int)(vista.Width * 0.5f - 580 * escala),
                (int)(vista.Height * 0.5f - 175 * escala + _desplazamientoInterfaz),
                (int)(620 * escala), (int)(345 * escala));
        }
    }

    public override void Draw(GameTime gameTime)
    {
        Core.GraphicsDevice.Clear(Color.Black);
        var viewport = Game1.VistaPartida;
        float escala = Math.Min(viewport.Width / 1280f, viewport.Height / 720f);
        float escalaTitulo = ScreenManager.Nativo ? 1f : escala;
        _titulo.Position = new Vector2(viewport.Width * 0.5f, viewport.Height * 0.5f - 210f * escalaTitulo + _desplazamientoInterfaz);
        _titulo.Scale = new Vector2(0.85f * escalaTitulo);
        _titulo.Color = Color.White * _opacidadInterfaz;
        // La fuente se genera grande y se reduce con filtrado lineal para suavizar sus bordes.
        Core.SpriteBatch.Begin(samplerState: OpcionesAbiertas ? SamplerState.LinearClamp : SamplerState.PointClamp);
        if (!OpcionesAbiertas)
        {
            _fondoInicio.Color = Color.White * _opacidadInterfaz;
            if (ScreenManager.Nativo)
                Core.SpriteBatch.Draw(_fondoInicio.Region.Texture, viewport.Bounds,
                    ScreenManager.RecortarFondo(_fondoInicio.Region.Bounds), _fondoInicio.Color);
            else
                _fondoInicio.Draw(Core.SpriteBatch);
        }
        if (OpcionesAbiertas)
        {
            DibujarTextoOpciones("OPCIONES", -240f, 0.625f, 2f, escala);
        }
        else
        {
            _titulo.Draw(Core.SpriteBatch);
        }
        Core.SpriteBatch.End();
        if (Game1.Arcade && !_controlesArcadeVistos && !OpcionesAbiertas && !ControlesAbiertos && _marcoAvisoArcade != null)
            DibujarAvisoArcade();
        if (OpcionesAbiertas)
        {
            _listaOpciones.Draw(AreaListaOpciones, _opacidadInterfaz);
            _listaOpciones.DibujarAyuda(new Rectangle((int)(viewport.Width * 0.5f + 100 * escala),
                (int)(viewport.Height * 0.5f - 140 * escala + _desplazamientoInterfaz),
                (int)(480 * escala), (int)(240 * escala)), _opacidadInterfaz);
        }
    }

    public void DibujarFundidoPrevia()
    {
        if (!_iniciarPrevia) return;
        float alfa = MathHelper.SmoothStep(0f, 1f, Math.Clamp(_tiempoTransicion / DuracionOscurecimiento, 0f, 1f));
        Core.SpriteBatch.Begin(blendState: BlendState.AlphaBlend);
        Core.SpriteBatch.Draw(_pixelFundido, Game1.VistaPartida.Bounds, Color.Black * alfa);
        Core.SpriteBatch.End();
    }

    private void DibujarAvisoArcade()
    {
        string[] lineas = { "Para ver los controles,", "mantén pulsado uno de los", "seis botones durante 2,5 s." };
        int ancho = ScreenManager.Nativo ? 300 : 340;
        const int alto = 116, margen = 8, margenInferior = 100;
        const float entrada = 0.65f, demora = 0.25f, duracion = 25f;
        float salida = demora + entrada + duracion;
        if (_tiempoAvisoArcade >= salida + entrada && _tiempoMantenerControles <= 0f) return;
        float progreso = MathHelper.SmoothStep(0f, 1f, Math.Clamp((_tiempoAvisoArcade - demora) / entrada, 0f, 1f))
            * (1f - MathHelper.SmoothStep(0f, 1f, Math.Clamp((_tiempoAvisoArcade - salida) / entrada, 0f, 1f)));
        if (_tiempoMantenerControles > 0f) progreso = 1f;
        var area = new Rectangle(Game1.VistaPartida.Width - (int)((ancho + margen) * progreso),
            Game1.VistaPartida.Height - alto - margenInferior, ancho, alto);
        var batch = Core.SpriteBatch;
        batch.Begin(samplerState: SamplerState.PointClamp);
        float pulso = (1f + MathF.Sin(_tiempoAvisoArcade * MathHelper.TwoPi / 2.2f)) * 0.5f;
        for (int i = 3; i >= 1; i--)
        {
            Rectangle halo = area;
            halo.Inflate(i * 2, i * 2);
            _marcoAvisoArcade.Draw(batch, halo, _tiempoAvisoArcade, 0.65f,
                _opacidadInterfaz * pulso * 0.14f / i);
        }
        _marcoAvisoArcade.Draw(batch, area, _tiempoAvisoArcade, 0.65f, _opacidadInterfaz);
        batch.End();
        batch.Begin(samplerState: SamplerState.LinearClamp);
        for (int i = 0; i < lineas.Length; i++)
        {
            Vector2 medida = _fuenteOpciones.MeasureString(lineas[i]);
            float escala = Math.Min(0.30f, Math.Min((area.Width - 30f) / Math.Max(1f, medida.X), 24f / Math.Max(1f, medida.Y)));
            batch.DrawString(_fuenteOpciones, lineas[i], new Vector2(area.Center.X, area.Top + 22 + i * 25), Color.White * _opacidadInterfaz,
                0f, medida * 0.5f, escala, SpriteEffects.None, 0f);
        }
        batch.End();
        batch.Begin(samplerState: SamplerState.PointClamp);
        var pista = new Rectangle(area.X + 16, area.Bottom - 17, area.Width - 32, 7);
        batch.Draw(_pixelFundido, pista, Color.White * (0.2f * _opacidadInterfaz));
        int anchoAvance = (int)(pista.Width * Math.Clamp(_tiempoMantenerControles / DuracionMantenerControles, 0f, 1f));
        if (anchoAvance > 0)
            batch.Draw(_pixelFundido, new Rectangle(pista.X, pista.Y, anchoAvance, pista.Height), Color.White * _opacidadInterfaz);
        batch.End();
    }

    private void DibujarTextoOpciones(string texto, float y, float escalaFuente, float borde, float escalaPantalla)
    {
        var viewport = Game1.VistaPartida;
        Vector2 posicion = new(viewport.Width * 0.5f,
            viewport.Height * 0.5f + y * escalaPantalla + _desplazamientoInterfaz);
        Vector2 origen = _fuenteOpciones.MeasureString(texto) * 0.5f;
        float escala = escalaFuente * escalaPantalla;
        void Dibujar(Vector2 desplazamiento, Color color) => Core.SpriteBatch.DrawString(
            _fuenteOpciones, texto, posicion + desplazamiento * escalaPantalla,
            color * _opacidadInterfaz, 0f, origen, escala, SpriteEffects.None, 0f);

        // Solo el titulo lleva contorno. El resto usa blanco para leerse sobre negro.
        for (int i = 0; borde > 0f && i < 16; i++)
        {
            float angulo = MathHelper.TwoPi * i / 16f;
            Dibujar(new Vector2(MathF.Cos(angulo), MathF.Sin(angulo)) * (borde + 0.5f), Color.White);
        }
        Color relleno = borde > 0f ? Color.Black : Color.White;
        Dibujar(Vector2.Zero, relleno);
        Dibujar(new Vector2(0.5f, 0f), relleno);
    }

    protected override void UnloadContent()
    {
        _pixelFundido?.Dispose();
        if (_jugar != null)
            _jugar.Click -= Jugar;
        if (_opciones != null) _opciones.Click -= AbrirOpciones;
        if (_records != null) _records.Click -= AbrirRecords;
        _listaOpciones?.Dispose();
        if (_botonMusica != null) _botonMusica.Click -= CambiarMusica;
        if (_botonCreditos != null) _botonCreditos.Click -= AbrirCreditos;
        if (_botonMisc != null) _botonMisc.Click -= AbrirMisc;
        if (_botonSalir != null) _botonSalir.Click -= SalirArcade;
        if (_botonControles != null) _botonControles.Click -= AbrirControles;
        _controles?.Dispose();
        if (_volver != null) _volver.Click -= Volver;
        foreach (BotonAnimado boton in _botones) boton.Dispose();
        _botones.Clear();
    }
}
