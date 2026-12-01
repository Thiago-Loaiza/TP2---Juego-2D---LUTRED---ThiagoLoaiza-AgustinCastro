using System;
using System.Linq;
using System.Text;
using _1.Progression;
using _1.UI;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace _1.Scenes;

public sealed partial class Records
{
    private enum ModalAdmin { Ninguno, Clave, Acciones, Renombrar, Eliminar }
    private const string ClaveAdmin = "739284";
    private ModalAdmin _modalAdmin;
    private bool _administrador, _accesoConsumido;
    private float _tiempoAcceso;
    private int _filaAdmin, _columnaAdmin;
    private RegistroRecord _recordAdmin;
    private readonly StringBuilder _entradaAdmin = new();
    private string _errorAdmin;

    private static readonly string[][] TeclasClave =
    {
        new[] { "1", "2", "3" }, new[] { "4", "5", "6" },
        new[] { "7", "8", "9" }, new[] { "BORRAR", "0", "ENTRAR" },
        new[] { "CANCELAR" }
    };
    private static readonly string[][] TeclasNombre =
    {
        "QWERTYUIOP".Select(c => c.ToString()).ToArray(),
        "ASDFGHJKLÑ".Select(c => c.ToString()).ToArray(),
        "ZXCVBNM012".Select(c => c.ToString()).ToArray(),
        "3456789-._".Select(c => c.ToString()).ToArray(),
        new[] { "ESPACIO", "BORRAR", "GUARDAR", "CANCELAR" }
    };
    private static readonly string[][] TeclasAcciones =
    {
        new[] { "RENOMBRAR", "ELIMINAR" }, new[] { "VOLVER" }
    };
    private static readonly string[][] TeclasEliminar = { new[] { "ELIMINAR", "CANCELAR" } };

    private string[][] TeclasAdmin => _modalAdmin switch
    {
        ModalAdmin.Clave => TeclasClave,
        ModalAdmin.Renombrar => TeclasNombre,
        ModalAdmin.Acciones => TeclasAcciones,
        _ => TeclasEliminar
    };

    private void AbrirAdmin(ModalAdmin modal)
    {
        if (modal == ModalAdmin.Acciones)
        {
            if (!_administrador || _filaSeleccionada < 0 || _filaSeleccionada >= _registros.Length) return;
            _recordAdmin = _registros[_filaSeleccionada];
        }
        _modalAdmin = modal;
        _entradaAdmin.Clear();
        if (modal == ModalAdmin.Renombrar && _recordAdmin != null) _entradaAdmin.Append(_recordAdmin.Nombre);
        _errorAdmin = null;
        _filaAdmin = 0;
        _columnaAdmin = modal == ModalAdmin.Eliminar ? 1 : 0;
        _volver.Visual.Visible = false;
        _volver.IsFocused = false;
        _navegacion.Reiniciar();
        _horizontal.Reiniciar();
    }

    private void CerrarAdmin()
    {
        _modalAdmin = ModalAdmin.Ninguno;
        _entradaAdmin.Clear();
        _recordAdmin = null;
        _errorAdmin = null;
        _volver.Visual.Visible = true;
        _tecladoAnterior = Keyboard.GetState();
        _ratonAnterior = Game1.RatonVirtual();
        _navegacion.Reiniciar();
        _horizontal.Reiniciar();
    }

    private bool ActualizarAdmin(GameTime tiempo, KeyboardState teclado, MouseState raton, bool clic, bool confirmar, bool habilitado)
    {
        bool acceso = teclado.IsKeyDown(Game1.Arcade ? Keys.M : Keys.F8);
        if (!acceso) _accesoConsumido = false;
        if (!habilitado || !acceso || _modal != 0 || _modalAdmin != ModalAdmin.Ninguno || _administrador)
            _tiempoAcceso = 0;
        else if (!_accesoConsumido)
        {
            _tiempoAcceso += (float)tiempo.ElapsedGameTime.TotalSeconds;
            if (_tiempoAcceso >= 8f)
            {
                _accesoConsumido = true;
                _tiempoAcceso = 0;
                AbrirAdmin(ModalAdmin.Clave);
                return true;
            }
        }
        if (_modalAdmin == ModalAdmin.Ninguno) return false;
        if (!habilitado) return true;

        var teclas = TeclasAdmin;
        int dx = _horizontal.Update(tiempo, RepeticionNavegacion.Izquierda(teclado), RepeticionNavegacion.Derecha(teclado));
        int dy = _navegacion.Update(tiempo, RepeticionNavegacion.Arriba(teclado), RepeticionNavegacion.Abajo(teclado));
        if (dx != 0)
            _columnaAdmin = (_columnaAdmin + dx + teclas[_filaAdmin].Length) % teclas[_filaAdmin].Length;
        else if (dy != 0)
        {
            float centro = (_columnaAdmin + 0.5f) / teclas[_filaAdmin].Length;
            _filaAdmin = (_filaAdmin + dy + teclas.Length) % teclas.Length;
            _columnaAdmin = Math.Min(teclas[_filaAdmin].Length - 1, (int)(centro * teclas[_filaAdmin].Length));
        }
        for (int f = 0; f < teclas.Length; f++)
            for (int c = 0; c < teclas[f].Length; c++)
                if (AreaTeclaAdmin(f, c).Contains(raton.Position) && (clic || raton.Position != _ratonAnterior.Position))
                {
                    _filaAdmin = f;
                    _columnaAdmin = c;
                    if (clic) confirmar = true;
                }
        if (( _modalAdmin == ModalAdmin.Clave || _modalAdmin == ModalAdmin.Renombrar) &&
            (teclado.IsKeyDown(Keys.Back) && _tecladoAnterior.IsKeyUp(Keys.Back) ||
             Game1.Arcade && teclado.IsKeyDown(Keys.N) && _tecladoAnterior.IsKeyUp(Keys.N)))
        {
            BorrarAdmin();
        }
        if (confirmar) ActivarTeclaAdmin(teclas[_filaAdmin][_columnaAdmin]);
        return true;
    }

    private void BorrarAdmin()
    {
        if (_entradaAdmin.Length > 0) _entradaAdmin.Length--;
        _errorAdmin = null;
    }

    private void ActivarTeclaAdmin(string tecla)
    {
        if (tecla == "CANCELAR" || tecla == "VOLVER") { CerrarAdmin(); return; }
        _errorAdmin = null;
        switch (_modalAdmin)
        {
            case ModalAdmin.Clave:
                if (tecla == "BORRAR") BorrarAdmin();
                else if (tecla == "ENTRAR")
                {
                    if (_entradaAdmin.ToString() == ClaveAdmin)
                    {
                        _administrador = true;
                        _columnaSeleccionada = 0;
                        CerrarAdmin();
                    }
                    else { _entradaAdmin.Clear(); _errorAdmin = "CLAVE INCORRECTA"; }
                }
                else if (_entradaAdmin.Length < 6) _entradaAdmin.Append(tecla);
                break;
            case ModalAdmin.Acciones:
                AbrirAdmin(tecla == "RENOMBRAR" ? ModalAdmin.Renombrar : ModalAdmin.Eliminar);
                break;
            case ModalAdmin.Renombrar:
                if (tecla == "BORRAR") BorrarAdmin();
                else if (tecla == "GUARDAR")
                {
                    if (string.IsNullOrWhiteSpace(_entradaAdmin.ToString())) _errorAdmin = "INTRODUCE UN NOMBRE";
                    else AplicarEdicionAdmin(_historial.Renombrar(_recordAdmin, _entradaAdmin.ToString()));
                }
                else if (_entradaAdmin.Length < HistorialRecords.MaximoCaracteresNombre)
                    _entradaAdmin.Append(tecla == "ESPACIO" ? " " : tecla);
                break;
            case ModalAdmin.Eliminar:
                if (tecla == "ELIMINAR") AplicarEdicionAdmin(_historial.Eliminar(_recordAdmin));
                break;
        }
    }

    private void AplicarEdicionAdmin(ResultadoRegistro resultado)
    {
        if (resultado != ResultadoRegistro.Guardado)
        {
            _errorAdmin = resultado == ResultadoRegistro.NombreOfensivo ? "SIN MALAS PALABRAS" : "NO SE PUDO GUARDAR";
            return;
        }
        _registros = _historial.Registros.OrderByDescending(r => r.Puntaje).ThenByDescending(r => r.Fecha).ToArray();
        _filaSeleccionada = _registros.Length == 0 ? -1 : Math.Clamp(_filaSeleccionada, 0, _registros.Length - 1);
        _primeraFila = Math.Clamp(_primeraFila, 0, Math.Max(0, _registros.Length - FilasVisibles));
        _columnaSeleccionada = 0;
        CerrarAdmin();
    }

    private Rectangle AreaTeclaAdmin(int fila, int columna)
    {
        float ancho = _modalAdmin == ModalAdmin.Clave ? 390 : 780;
        float celda = ancho / TeclasAdmin[fila].Length;
        float y = _modalAdmin == ModalAdmin.Clave || _modalAdmin == ModalAdmin.Renombrar ? -90 : 20;
        return Area(-ancho / 2 + columna * celda + 4, y + fila * 54, celda - 8, 46);
    }

    private void DibujarAdmin(SpriteBatch batch)
    {
        batch.Draw(_pixel, Game1.VistaPartida.Bounds, Color.Black * 0.88f);
        var marco = Area(-420, -260, 840, 520);
        batch.Draw(_pixel, marco, new Color(18, 7, 9));
        DibujarContorno(batch, marco, Color.DarkRed);
        string titulo = _modalAdmin switch
        {
            ModalAdmin.Clave => "ACCESO ADMINISTRADOR",
            ModalAdmin.Acciones => "ADMINISTRAR RECORD",
            ModalAdmin.Renombrar => "RENOMBRAR RECORD",
            _ => "¿ELIMINAR ESTE RECORD?"
        };
        TextoDetalle(titulo, 0, -235, 800, 1.2f, Color.White, true);
        if (_modalAdmin == ModalAdmin.Clave || _modalAdmin == ModalAdmin.Renombrar)
        {
            var campo = Area(-370, -182, 740, 65);
            batch.Draw(_pixel, campo, Color.Black);
            DibujarContorno(batch, campo, Color.Gray);
            string entrada = _modalAdmin == ModalAdmin.Clave
                ? new string('*', _entradaAdmin.Length).PadRight(6, '_')
                : _entradaAdmin.ToString();
            TextoDetalle(entrada, 0, -166, 710, 1.4f, Color.White, true);
        }
        else if (_recordAdmin != null)
        {
            TextoDetalle(_recordAdmin.Nombre, 0, -150, 760, 1.4f, Color.White, true);
            TextoDetalle(_recordAdmin.Puntaje.ToString("D8"), 0, -95, 760, 0.9f, Color.Gray, true);
            if (_modalAdmin == ModalAdmin.Eliminar)
                TextoDetalle("ESTA ACCION ES PERMANENTE", 0, -35, 760, 0.85f, RojoMejoras, true);
        }
        var teclas = TeclasAdmin;
        for (int f = 0; f < teclas.Length; f++)
            for (int c = 0; c < teclas[f].Length; c++)
            {
                var area = AreaTeclaAdmin(f, c);
                bool seleccionado = f == _filaAdmin && c == _columnaAdmin;
                batch.Draw(_pixel, area, seleccionado ? new Color(75, 15, 25) : new Color(25, 20, 20));
                DibujarContorno(batch, area, seleccionado ? RojoMejoras : Color.DimGray);
                float x = (area.Center.X - Game1.VistaPartida.Width * 0.5f) / Escala;
                float y = (area.Center.Y - Game1.VistaPartida.Height * 0.5f - _desplazamiento) / Escala;
                TextoDetalle(teclas[f][c], x, y - 12, area.Width / Escala - 10, 0.85f, Color.White, true);
            }
        if (_errorAdmin != null)
            TextoDetalle(_errorAdmin, 0, 212, 780, 0.8f, RojoMejoras, true);
    }
}
