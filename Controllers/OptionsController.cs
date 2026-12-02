using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using VEMOS.Models;

namespace VEMOS.Controllers;

public class OptionsController : Controller
{
    private Usuario ObtenerUsuarioSesion()
    {
        string datosUsuario = HttpContext.Session.GetString("UsuarioActual");
        if (string.IsNullOrWhiteSpace(datosUsuario))
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize<Usuario>(datosUsuario);
        }
        catch
        {
            return null;
        }
    }

    [HttpGet("/Options/Perfil")]
    public IActionResult Perfil(string mensaje = null)
    {
        Usuario usuarioSesion = ObtenerUsuarioSesion();
        if (usuarioSesion == null)
            return RedirectToAction("Index", "Home");

        ViewBag.Mensaje = mensaje;
        DB db = new DB();
        ViewBag.Amigos = db.ObtenerAmigos(usuarioSesion.id);
        ViewBag.RestaurantesFavoritos = db.ObtenerRestaurantesFavoritos(usuarioSesion.id);
        return View(usuarioSesion);
    }

    [HttpGet("/Favoritos")]
    [HttpGet("/Options/Favoritos")]
    public IActionResult Favoritos()
    {
        Usuario usuarioSesion = ObtenerUsuarioSesion();
        if (usuarioSesion == null)
            return RedirectToAction("Index", "Home");

        DB db = new DB();
        ViewBag.Favoritos = db.ObtenerRestaurantesFavoritos(usuarioSesion.id);
        return View();
    }

    [HttpPost("/Options/Perfil/Editar")]
    public IActionResult EditarPerfil(string username, string nombre, string apellido, string email)
    {
        Usuario usuarioSesion = ObtenerUsuarioSesion();
        if (usuarioSesion == null)
            return RedirectToAction("Index", "Home");

        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(nombre) ||
            string.IsNullOrWhiteSpace(apellido) || string.IsNullOrWhiteSpace(email))
        {
            ViewBag.Mensaje = "Completá todos los datos del perfil.";
            return RedirectToAction(nameof(Perfil));
        }

        usuarioSesion.username = username.Trim();
        usuarioSesion.nombre = nombre.Trim();
        usuarioSesion.apellido = apellido.Trim();
        usuarioSesion.email = email.Trim();

        new DB().ActualizarUsuario(usuarioSesion);
        HttpContext.Session.SetString("Usuario", usuarioSesion.username);
        HttpContext.Session.SetString("NombreCompleto", usuarioSesion.nombre);
        HttpContext.Session.SetString("UsuarioActual", JsonSerializer.Serialize(usuarioSesion));
        return RedirectToAction(nameof(Perfil));
    }

    [HttpGet("/Ajustes")]
    [HttpGet("/Options/Ajustes")]
    public IActionResult Ajustes()
    {
        return View();
    }

    [HttpGet("/FamiliaAmigos")]
    [HttpGet("/Options/Amigos")]
    public IActionResult Amigos(string mensaje = null)
    {
        DB db = new DB();
        Usuario usuario = ObtenerUsuarioSesion();
        if (usuario == null)
            return RedirectToAction("Index", "Home");

        ViewBag.Mensaje = mensaje;
        ViewBag.Amigos = db.ObtenerAmigos(usuario.id);
        ViewBag.Busqueda = string.Empty;
        ViewBag.ResultadosBusqueda = new List<Usuario>();
        return View();
    }

    [HttpGet("/Options/Usuarios/Buscar")]
    public IActionResult BuscarUsuarios(string q = "")
    {
        DB db = new DB();
        Usuario usuario = ObtenerUsuarioSesion();
        if (usuario == null)
            return RedirectToAction("Index", "Home");

        if (q == null)
        {
            q = string.Empty;
        }
        else
        {
            q = q.Trim();
        }

        ViewBag.Amigos = db.ObtenerAmigos(usuario.id);
        ViewBag.Busqueda = q;
        if (string.IsNullOrWhiteSpace(q))
        {
            ViewBag.ResultadosBusqueda = new List<Usuario>();
            return View("Amigos");
        }

        List<Restriccion> restriccionesUsuario = usuario.restricciones;
        if (restriccionesUsuario == null || restriccionesUsuario.Count == 0)
            restriccionesUsuario = db.GetRestriccionesByUsuario(usuario.username);

        List<Usuario> resultados = db.BuscarUsuariosPorTextoORestriccion(q, usuario.id);

        if (restriccionesUsuario != null && restriccionesUsuario.Count > 0)
        {
            List<Usuario> usuariosCompatibles = db.GetUsuariosByRestriccion(restriccionesUsuario);
            List<int> idsCompatibles = new List<int>();
            foreach (Usuario usuarioCompatible in usuariosCompatibles)
            {
                if (usuarioCompatible == null)
                    continue;

                if (usuarioCompatible.id == usuario.id)
                    continue;

                bool idExiste = false;
                foreach (int idCompatible in idsCompatibles)
                {
                    if (idCompatible == usuarioCompatible.id)
                    {
                        idExiste = true;
                        break;
                    }
                }

                if (!idExiste)
                    idsCompatibles.Add(usuarioCompatible.id);
            }

            List<Usuario> resultadosFiltrados = new List<Usuario>();
            foreach (Usuario resultado in resultados)
            {
                bool esCompatible = false;
                foreach (int idCompatible in idsCompatibles)
                {
                    if (idCompatible == resultado.id)
                    {
                        esCompatible = true;
                        break;
                    }
                }

                if (esCompatible)
                    resultadosFiltrados.Add(resultado);
            }

            resultados = resultadosFiltrados;
        }

        ViewBag.ResultadosBusqueda = resultados;
        return View("Amigos");
    }

    [HttpGet("/Options/Usuarios/Perfil")]
    public IActionResult PerfilPublico(string username)
    {
        DB db = new DB();
        Usuario usuarioActual = ObtenerUsuarioSesion();
        if (usuarioActual == null)
            return RedirectToAction("Index", "Home");

        if (username == null)
        {
            username = string.Empty;
        }
        else
        {
            username = username.Trim();
        }

        Usuario perfil = db.ObtenerPerfilPublico(username);
        if (perfil == null || perfil.id == usuarioActual.id)
            return RedirectToAction(nameof(Amigos));

        ViewBag.RestaurantesFavoritos = db.ObtenerRestaurantesFavoritos(perfil.id);
        ViewBag.EsAmigo = db.SonAmigos(usuarioActual.id, perfil.id);
        return View(perfil);
    }

    [HttpPost("/FamiliaAmigos/Agregar")]
    public IActionResult AgregarAmigo(string identificador)
    {
        DB db = new DB();
        Usuario usuario = ObtenerUsuarioSesion();
        if (usuario == null)
            return RedirectToAction("Index", "Home");

        if (string.IsNullOrWhiteSpace(identificador))
        {
            ViewBag.Mensaje = "Ingresá un usuario o correo electrónico.";
        }

        if (!db.AgregarAmigo(usuario.id, identificador))
        {
            ViewBag.Mensaje = "No encontramos a esa persona o ya forma parte de tus amigos.";
        }
        else
        {
            ViewBag.Mensaje = "¡Amigo agregado!";
        }

        return RedirectToAction(nameof(Amigos));
    }

    [HttpGet("/Options/Amigos/Lista")]
    public IActionResult ListaAmigos()
    {
        DB db = new DB();
        Usuario usuario = ObtenerUsuarioSesion();
        if (usuario == null)
            return Unauthorized();

        return Json(db.ObtenerAmigos(usuario.id));
    }

    [HttpPost("/Options/Amigos/AgregarFetch")]
    public IActionResult AgregarAmigoFetch([FromForm] string identificador)
    {
        DB db = new DB();
        Usuario usuario = ObtenerUsuarioSesion();
        if (usuario == null)
            return Unauthorized();

        if (string.IsNullOrWhiteSpace(identificador))
            return BadRequest(new { message = "Ingresá un usuario o correo electrónico." });

        if (!new DB().AgregarAmigo(usuario.id, identificador))
            return Conflict(new { message = "No encontramos a esa persona o ya forma parte de tus amigos." });

        return Ok(new { message = "¡Amigo agregado!", amigos = db.ObtenerAmigos(usuario.id) });
    }

    [HttpPost("/Options/Amigos/Eliminar")]
    public IActionResult EliminarAmigo([FromForm] int idAmigo)
    {
        DB db = new DB();
        Usuario usuario = ObtenerUsuarioSesion();
        if (usuario == null)
            return RedirectToAction("Index", "Home");

        if (idAmigo <= 0)
            return RedirectToAction(nameof(Amigos), new { mensaje = "No se pudo eliminar el amigo." });

        db.EliminarAmigo(usuario.id, idAmigo);
        return RedirectToAction(nameof(Amigos), new { mensaje = "Amigo eliminado de tu lista." });
    }

    [HttpPost("/Options/Favoritos/Toggle")]
    public IActionResult AlternarFavorito([FromForm] int idRestaurante)
    {
        DB db = new DB();
        Usuario usuario = ObtenerUsuarioSesion();
        if (usuario == null)
            return Unauthorized();

        bool favorito = db.AlternarRestauranteFavorito(usuario.id, idRestaurante);
        return Ok(new { favorito });
    }

    [HttpGet("/Options/Favoritos/Lista")]
    public IActionResult ListaFavoritos()
    {
        DB db = new DB();
        Usuario usuario = ObtenerUsuarioSesion();
        if (usuario == null)
            return Unauthorized();

        return Json(db.ObtenerRestaurantesFavoritos(usuario.id));
    }

    [HttpPost("/Options/Filtros/Guardar")]
    public IActionResult GuardarFiltros(List<string> restricciones)
    {
        DB db = new DB();
        Usuario usuario = ObtenerUsuarioSesion();
        if (usuario == null)
            return Unauthorized();

        List<string> restriccionesActuales = restricciones;
        if (restriccionesActuales == null)
            restriccionesActuales = new List<string>();

        db.ActualizarRestriccionesUsuario(usuario.id, restriccionesActuales);
        usuario.restricciones = db.GetRestriccionesByUsuario(usuario.username);
        HttpContext.Session.SetString("UsuarioActual", JsonSerializer.Serialize(usuario));

        List<string> nombresRestricciones = new List<string>();
        if (usuario.restricciones != null)
        {
            foreach (Restriccion restriccion in usuario.restricciones)
            {
                if (restriccion == null)
                    continue;

                nombresRestricciones.Add(restriccion.nombre);
            }
        }

        return Ok(new { restricciones = nombresRestricciones });
    }

    public IActionResult Reportar()
    {
        return View();
    }

    [HttpGet("/Chat")]
    public IActionResult Chat(int idConversacion = 0)
    {
        Usuario usuarioSesion = ObtenerUsuarioSesion();
        if (usuarioSesion == null)
        {
            return RedirectToAction("Index", "Home");
        }

        DB db = new DB();
        List<ConversacionChat> conversaciones = db.ObtenerConversacionesChat(usuarioSesion.id);

        int conversacionActiva = idConversacion;
        if (conversacionActiva <= 0)
        {
            if (conversaciones.Count > 0)
            {
                ConversacionChat primeraConversacion = conversaciones[0];
                conversacionActiva = primeraConversacion.id;
            }
            else
            {
                conversacionActiva = 0;
            }
        }

        Usuario otroUsuario = null;
        if (conversacionActiva > 0)
        {
            otroUsuario = db.ObtenerUsuarioConversacion(conversacionActiva, usuarioSesion.id);
        }

        List<MensajeChatViewModel> mensajes = new List<MensajeChatViewModel>();
        if (conversacionActiva > 0 && otroUsuario != null)
        {
            List<MensajeChat> mensajesChat = db.ObtenerMensajesChat(conversacionActiva);
            foreach (MensajeChat mensaje in mensajesChat)
            {
                mensajes.Add(CrearMensajeViewModel(mensaje, usuarioSesion.username));
            }
        }

        string nombreOtroUsuario = string.Empty;
        if (otroUsuario != null)
        {
            if (!string.IsNullOrWhiteSpace(otroUsuario.nombre))
                nombreOtroUsuario = otroUsuario.nombre.Trim();

            if (!string.IsNullOrWhiteSpace(otroUsuario.apellido))
            {
                if (string.IsNullOrWhiteSpace(nombreOtroUsuario))
                    nombreOtroUsuario = otroUsuario.apellido.Trim();
                else
                    nombreOtroUsuario = nombreOtroUsuario + " " + otroUsuario.apellido.Trim();
            }
        }

        string usernameOtroUsuario = string.Empty;
        if (otroUsuario != null)
        {
            if (!string.IsNullOrWhiteSpace(otroUsuario.username))
            {
                usernameOtroUsuario = otroUsuario.username;
            }
        }

        string nombreMostradoOtroUsuario = nombreOtroUsuario;
        if (string.IsNullOrWhiteSpace(nombreMostradoOtroUsuario))
        {
            nombreMostradoOtroUsuario = usernameOtroUsuario;
        }

        string inicialOtroUsuario = "U";
        if (otroUsuario != null && !string.IsNullOrWhiteSpace(otroUsuario.username))
        {
            inicialOtroUsuario = otroUsuario.username.Trim()[0].ToString().ToUpperInvariant();
        }

        List<ConversacionChatViewModel> conversacionesViewModel = new List<ConversacionChatViewModel>();
        foreach (ConversacionChat conversacion in conversaciones)
        {
            conversacionesViewModel.Add(CrearConversacionViewModel(conversacion, conversacionActiva));
        }

        ViewBag.Conversaciones = conversacionesViewModel;
        ViewBag.Mensajes = mensajes;
        ViewBag.ConversacionActiva = conversacionActiva;
        ViewBag.UsuarioActual = usuarioSesion.username;
        ViewBag.HayConversacionSeleccionada = otroUsuario != null;
        ViewBag.NombreOtroUsuario = nombreMostradoOtroUsuario;
        ViewBag.InicialOtroUsuario = inicialOtroUsuario;
        ViewBag.UsernameOtroUsuario = usernameOtroUsuario;

        return View("Chat");
    }

    private static ConversacionChatViewModel CrearConversacionViewModel(
        ConversacionChat conversacion,
        int conversacionActiva)
    {
        Usuario persona = conversacion.otroUsuario;
        string nombre = string.Empty;
        if (!string.IsNullOrWhiteSpace(persona.nombre))
            nombre = persona.nombre.Trim();

        if (!string.IsNullOrWhiteSpace(persona.apellido))
        {
            if (string.IsNullOrWhiteSpace(nombre))
                nombre = persona.apellido.Trim();
            else
                nombre = nombre + " " + persona.apellido.Trim();
        }

        string nombreUsuario = nombre;
        if (string.IsNullOrWhiteSpace(nombreUsuario))
        {
            nombreUsuario = persona.username;
        }

        string inicial = "U";
        if (!string.IsNullOrWhiteSpace(persona.username))
        {
            inicial = persona.username.Trim()[0].ToString().ToUpperInvariant();
        }

        string ultimoMensaje = "Iniciar conversación";
        if (conversacion.ultimoMensaje != null)
        {
            ultimoMensaje = conversacion.ultimoMensaje.texto;
        }

        return new ConversacionChatViewModel
        {
            Id = conversacion.id,
            NombreUsuario = nombreUsuario,
            Inicial = inicial,
            UltimoMensaje = ultimoMensaje,
            Activa = conversacion.id == conversacionActiva
        };
    }

    private static MensajeChatViewModel CrearMensajeViewModel(
        MensajeChat mensaje,
        string usuarioActual)
    {
        TimeZoneInfo zonaArgentina = ObtenerZonaArgentina();
        DateTime fechaUtc = DateTime.SpecifyKind(mensaje.fecha, DateTimeKind.Utc);
        DateTime fechaArgentina = TimeZoneInfo.ConvertTimeFromUtc(fechaUtc, zonaArgentina);

        return new MensajeChatViewModel
        {
            Texto = mensaje.texto,
            RemitenteNombre = mensaje.remitenteNombre,
            Hora = fechaArgentina.ToString("HH:mm"),
            Propio = string.Equals(usuarioActual, mensaje.remitenteNombre, StringComparison.Ordinal)
        };
    }

    private static TimeZoneInfo ObtenerZonaArgentina()
    {
        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById("Argentina Standard Time");
        }
        catch (TimeZoneNotFoundException)
        {
            return TimeZoneInfo.FindSystemTimeZoneById("America/Argentina/Buenos_Aires");
        }
    }

    [HttpPost]
    public IActionResult IniciarChat(string username)
    {
        Usuario usuarioSesion = ObtenerUsuarioSesion();
        if (usuarioSesion == null)
        {
            return RedirectToAction("Index", "Home");
        }

        if (string.IsNullOrWhiteSpace(username))
        {
            return RedirectToAction("Amigos");
        }
        DB db = new DB();
        Usuario otroUsuario = db.ObtenerPerfilPublico(username.Trim());
        if (otroUsuario == null || otroUsuario.id == usuarioSesion.id)
        {
            return RedirectToAction("Amigos");
        }

        int idConversacion = db.ObtenerOCrearConversacion(usuarioSesion.id, otroUsuario.id);
        if (idConversacion <= 0)
        {
            return RedirectToAction("Amigos", new { mensaje = "No se pudo iniciar la conversación." });
        }

        return RedirectToAction("Chat", new { idConversacion = idConversacion });
    }

    [HttpPost]
    public IActionResult EnviarMensaje(int idConversacion, string texto)
    {
        Usuario usuarioSesion = ObtenerUsuarioSesion();
        if (usuarioSesion == null)
        {
            return RedirectToAction("Index", "Home");
        }

        if (idConversacion > 0 && !string.IsNullOrWhiteSpace(texto) && texto.Trim().Length <= 1000)
        {
            DB db = new DB();
            db.AgregarMensajeChat(idConversacion, usuarioSesion.id, texto.Trim());
        }

        return RedirectToAction("Chat", new { idConversacion = idConversacion });
    }
    public IActionResult ObtenerMensajes(int idConversacion)
    {
        Usuario usuarioSesion = ObtenerUsuarioSesion();
        if (usuarioSesion == null)
        {
            return Unauthorized();
        }

        DB db = new DB();
        List<MensajeChat> mensajesChat = db.ObtenerMensajesChat(idConversacion);
        List<MensajeChatViewModel> mensajes = new List<MensajeChatViewModel>();
        foreach (MensajeChat mensaje in mensajesChat)
        {
            mensajes.Add(CrearMensajeViewModel(mensaje, usuarioSesion.username));
        }

        return Json(mensajes);
    }
}
