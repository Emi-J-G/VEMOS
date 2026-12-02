using System.Diagnostics;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using VEMOS.Models;

namespace VEMOS.Controllers;

public class HomeController : Controller
{
    private readonly ILogger<HomeController> _logger;

    public HomeController(ILogger<HomeController> logger)
    {
        _logger = logger;
    }

    public IActionResult Index(string mensaje, bool abrirRegistro = false)
    {
        if (!string.IsNullOrEmpty(HttpContext.Session.GetString("Usuario")))
        {
            return RedirectToAction("Home");
        }

        ViewBag.Usuario = HttpContext.Session.GetString("Usuario");
        ViewBag.NombreCompleto = HttpContext.Session.GetString("NombreCompleto");
        ViewBag.Mensaje = mensaje;
        ViewBag.AbrirRegistro = abrirRegistro;
        return View();
    }

    private Usuario? ObtenerUsuarioSesion()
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

    public IActionResult Home()
    {
        if (string.IsNullOrEmpty(HttpContext.Session.GetString("Usuario")))
            return RedirectToAction("Index");

        DB db = new DB();
        List<Restriccion> filtrosActivos = new List<Restriccion>();
        string usernameSesion = HttpContext.Session.GetString("Usuario");
        filtrosActivos = db.GetRestriccionesByUsuario(usernameSesion);
        ViewBag.filtrosActivos = filtrosActivos;

        List<Restriccion> restriccionesDisponiblesDb = db.GetRestricciones();
        List<string> todasRestricciones = new List<string>();
        foreach (Restriccion restriccion in restriccionesDisponiblesDb)
        {
            string nombreRestriccion = restriccion.nombre;
            if (string.IsNullOrWhiteSpace(nombreRestriccion))
                continue;

            bool yaExiste = false;
            foreach (string nombreExistente in todasRestricciones)
            {
                if (string.Equals(nombreExistente, nombreRestriccion, StringComparison.OrdinalIgnoreCase))
                {
                    yaExiste = true;
                    break;
                }
            }

            if (!yaExiste)
            {
                todasRestricciones.Add(nombreRestriccion);
            }
        }

        List<string> nombresActivos = new List<string>();
        foreach (Restriccion filtro in filtrosActivos)
        {
            if (string.IsNullOrWhiteSpace(filtro.nombre))
                continue;

            string nombreActivo = filtro.nombre.Trim();
            bool yaExiste = false;
            foreach (string nombreExistente in nombresActivos)
            {
                if (string.Equals(nombreExistente, nombreActivo, StringComparison.OrdinalIgnoreCase))
                {
                    yaExiste = true;
                    break;
                }
            }

            if (!yaExiste)
                nombresActivos.Add(nombreActivo);
        }

        List<FiltroEditorViewModel> filtrosEditor = new List<FiltroEditorViewModel>();
        foreach (string nombre in todasRestricciones)
        {
            bool seleccionado = false;
            foreach (string nombreActivo in nombresActivos)
            {
                if (string.Equals(nombreActivo, nombre, StringComparison.OrdinalIgnoreCase))
                {
                    seleccionado = true;
                    break;
                }
            }

            filtrosEditor.Add(new FiltroEditorViewModel
            {
                Nombre = nombre,
                Seleccionado = seleccionado,
                ClaseSeleccionado = seleccionado ? "is-selected" : string.Empty,
                AriaPressed = seleccionado ? "true" : "false",
                TextoCheck = seleccionado ? "✓" : "+"
            });
        }

        ViewBag.FiltrosEditor = filtrosEditor;

        Usuario usuarioSesion = ObtenerUsuarioSesion();
        int usuarioId;
        if (usuarioSesion != null)
        {
            usuarioId = usuarioSesion.id;
        }
        else
        {
            usuarioId = 0;
        }

        if (usuarioId > 0)
        {
            List<Plato> platosFavoritos = db.ObtenerPlatosFavoritos(usuarioId);
            List<Restaurante> restaurantesFavoritos = db.ObtenerRestaurantesFavoritos(usuarioId);

            ViewBag.PlatosFavoritos = platosFavoritos;
            ViewBag.RestaurantesFavoritos = restaurantesFavoritos;
            bool hayPlatosFavoritos = platosFavoritos.Count > 0;
            bool hayRestaurantesFavoritos = restaurantesFavoritos.Count > 0;
            ViewBag.HayFavoritos = hayPlatosFavoritos || hayRestaurantesFavoritos;

            if (hayPlatosFavoritos)
                ViewBag.TituloFavoritos = "Tus platos favoritos";
            else if (hayRestaurantesFavoritos)
                ViewBag.TituloFavoritos = "Tus restaurantes favoritos";
            else
                ViewBag.TituloFavoritos = "Sin favoritos";
        }
        else
        {
            ViewBag.PlatosFavoritos = new List<Plato>();
            ViewBag.RestaurantesFavoritos = new List<Restaurante>();
            ViewBag.HayFavoritos = false;
            ViewBag.TituloFavoritos = "Sin favoritos";
        }

        return View();
    }

    public IActionResult Mapa()
    {
        if (string.IsNullOrEmpty(HttpContext.Session.GetString("Usuario")))
            return RedirectToAction("Index");

        DB db = new DB();
        string usuario = HttpContext.Session.GetString("Usuario");
        List<Restriccion> restriccionesUsuario = db.GetRestriccionesByUsuario(usuario);
        List<Restaurante> restaurantes = db.GetRestaurantes();
        List<Restriccion> restriccionesDisponibles = db.GetRestricciones();

        List<string> restriccionesUsuarioNombres = new List<string>();
        foreach (Restriccion restriccionUsuario in restriccionesUsuario)
        {
            if (string.IsNullOrWhiteSpace(restriccionUsuario.nombre))
                continue;

            bool yaExiste = false;
            foreach (string nombreExistente in restriccionesUsuarioNombres)
            {
                if (string.Equals(nombreExistente, restriccionUsuario.nombre, StringComparison.OrdinalIgnoreCase))
                {
                    yaExiste = true;
                    break;
                }
            }

            if (!yaExiste)
                restriccionesUsuarioNombres.Add(restriccionUsuario.nombre);
        }

        List<MapaFiltroViewModel> filtros = new List<MapaFiltroViewModel>();
        List<string> restriccionesDisponiblesNombres = new List<string>();
        foreach (Restriccion restriccionDisponible in restriccionesDisponibles)
        {
            if (string.IsNullOrWhiteSpace(restriccionDisponible.nombre))
                continue;

            string nombreRestriccion = restriccionDisponible.nombre;
            bool yaExiste = false;
            foreach (string nombreExistente in restriccionesDisponiblesNombres)
            {
                if (string.Equals(nombreExistente, nombreRestriccion, StringComparison.OrdinalIgnoreCase))
                {
                    yaExiste = true;
                    break;
                }
            }

            if (yaExiste)
                continue;

            restriccionesDisponiblesNombres.Add(nombreRestriccion);

            bool activo = false;
            foreach (string nombreUsuario in restriccionesUsuarioNombres)
            {
                if (string.Equals(nombreUsuario, nombreRestriccion, StringComparison.OrdinalIgnoreCase))
                {
                    activo = true;
                    break;
                }
            }

            filtros.Add(new MapaFiltroViewModel
            {
                Nombre = nombreRestriccion,
                Activo = activo
            });
        }

        List<MapaRestauranteViewModel> restaurantesMapa = new List<MapaRestauranteViewModel>();
        foreach (Restaurante restaurante in restaurantes)
        {
            restaurantesMapa.Add(new MapaRestauranteViewModel
            {
                Id = restaurante.id,
                Nombre = restaurante.nombre ?? string.Empty,
                Lat = restaurante.lat,
                Lng = restaurante.lng,
                Descripcion = restaurante.descripcion ?? string.Empty,
                Restricciones = restaurante.restricciones ?? new List<string>()
            });
        }

        List<string> restriccionesUsuarioJson = new List<string>();
        foreach (Restriccion restriccionUsuario in restriccionesUsuario)
        {
            if (string.IsNullOrWhiteSpace(restriccionUsuario.nombre))
                continue;

            bool yaExiste = false;
            foreach (string nombreExistente in restriccionesUsuarioJson)
            {
                if (string.Equals(nombreExistente, restriccionUsuario.nombre, StringComparison.OrdinalIgnoreCase))
                {
                    yaExiste = true;
                    break;
                }
            }

            if (!yaExiste)
                restriccionesUsuarioJson.Add(restriccionUsuario.nombre);
        }

        List<string> restriccionesTodosJson = new List<string>();
        foreach (Restriccion restriccionDisponible in restriccionesDisponibles)
        {
            if (string.IsNullOrWhiteSpace(restriccionDisponible.nombre))
                continue;

            bool yaExiste = false;
            foreach (string nombreExistente in restriccionesTodosJson)
            {
                if (string.Equals(nombreExistente, restriccionDisponible.nombre, StringComparison.OrdinalIgnoreCase))
                {
                    yaExiste = true;
                    break;
                }
            }

            if (!yaExiste)
                restriccionesTodosJson.Add(restriccionDisponible.nombre);
        }

        int cantidadRestriccionesActivas = 0;
        foreach (MapaFiltroViewModel filtroMapa in filtros)
        {
            if (filtroMapa.Activo)
                cantidadRestriccionesActivas++;
        }

        MapaViewModel model = new MapaViewModel
        {
            Filtros = filtros,
            RestaurantesJson = JsonSerializer.Serialize(restaurantesMapa),
            RestriccionesUsuarioJson = JsonSerializer.Serialize(restriccionesUsuarioJson),
            RestriccionesTodosJson = JsonSerializer.Serialize(restriccionesTodosJson),
            CantidadRestriccionesActivas = cantidadRestriccionesActivas
        };

        return View(model);
    }

    public IActionResult DetalleRestaurante(string nombre)
    {
        if (string.IsNullOrEmpty(HttpContext.Session.GetString("Usuario")))
            return RedirectToAction("Index");

        DB db = new DB();
        List<Restaurante> restaurantes = db.GetRestaurantes();
        Restaurante restaurante = null;
        foreach (Restaurante restauranteItem in restaurantes)
        {
            if (!string.Equals(restauranteItem.nombre, nombre, StringComparison.OrdinalIgnoreCase))
                continue;

            restaurante = restauranteItem;
            break;
        }
        List <Plato> platos = db.ObtenerPlatosRestaurante(restaurante.id);
        ViewBag.Platos = platos;
        if (restaurante == null)
            return NotFound();

        Usuario usuarioSesion = ObtenerUsuarioSesion();
        bool esFavorito = false;
        if (usuarioSesion != null)
        {
            List<int> idsFavoritos = db.ObtenerIdsRestaurantesFavoritos(usuarioSesion.id);
            foreach (int idFavorito in idsFavoritos)
            {
                if (idFavorito == restaurante.id)
                {
                    esFavorito = true;
                    break;
                }
            }
        }

        DetalleRestauranteViewModel model = new DetalleRestauranteViewModel
        {
            Restaurante = restaurante,
            EsFavorito = esFavorito,
            FotoUrl = restaurante.foto ?? string.Empty,
            TextoFavorito = esFavorito ? "Quitar de favoritos" : "Guardar favorito"
        };

        return View(model);
    }

    [HttpGet("/Buscar")]
    public IActionResult Buscar(string q, string filtro)
    {
        if (string.IsNullOrEmpty(HttpContext.Session.GetString("Usuario")))
            return RedirectToAction("Index", new { abrirRegistro = true });

        if (q == null)
                q = string.Empty;
    
        else
            q = q.Trim();

        if (filtro == null)
            filtro = string.Empty;

        ViewBag.Query = q;
        ViewBag.Filtro = filtro;

        List<Restaurante> restaurantes = new DB().GetRestaurantes();
        if (!string.IsNullOrWhiteSpace(q))
        {
            List<Restaurante> restaurantesFiltrados = new List<Restaurante>();
            foreach (Restaurante r in restaurantes)
            {
                string nombre = r.nombre;
                if (nombre == null)
                    nombre = string.Empty;

                string direccion = r.direccion;
                if (direccion == null)
                    direccion = string.Empty;

                string descripcion = r.descripcion;
                if (descripcion == null)
                    descripcion = string.Empty;

                bool coincideNombre = nombre.Contains(q, StringComparison.OrdinalIgnoreCase);
                bool coincideDireccion = direccion.Contains(q, StringComparison.OrdinalIgnoreCase);
                bool coincideDescripcion = descripcion.Contains(q, StringComparison.OrdinalIgnoreCase);

                if (coincideNombre || coincideDireccion || coincideDescripcion)
                    restaurantesFiltrados.Add(r);
            }

            restaurantes = restaurantesFiltrados;
        }

        List<RestauranteVistaViewModel> resultados = new List<RestauranteVistaViewModel>();
        foreach (Restaurante restaurante in restaurantes)
        {
            string foto = restaurante.foto?.Trim() ?? string.Empty;
            string fotoUrl = string.IsNullOrWhiteSpace(foto)
                ? "/Images/Arturito.jpg"
                : foto.StartsWith("/", StringComparison.Ordinal) || foto.StartsWith("http", StringComparison.OrdinalIgnoreCase)
                    ? foto
                    : $"/Images/{foto}";

            resultados.Add(new RestauranteVistaViewModel
            {
                Id = restaurante.id,
                Nombre = restaurante.nombre ?? string.Empty,
                Direccion = restaurante.direccion ?? string.Empty,
                Descripcion = restaurante.descripcion ?? string.Empty,
                Tipo = restaurante.tipo ?? string.Empty,
                FotoUrl = fotoUrl,
                Restricciones = restaurante.restricciones ?? new List<string>()
            });
        }

        ViewBag.Resultados = resultados;
        ViewBag.TituloResultados = string.IsNullOrWhiteSpace(q)
            ? "Lugares para descubrir"
            : $"Resultados para “{q}”";

        return View();
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
