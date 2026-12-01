using System;
using System.Globalization;
using System.Linq;
using System.Collections.Generic;
using _1.Progression;
using _1.UI;
using Gum.Forms.Controls;
using Gum.Wireframe;
using LutredLibrary;
using LutredLibrary.Scenes;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using MonoGameGum;

namespace _1.Scenes;

public sealed partial class Records : Escena
{
    private const int FilasVisibles = 8;
    private const float DuracionTransicion = 0.28f;
    private readonly Action<Escena> _cambiarEscena;
    private readonly HistorialRecords _historial = new();
    private RegistroRecord[] _registros = Array.Empty<RegistroRecord>();
    private SpriteFont _fuente;
    private Texture2D _pixel;
    private BotonAnimado _volver;
    private KeyboardState _tecladoAnterior = Keyboard.GetState();
    private readonly RepeticionNavegacion _navegacion = new();
    private readonly RepeticionNavegacion _horizontal = new();
    private MouseState _ratonAnterior = Game1.RatonVirtual();
    private Texture2D _botonMejoras, _botonModificadores;
    private readonly Dictionary<string, Texture2D> _iconosMejoras = new();
    private int _filaSeleccionada, _columnaSeleccionada;
    private int _modal; // 0 cerrado, 1 mejoras, 2 enemigos y modificadores.
    private const int ColumnasMejoras = 4, FilasMejorasVisibles = 2;
    private int _primeraFilaMejoras;
    private static readonly Color RojoMejoras = new(255, 75, 85);
    private float _relojBotones;
    private float Escala => ScreenManager.Nativo ? 0.85f : Math.Min(Game1.VistaPartida.Width / 1280f, Game1.VistaPartida.Height / 720f);
    private Rectangle Area(float x, float y, float ancho, float alto) => new(
        (int)(Game1.VistaPartida.Width * 0.5f + x * Escala),
        (int)(Game1.VistaPartida.Height * 0.5f + _desplazamiento + y * Escala),
        (int)(ancho * Escala), (int)(alto * Escala));
    private Rectangle AreaFila(int fila) => Area(-490, -99 + fila * 36, 980, 36);
    private Rectangle AreaDetalle(int fila, int columna) => Area(columna == 1 ? 340 : 422, -99 + fila * 36, 70, 36);
    private Rectangle AreaCerrar => Area(-100, 205, 200, 42);
    private Rectangle AreaSubirMejoras => Area(392, -152, 38, 38);
    private Rectangle AreaBajarMejoras => Area(392, 108, 38, 38);
    private int _ruedaAnterior = Game1.RatonVirtual().ScrollWheelValue;
    private int _primeraFila;
    private bool _saliendo;
    private float _tiempoTransicion;
    private float _opacidad;
    private float _desplazamiento = 90f;

    public Records(Action<Escena> cambiarEscena) => _cambiarEscena = cambiarEscena;

    protected override void LoadContent()
    {
        _historial.Cargar();
        _registros = _historial.Registros.OrderByDescending(r => r.Puntaje).ThenByDescending(r => r.Fecha).ToArray();
        _fuente = Content.Load<SpriteFont>("Fonts/BoldPixels/BoldPixels");
        _pixel = new Texture2D(Core.GraphicsDevice, 1, 1);
        _pixel.SetData(new[] { Color.White });
        _botonMejoras = Content.Load<Texture2D>("Sprites/UI/Buttons/Buttons_50x50/Button-MejorasSeleccionadas-Sheet");
        _botonModificadores = Content.Load<Texture2D>("Sprites/UI/Buttons/Buttons_50x50/Button-Calavera-Sheet");
        foreach (var mejora in EstadoMejoras.Catalogo)
            if (mejora.Implementada) _iconosMejoras[mejora.Id] = Content.Load<Texture2D>($"Sprites/Upgrades/Icons/{mejora.Id}");
        _filaSeleccionada = _registros.Length == 0 ? -1 : 0;
    }

    public override void Initialize()
    {
        base.Initialize();
        var panel = new Panel();
        panel.Dock(Dock.Fill);
        panel.AddToRoot();
        _volver = new BotonAnimado(Content.Load<Texture2D>("Sprites/UI/Buttons/Button-Sheet"),
            400, 200, 9, TimeSpan.FromSeconds(0.12), new Rectangle(32, 32, 336, 136))
        {
            Text = "Volver", Width = 320, Height = 130, Opacidad = 0f, IsEnabled = false
        };
        _volver.Anchor(Anchor.Center);
        _volver.Y = 260 + _desplazamiento;
        panel.AddChild(_volver);
        _volver.Click += Volver;
        _volver.Update(new GameTime());
    }

    private void Volver(object sender, EventArgs args) => VolverAlInicio();

    public void VolverAlInicio()
    {
        if (_modalAdmin != ModalAdmin.Ninguno) { CerrarAdmin(); return; }
        if (_modal != 0) { CerrarDetalle(); return; }
        if (_saliendo || _tiempoTransicion < DuracionTransicion) return;
        _saliendo = true;
        _administrador = false;
        _tiempoTransicion = 0f;
        _volver.IsFocused = false;
        _volver.IsEnabled = false;
    }

    private void AbrirDetalle(int columna)
    {
        if (_filaSeleccionada < 0 || _filaSeleccionada >= _registros.Length || columna == 0) return;
        _modal = columna;
        _primeraFilaMejoras = 0;
        _volver.Visual.Visible = false;
        _volver.IsFocused = false;
        _navegacion.Reiniciar();
        _horizontal.Reiniciar();
    }

    private void CerrarDetalle()
    {
        _modal = 0;
        _volver.Visual.Visible = true;
        _tecladoAnterior = Keyboard.GetState();
        _ratonAnterior = Game1.RatonVirtual();
        _navegacion.Reiniciar();
        _horizontal.Reiniciar();
    }

    public override void Update(GameTime gameTime)
    {
        _relojBotones = (_relojBotones + (float)gameTime.ElapsedGameTime.TotalSeconds) % 90f;
        _tiempoTransicion = Math.Min(DuracionTransicion,
            _tiempoTransicion + (float)gameTime.ElapsedGameTime.TotalSeconds);
        float t = _tiempoTransicion / DuracionTransicion;
        float suave = t * t * (3f - 2f * t);
        _opacidad = _saliendo ? 1f - suave : suave;
        _desplazamiento = 90f * (_saliendo ? suave : 1f - suave);
        _volver.Y = 260 + _desplazamiento;
        _volver.Opacidad = _opacidad;
        if (_tiempoTransicion >= DuracionTransicion)
        {
            if (_saliendo)
            {
                _cambiarEscena(new Inicio(_cambiarEscena, animarEntrada: true));
                return;
            }
            if (!_volver.IsEnabled) { _volver.IsEnabled = true; _volver.IsFocused = _filaSeleccionada < 0; }
        }
        var teclado = Keyboard.GetState();
        var raton = Game1.RatonVirtual();
        bool Pulsada(Keys tecla) => teclado.IsKeyDown(tecla) && _tecladoAnterior.IsKeyUp(tecla);
        bool clic = raton.LeftButton == ButtonState.Pressed && _ratonAnterior.LeftButton == ButtonState.Released;
        bool confirmar = Pulsada(Keys.Space) || Pulsada(Keys.Enter);
        bool habilitado = !_saliendo && _volver.IsEnabled && Core.Instance.IsActive;
        if (ActualizarAdmin(gameTime, teclado, raton, clic, confirmar, habilitado))
        {
            _tecladoAnterior = teclado;
            _ratonAnterior = raton;
            _ruedaAnterior = raton.ScrollWheelValue;
            return;
        }
        int direccion = _navegacion.Update(gameTime,
            RepeticionNavegacion.Arriba(teclado), RepeticionNavegacion.Abajo(teclado), habilitado && _modal != 2);
        int horizontal = _horizontal.Update(gameTime, RepeticionNavegacion.Izquierda(teclado),
            RepeticionNavegacion.Derecha(teclado), habilitado && _modal == 0);
        if (habilitado && _modal != 0)
        {
            if (confirmar || (clic && AreaCerrar.Contains(raton.Position))) CerrarDetalle();
            else if (_modal == 1)
            {
                int rueda = (raton.ScrollWheelValue - _ruedaAnterior) / 120;
                int paso = direccion - rueda;
                if (clic && AreaSubirMejoras.Contains(raton.Position)) paso--;
                if (clic && AreaBajarMejoras.Contains(raton.Position)) paso++;
                _primeraFilaMejoras = Math.Clamp(_primeraFilaMejoras + paso, 0, MaxScrollMejoras(_registros[_filaSeleccionada]));
            }
        }
        else if (habilitado)
        {
            int rueda = (raton.ScrollWheelValue - _ruedaAnterior) / 120;
            if (_registros.Length > 0)
            {
                if (direccion != 0)
                    _filaSeleccionada = Math.Clamp((_filaSeleccionada < 0 ? _registros.Length : _filaSeleccionada) + direccion, 0, _registros.Length);
                if (Pulsada(Keys.PageDown)) _filaSeleccionada = Math.Min(_registros.Length - 1, Math.Max(0, _filaSeleccionada) + FilasVisibles);
                if (Pulsada(Keys.PageUp)) _filaSeleccionada = Math.Max(0, _filaSeleccionada - FilasVisibles);
                if (Pulsada(Keys.Home)) _filaSeleccionada = 0;
                if (Pulsada(Keys.End)) _filaSeleccionada = _registros.Length - 1;
                if (rueda != 0)
                {
                    _primeraFila = Math.Clamp(_primeraFila - rueda, 0, Math.Max(0, _registros.Length - FilasVisibles));
                    _filaSeleccionada = Math.Clamp(_filaSeleccionada, _primeraFila, Math.Min(_registros.Length - 1, _primeraFila + FilasVisibles - 1));
                }
                if (_filaSeleccionada < _registros.Length && _filaSeleccionada >= 0)
                {
                    if (_filaSeleccionada < _primeraFila) _primeraFila = _filaSeleccionada;
                    if (_filaSeleccionada >= _primeraFila + FilasVisibles) _primeraFila = _filaSeleccionada - FilasVisibles + 1;
                    if (horizontal != 0) _columnaSeleccionada = Math.Clamp(_columnaSeleccionada + horizontal, 0, 2);
                }
                for (int i = 0; i < FilasVisibles && _primeraFila + i < _registros.Length; i++)
                    if (AreaFila(i).Contains(raton.Position) && (clic || raton.Position != _ratonAnterior.Position))
                    {
                        _filaSeleccionada = _primeraFila + i;
                        _columnaSeleccionada = AreaDetalle(i, 1).Contains(raton.Position) ? 1 : AreaDetalle(i, 2).Contains(raton.Position) ? 2 : 0;
                        if (clic && _columnaSeleccionada != 0) AbrirDetalle(_columnaSeleccionada);
                        else if (clic && _administrador) AbrirAdmin(ModalAdmin.Acciones);
                        break;
                    }
            }
            if (_modal == 0)
            {
                bool volver = _filaSeleccionada < 0 || _filaSeleccionada >= _registros.Length;
                _volver.IsFocused = volver;
                if (confirmar && volver) VolverAlInicio();
                else if (confirmar && _administrador && _columnaSeleccionada == 0) AbrirAdmin(ModalAdmin.Acciones);
                else if (confirmar) AbrirDetalle(_columnaSeleccionada);
            }
            _primeraFila = Math.Clamp(_primeraFila, 0, Math.Max(0, _registros.Length - FilasVisibles));
        }
        _tecladoAnterior = teclado;
        _ratonAnterior = raton;
        _ruedaAnterior = raton.ScrollWheelValue;
        _volver.Update(gameTime);
    }

    public override void Draw(GameTime gameTime)
    {
        Core.GraphicsDevice.Clear(Color.Black);
        var vista = Game1.VistaPartida;
        float escala = Escala;
        Vector2 centro = new(vista.Width * 0.5f, vista.Height * 0.5f + _desplazamiento);
        void Texto(string texto, float x, float y, float tamano, bool derecha = false, bool centrado = false)
        {
            Vector2 posicion = centro + new Vector2(x, y) * escala;
            if (derecha) posicion.X -= _fuente.MeasureString(texto).X * tamano * escala;
            else if (centrado) posicion.X -= _fuente.MeasureString(texto).X * tamano * escala * 0.5f;
            MarcadorPuntaje.DibujarTexto(_fuente, texto, posicion, tamano * escala, _opacidad);
        }
        var batch = Core.SpriteBatch;
        batch.Begin(samplerState: ScreenManager.FiltroInterfaz);
        batch.Draw(_pixel, Area(-530, -250, 1060, 470), new Color(15, 8, 8) * _opacidad);
        Texto("RECORDS", -_fuente.MeasureString("RECORDS").X * 0.9f, -215, 1.8f);
        if (_administrador) TextoDetalle("ADMIN - SELECCIONA UN RECORD", 0, -176, 850, 0.65f, RojoMejoras, true);
        Texto("FECHA", -480, -145, 1f);
        Texto("NOMBRE", -245, -145, 0.9f);
        Texto("LAYER", 60, -145, 0.85f, centrado: true);
        Texto("PUNTAJE", 320, -145, 0.9f, derecha: true);
        Texto("MEJORAS", 375, -145, 0.58f, centrado: true);
        Texto("MODS", 457, -145, 0.65f, centrado: true);
        batch.Draw(_pixel, Area(-490, -115, 980, 2), new Color(130, 130, 130) * _opacidad);
        if (_historial.Error != null || _registros.Length == 0)
        {
            string mensaje = _historial.Error != null ? "NO SE PUDO CARGAR EL HISTORIAL" : "TODAVÍA NO HAY RÉCORDS";
            Texto(mensaje, -_fuente.MeasureString(mensaje).X * 0.45f, 0, 0.9f);
        }
        for (int i = 0; i < FilasVisibles && _primeraFila + i < _registros.Length; i++)
        {
            RegistroRecord registro = _registros[_primeraFila + i];
            float y = -95f + i * 36f;
            if (registro.FastTrack)
                batch.Draw(_pixel, Area(-490, y - 4, 980, 36), Color.LightSkyBlue * (0.22f * _opacidad));
            if (_filaSeleccionada == _primeraFila + i)
                DibujarContorno(batch, _columnaSeleccionada == 0 ? Area(-490, y - 4, 820, 36) : AreaDetalle(i, _columnaSeleccionada), Color.White * _opacidad);
            string fecha = registro.Fecha.ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture);
            Texto(fecha, -480, y, Math.Min(0.75f, 225f / Math.Max(1f, _fuente.MeasureString(fecha).X)));
            float tamanoNombre = Math.Min(0.95f, 230f / Math.Max(1f, _fuente.MeasureString(registro.Nombre).X));
            Texto(registro.Nombre, -245, y, tamanoNombre);
            string nivel = registro.NivelLlegado?.ToString(CultureInfo.InvariantCulture) ?? "-";
            float tamanoNivel = Math.Min(0.95f, 100f / Math.Max(1f, _fuente.MeasureString(nivel).X));
            Texto(nivel, 60, y, tamanoNivel, centrado: true);
            string puntos = registro.Puntaje.ToString("D8", CultureInfo.InvariantCulture);
            Texto(puntos, 320, y, Math.Min(1.05f, 195f / Math.Max(1f, _fuente.MeasureString(puntos).X)), derecha: true);
            DibujarBotonDetalle(batch, i, 1, _botonMejoras);
            DibujarBotonDetalle(batch, i, 2, _botonModificadores);
        }
        if (_registros.Length > FilasVisibles)
        {
            batch.Draw(_pixel, Area(505, -100, 4, 288), new Color(65, 65, 65) * _opacidad);
            float alto = Math.Max(24, 288f * FilasVisibles / _registros.Length);
            float y = -100f + (288f - alto) * _primeraFila / (_registros.Length - FilasVisibles);
            batch.Draw(_pixel, Area(505, y, 4, alto), Color.White * _opacidad);
        }
        if (_modal != 0 && _filaSeleccionada >= 0 && _filaSeleccionada < _registros.Length)
            DibujarDetalle(batch, _registros[_filaSeleccionada]);
        if (_modalAdmin != ModalAdmin.Ninguno) DibujarAdmin(batch);
        batch.End();
    }

    private void DibujarContorno(SpriteBatch batch, Rectangle area, Color color)
    {
        int grosor = Math.Max(1, (int)(2 * Escala));
        batch.Draw(_pixel, new Rectangle(area.X, area.Y, area.Width, grosor), color);
        batch.Draw(_pixel, new Rectangle(area.X, area.Bottom - grosor, area.Width, grosor), color);
        batch.Draw(_pixel, new Rectangle(area.X, area.Y, grosor, area.Height), color);
        batch.Draw(_pixel, new Rectangle(area.Right - grosor, area.Y, grosor, area.Height), color);
    }

    private void DibujarBotonDetalle(SpriteBatch batch, int fila, int columna, Texture2D textura)
    {
        Rectangle celda = AreaDetalle(fila, columna);
        int tamano = Math.Max(1, (int)(34 * Escala));
        int frame = (int)(_relojBotones / 0.12f) % 9;
        batch.Draw(textura, new Rectangle(celda.Center.X - tamano / 2, celda.Center.Y - tamano / 2, tamano, tamano),
            new Rectangle(frame * 50, 0, 50, 50), Color.White * _opacidad);
    }

    private void TextoDetalle(string texto, float x, float y, float ancho, float escala, Color color, bool centrado = false, Color? borde = null, float? grosorBorde = null)
    {
        float factor = Math.Min(escala, ancho / Math.Max(1f, _fuente.MeasureString(texto).X)) * Escala;
        Vector2 posicion = Area(x, y, 1, 1).Location.ToVector2();
        if (centrado) posicion.X -= _fuente.MeasureString(texto).X * factor / 2f;
        MarcadorPuntaje.DibujarTexto(_fuente, texto, posicion, factor, _opacidad, color: color, colorBorde: borde, grosorBorde: grosorBorde);
    }

    private static DefinicionMejora[] ObtenerMejoras(RegistroRecord registro) => EstadoMejoras.Catalogo
        .Where(m => registro.Detalle?.Mejoras?.TryGetValue(m.Id, out int cantidad) == true && cantidad > 0).ToArray();

    private static int MaxScrollMejoras(RegistroRecord registro) => Math.Max(0,
        (ObtenerMejoras(registro).Length + ColumnasMejoras - 1) / ColumnasMejoras - FilasMejorasVisibles);

    private void DibujarFlechaMejoras(SpriteBatch batch, Rectangle area, bool abajo, bool habilitada)
    {
        Color color = (habilitada ? Color.White : Color.DimGray) * _opacidad;
        DibujarContorno(batch, area, color);
        int paso = Math.Max(1, (int)(3 * Escala));
        for (int i = 0; i < 4; i++)
        {
            int ancho = (7 - 2 * i) * paso;
            int y = area.Center.Y + (abajo ? i : 3 - i) * paso - paso * 2;
            batch.Draw(_pixel, new Rectangle(area.Center.X - ancho / 2, y, ancho, paso), color);
        }
    }

    private void DibujarDetalle(SpriteBatch batch, RegistroRecord registro)
    {
        batch.Draw(_pixel, Game1.VistaPartida.Bounds, Color.Black * 0.84f);
        Rectangle marco = Area(-440, -268, 880, 530);
        batch.Draw(_pixel, marco, new Color(18, 7, 9));
        DibujarContorno(batch, marco, Color.DarkRed);
        if (_modal == 1)
            TextoDetalle("MEJORAS SELECCIONADAS", 0, -246, 830, 1.15f, Color.Black, true, RojoMejoras, 2f * Escala);
        else
            TextoDetalle("MODIFICADORES Y ENEMIGOS", 0, -246, 830, 1.15f, Color.White, true);
        TextoDetalle(registro.Nombre, 0, -206, 800, 0.8f, Color.LightGray, true);
        if (registro.Detalle == null)
            TextoDetalle("Este record antiguo no tiene detalles guardados.", 0, -15, 800, 0.8f, Color.Gray, true);
        else if (_modal == 1)
        {
            var mejoras = ObtenerMejoras(registro);
            if (mejoras.Length == 0) TextoDetalle("No se obtuvieron mejoras.", 0, -15, 800, 0.85f, Color.Gray, true);
            int inicio = _primeraFilaMejoras * ColumnasMejoras;
            for (int i = 0; i < ColumnasMejoras * FilasMejorasVisibles && inicio + i < mejoras.Length; i++)
            {
                var mejora = mejoras[inicio + i];
                float x = -320 + (i % ColumnasMejoras) * 200, y = -166 + (i / ColumnasMejoras) * 158;
                if (_iconosMejoras.TryGetValue(mejora.Id, out Texture2D icono))
                {
                    Rectangle celda = Area(x - 55, y, 110, 110);
                    float ajuste = Math.Min(celda.Width / (float)icono.Width, celda.Height / (float)icono.Height);
                    batch.Draw(icono, celda.Center.ToVector2(), null, Color.White, 0f, new Vector2(icono.Width, icono.Height) / 2f, ajuste, SpriteEffects.None, 0f);
                }
                int cantidad = registro.Detalle.Mejoras[mejora.Id];
                TextoDetalle(mejora.Nombre + (cantidad > 1 ? $" {cantidad}x" : ""), x, y + 112, 185, 0.78f, Color.Black, true, RojoMejoras, 1.8f * Escala);
            }
            int maxScroll = MaxScrollMejoras(registro);
            if (maxScroll > 0)
            {
                DibujarFlechaMejoras(batch, AreaSubirMejoras, false, _primeraFilaMejoras > 0);
                DibujarFlechaMejoras(batch, AreaBajarMejoras, true, _primeraFilaMejoras < maxScroll);
                TextoDetalle($"{_primeraFilaMejoras + 1}-{Math.Min(_primeraFilaMejoras + FilasMejorasVisibles, maxScroll + FilasMejorasVisibles)} / {maxScroll + FilasMejorasVisibles} FILAS", 0, 164, 500, 0.62f, Color.White, true);
            }
        }
        else
        {
            TextoDetalle("MODIFICADORES", -215, -155, 380, 0.9f, RojoMejoras, true, grosorBorde: 0f);
            TextoDetalle("ENEMIGOS", 215, -155, 380, 0.9f, Color.Black, true, Color.White, 2f * Escala);
            DibujarListaDetalle(registro.Detalle.Modificadores, -410);
            DibujarListaDetalle(registro.Detalle.Enemigos, 20);
            TextoDetalle("MULTIPLICADOR TOTAL: " + registro.Detalle.MultiplicadorTotal.ToString("0.##", CultureInfo.InvariantCulture) + "x", 0, 156, 830, 0.95f, Color.White, true);
        }
        batch.Draw(_pixel, AreaCerrar, new Color(60, 15, 22));
        DibujarContorno(batch, AreaCerrar, Color.White);
        TextoDetalle("CERRAR", 0, 212, 180, 0.8f, Color.White, true);
    }

    private void DibujarListaDetalle(Dictionary<string, int> valores, float x)
    {
        if (valores == null || valores.Count == 0)
        {
            TextoDetalle("Ninguno", x, -112, 390, 0.75f, Color.Gray);
            return;
        }
        int i = 0;
        foreach (var entrada in valores.OrderBy(e => e.Key).Take(9))
        {
            TextoDetalle(entrada.Key + $"  {entrada.Value}x", x, -112 + i * 28, 390, 0.75f, Color.White);
            i++;
        }
    }

    protected override void UnloadContent()
    {
        if (_volver != null) { _volver.Click -= Volver; _volver.Dispose(); }
        _pixel?.Dispose();
    }
}
