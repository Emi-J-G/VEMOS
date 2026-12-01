namespace VEMOS.Models;

using Microsoft.Data.SqlClient;
using Dapper;

public class DB
{
    string _connectionString = "Server=localhost;Database=VEMOSDB;Integrated Security=True;TrustServerCertificate=True;";

    private void CargarRestriccionesUsuario(Usuario usuario)
    {
        if (usuario == null)
            return;
        const string query = "exec CargarRestriccionesUsuario @idUsuario";
        using (SqlConnection connection = new SqlConnection(_connectionString))
        {
            List<Restriccion> restricciones = new List<Restriccion>(connection.Query<Restriccion>(query, new { idUsuario = usuario.id }));
            usuario.restricciones = restricciones;
        }
    }

    public List<Restriccion> GetRestricciones() {
        const string query = "exec getRestricciones";
        List<Restriccion> restricciones = new List<Restriccion>();
        using (SqlConnection connection = new SqlConnection(_connectionString))
        {
            restricciones = new List<Restriccion>(connection.Query<Restriccion>(query));
        }
        return restricciones;
    }

    public void EliminarAmigo(int idUsuario, int idAmigo)
    {
        const string query = "exec eliminarAmigo @idUsuario, @idAmigo";
        using (SqlConnection connection = new SqlConnection(_connectionString))
        {
            connection.Execute(query, new { idUsuario, idAmigo });
        }
    }
    
    public List<Restriccion> GetRestriccionesByUsuario(string usuario)
    {
        string query = "exec GetRestriccionesByUsuario @username";
        List<Restriccion> restricciones = new List<Restriccion>();
        if (string.IsNullOrWhiteSpace(usuario))
            return restricciones;

        using (SqlConnection connection = new SqlConnection(_connectionString))
        {
            restricciones = new List<Restriccion>(connection.Query<Restriccion>(query, new { username = usuario.Trim() }));
        }
        return restricciones;
    }
    public List<Usuario> GetUsuariosByRestriccion(List<Restriccion> Restricciones) {
        string query = "exec GetUsuariosByRestriccion @idRestriccion";
        List<Usuario> users = new List<Usuario>();
        if (Restricciones == null)
            return users;

        using (SqlConnection connection = new SqlConnection(_connectionString))
        {
            foreach (Restriccion r in Restricciones)
            {
                if (r == null || r.id <= 0)
                    continue;

                List<Usuario> encontrados = new List<Usuario>(connection.Query<Usuario>(query, new { idRestriccion = r.id }));
                foreach (Usuario encontrado in encontrados)
                {
                    if (encontrado == null)
                        continue;

                    bool yaExiste = false;
                    foreach (Usuario usuarioExistente in users)
                    {
                        if (usuarioExistente != null && usuarioExistente.id == encontrado.id)
                        {
                            yaExiste = true;
                            break;
                        }
                    }

                    if (!yaExiste)
                        users.Add(encontrado);
                }
            }
        }

        return users;
    }
    public List<Restaurante> GetRestaurantes()
    {
        const string query = "exec GetRestaurantes";
        List<Restaurante> restaurantes = new List<Restaurante>();
        List<string> restricciones = new List<string>();
        using (SqlConnection connection = new SqlConnection(_connectionString))
        {
            IEnumerable<Restaurante> restaurantesDb = connection.Query<Restaurante>(query);
            foreach (Restaurante restaurante in restaurantesDb)
            {
                if (restaurante != null)
                    restaurantes.Add(restaurante);
            }
        }
        foreach (Restaurante restaurante in restaurantes)
        {
            using (SqlConnection connection = new SqlConnection(_connectionString))
            {
                restricciones = new List<string>(connection.Query<string>(
                    "exec GetRestriccionesRestaurante @idRestaurante",
                    new { idRestaurante = restaurante.id }).ToList());
            }
            restaurante.restricciones = restricciones ?? new List<string>();
        }
        return restaurantes;
    }

    private void InsertarRestricciones(int idUsuario, IEnumerable<Restriccion> restricciones)
    {
        if (restricciones == null)
            return;

        List<string> nombresInsertados = new List<string>();
        foreach (Restriccion restriccion in restricciones)
        {
            if (restriccion == null)
                continue;

            if (string.IsNullOrWhiteSpace(restriccion.nombre))
                continue;

            string nombreRestriccion = restriccion.nombre.Trim();
            bool yaExiste = false;
            foreach (string nombreExistente in nombresInsertados)
            {
                if (string.Equals(nombreExistente, nombreRestriccion, StringComparison.OrdinalIgnoreCase))
                {
                    yaExiste = true;
                    break;
                }
            }

            if (yaExiste)
                continue;

            nombresInsertados.Add(nombreRestriccion);

            using (SqlConnection connection = new SqlConnection(_connectionString))
            {
                connection.Execute(
                "exec InsertarRestriccionesUsuario @idUsuario, @nombre",
                new { idUsuario, nombre = nombreRestriccion });
            }
        }
    }

    //agarra un objeto usuario y lo inserta en la base de datos, incluyendo sus restricciones.
    public void registrarUsuario(Usuario usuario) {
        if (usuario == null)
            throw new ArgumentNullException(nameof(usuario));

        string query = "exec insertUser @username, @nombre, @apellido, @email, @contrasena, @tipo";
        string userQuery = "exec getUsuarioByEmail @pemail";
        using (SqlConnection connection = new SqlConnection(_connectionString)) { 
            connection.Open();
            connection.Execute(query, new { username = usuario.username, nombre = usuario.nombre, apellido = usuario.apellido, email = usuario.email, contrasena = usuario.contrasena, tipo = usuario.tipo });
            Usuario usuarioRegistrado = connection.QueryFirstOrDefault<Usuario>(userQuery, new { pemail = usuario.email });
            if (usuarioRegistrado == null)
                throw new InvalidOperationException("No se pudo recuperar el usuario registrado.");

            usuario.id = usuarioRegistrado.id;

            if (usuario.restricciones != null && usuario.restricciones.Count > 0)
                InsertarRestricciones(usuario.id, usuario.restricciones);
        }
    }

    //devuelve un usuario si existe en la base de datos, si no devuelve null.
    public Usuario validarUsuario(string email, string contraseña) {
        if (string.IsNullOrWhiteSpace(email) || contraseña == null)
            return null;

        string query = "exec validateUserByEmNPass @pemail, @pass";
        string rquery = "exec getRestriccionesByidUser @idUser";
        Usuario user = new Usuario();
        using (SqlConnection connection = new SqlConnection(_connectionString)) {
            connection.Open();
            Usuario usuario = connection.QueryFirstOrDefault<Usuario>(query, new { pemail = email.Trim(), pass = contraseña });
            if (usuario != null) {
                List<Restriccion> restricciones = new List<Restriccion>(connection.Query<Restriccion>(rquery, new { idUser = usuario.id }));
                usuario.restricciones = restricciones;
            }
            user = usuario;
        }
        return user;
    }

    //trae un usuario si su user existe
    public Usuario nomUsuarioExiste(string username) {
        if (string.IsNullOrWhiteSpace(username))
            return null;
        Usuario usuario = new Usuario();
        string query = "exec getUsuarioByUsername @username";
        using (SqlConnection connection = new SqlConnection(_connectionString)) {
            connection.Open();
            usuario = connection.QueryFirstOrDefault<Usuario>(query, new { username = username.Trim() });
            if (usuario != null)
                CargarRestriccionesUsuario(usuario);
        }
        return usuario;
    }
    public Usuario emUsuarioExiste(string email) {
        if (string.IsNullOrWhiteSpace(email))
            return null;

        string query = "exec getUsuarioByEmail @pemail";
        Usuario usuario = new Usuario();
        using (SqlConnection connection = new SqlConnection(_connectionString)) {
            connection.Open();
            usuario = connection.QueryFirstOrDefault<Usuario>(query, new { pemail = email});
            if (usuario != null)
                CargarRestriccionesUsuario(usuario);
        }
        return usuario;
    }

    public Usuario ObtenerUsuarioPorEmail(string email)
    {
        if (string.IsNullOrWhiteSpace(email))
            return null;

        string query = "exec getUsuarioByEmail @pemail";
        string rquery = "exec getRestriccionesByidUser @idUser";

        Usuario usuario = null;

        using (SqlConnection connection = new SqlConnection(_connectionString))
        {
            connection.Open();
            usuario = connection.QueryFirstOrDefault<Usuario>(query, new { pemail = email });

            if (usuario == null)
                return null;

            CargarRestriccionesUsuario(usuario);
        }
        return usuario;
    }

    public void ActualizarUsuario(Usuario usuario)
        {
            const string query = "exec updateUser @username, @nombre, @apellido, @email, @id";

            using (SqlConnection connection = new SqlConnection(_connectionString))
            {
                connection.Execute(query, new
                {
                    usuario.id,
                    usuario.username,
                    usuario.nombre,
                    usuario.apellido,
                    usuario.email
                });
            }
        }

    public List<Usuario> ObtenerAmigos(int idUsuario)
        {
            const string query = "exec getAmigos @idUsuario";
            List <Usuario> amigos = new List<Usuario>();
            using (SqlConnection connection = new SqlConnection(_connectionString))
            {
                amigos = new List<Usuario>(connection.Query<Usuario>(query, new { idUsuario }));
            }
            return amigos;
        }

        public List<Usuario> BuscarUsuariosPorTextoORestriccion(string texto, int idUsuario)
        {
            const string query = "exec BuscarUsuariosPorTextoORestriccion @idUsuario, @texto";
            List<Usuario> usuarios = new List<Usuario>();
            if (idUsuario <= 0)
                return usuarios;

            using (SqlConnection connection = new SqlConnection(_connectionString))
            {
                usuarios = new List<Usuario>(connection.Query<Usuario>(
                    query,
                    new { idUsuario, texto = string.IsNullOrWhiteSpace(texto) ? string.Empty : texto.Trim() }).ToList());
            }
            return usuarios;
        }

    public Usuario ObtenerPerfilPublico(string identificador)
        {
            const string query = "exec ObtenerPerfilPublico @identificador";
            Usuario usuario = new Usuario();
            using (SqlConnection connection = new SqlConnection(_connectionString))
            {
                usuario = connection.QueryFirstOrDefault<Usuario>(query, new { identificador });
            }
            if (usuario == null)
            {
                return null;
            }

            return usuario;
        }

    public bool SonAmigos(int idUsuarioA, int idUsuarioB)
        {
            const string query = "exec VerificarAmigos @idUsuarioA, @idUsuarioB";
            bool sonAmigos = false;
            using (SqlConnection connection = new SqlConnection(_connectionString))
            {
                sonAmigos = connection.ExecuteScalar<bool>(query, new { idUsuarioA, idUsuarioB });
            }
            return sonAmigos;
        }

    public List<Restaurante> ObtenerRestaurantesFavoritos(int idUsuario)
        {
            const string query = "exec GetRestaurantesFavoritos @idUsuario";
            List<Restaurante> restaurantes = new List<Restaurante>();
            using (SqlConnection connection = new SqlConnection(_connectionString))
            {
                restaurantes = new List<Restaurante>(connection.Query<Restaurante>(query, new { idUsuario }));
            }
            return restaurantes;
        }

    public List<Plato> ObtenerPlatosFavoritos(int idUsuario)
        {
            const string query = "exec GetPlatosFavoritos @idUsuario";
            List<Plato> platos = new List<Plato>();
            using (SqlConnection connection = new SqlConnection(_connectionString))
            {
                platos = new List<Plato>(connection.Query<Plato>(query, new { idUsuario }));
            }
            return platos;
        }

    public void ActualizarRestriccionesUsuario(int idUsuario, List<string> restricciones)
        {
            if (idUsuario <= 0)
                return;

            using (SqlConnection connection = new SqlConnection(_connectionString))
            {
                connection.Execute(
                    "exec DeleteRestriccionUsuario @idUsuario",
                    new { idUsuario });
            }
            foreach (string nombre in restricciones)
            {
                using (SqlConnection connection = new SqlConnection(_connectionString))
                {
                connection.Execute(
                    "exec InsertRestriccionUsuario @idUsuario, @nombre",
                    new { idUsuario, nombre });
                }
            }
        }

    public List<int> ObtenerIdsRestaurantesFavoritos(int idUsuario)
        {
            const string query = "exec GetIdsRestaurantesFavoritos @idUsuario";
            List<int> ids = new List<int>();
            using (SqlConnection connection = new SqlConnection(_connectionString))
            {
                ids = new List<int>(connection.Query<int>(query, new { idUsuario }));
            }
            return ids;
        }

    public bool AlternarRestauranteFavorito(int idUsuario, int idRestaurante)
        {
            const string query = "exec AlternarRestauranteFavorito @idUsuario, @idRestaurante";
            bool resultado = false;
            using (SqlConnection connection = new SqlConnection(_connectionString))
            {
                resultado = connection.ExecuteScalar<bool>(query, new { idUsuario, idRestaurante });
            }
            return resultado;
        }

    public bool AgregarAmigo(int idUsuario, string identificador)
        {
            const string query = "exec AgregarAmigo @idUsuario, @identificador";
            if (idUsuario <= 0 || string.IsNullOrWhiteSpace(identificador))
                return false;

            bool resultado = false;
            using (SqlConnection connection = new SqlConnection(_connectionString))
            {
                resultado = connection.ExecuteScalar<bool>(query, new { idUsuario, identificador = identificador.Trim() });
            }
            return resultado;
        }

        public int ObtenerOCrearConversacion(int idUsuarioA, int idUsuarioB)
        {
            if (idUsuarioA <= 0 || idUsuarioB <= 0)
                throw new ArgumentException("Los usuarios de la conversación no son válidos.");
            if (idUsuarioA == idUsuarioB)
                throw new ArgumentException("No se puede crear un chat consigo mismo.");

            int idMenor = Math.Min(idUsuarioA, idUsuarioB);
            int idMayor = Math.Max(idUsuarioA, idUsuarioB);

            const string query = "exec GetConversacion @idUsuarioA, @idUsuarioB";
            int idConversacion = 0;
            using (SqlConnection connection = new SqlConnection(_connectionString))
            {
                idConversacion = connection.ExecuteScalar<int>(query, new
                {
                    idUsuarioA = idMenor,
                    idUsuarioB = idMayor
                });
            }
            return idConversacion;
        }

        public bool UsuarioPerteneceAConversacion(int idUsuario, int idConversacion)
        {
            const string query = "exec VerUsuarioPerteneceAConversacion @idUsuario, @idConversacion";
            bool pertenece = false;
            using (SqlConnection connection = new SqlConnection(_connectionString))
            {
                pertenece = connection.ExecuteScalar<bool>(query, new { idUsuario, idConversacion });
            }
            return pertenece;
        }

        public void AgregarMensajeChat(int idConversacion, int idRemitente, string texto)
        {
            const string query = @"exec AgregarMensajeChat @idConversacion, @idRemitente, @texto";
            if (idConversacion <= 0 || idRemitente <= 0 || string.IsNullOrWhiteSpace(texto))
                return;

            using (SqlConnection connection = new SqlConnection(_connectionString))
            {
                connection.Execute(query, new { idConversacion, idRemitente, texto = texto.Trim() });
            }
        }

        public List<MensajeChat> ObtenerMensajesChat(int idConversacion)
        {
            const string query = @"exec ObtenerMensajesChat @idConversacion";
            List<MensajeChat> mensajes = new List<MensajeChat>();
            if (idConversacion <= 0)
                return mensajes;

            using (SqlConnection connection = new SqlConnection(_connectionString))
            {
                mensajes = new List<MensajeChat>(connection.Query<MensajeChat>(query, new { idConversacion }));
            }

            foreach (MensajeChat mensaje in mensajes)
            {
                if (mensaje.fecha.Kind == DateTimeKind.Unspecified)
                    mensaje.fecha = DateTime.SpecifyKind(mensaje.fecha, DateTimeKind.Utc);
                else if (mensaje.fecha.Kind == DateTimeKind.Local)
                    mensaje.fecha = mensaje.fecha.ToUniversalTime();
            }
            return mensajes;
        }

        public Usuario ObtenerUsuarioConversacion(int idConversacion, int idUsuarioActual)
        {
            const string query = "exec GetUsuarioConversacion @idConversacion, @idUsuarioActual";
            Usuario usuario = new Usuario();
            using (SqlConnection connection = new SqlConnection(_connectionString))
            {
                usuario = connection.QueryFirstOrDefault<Usuario>(query, new { idConversacion, idUsuarioActual });
            }
            if (usuario == null)
            {
                return null;
            }
            return usuario;
        }

        public List<ConversacionChat> ObtenerConversacionesChat(int idUsuario)
        {
            const string query = "exec GetMiembrosConversacion @idUsuario";
            const string ultimoQuery = "exec GetUltimoMensaje @idConversacion";
            List<ConversacionChat> conversaciones = new List<ConversacionChat>();

            using (SqlConnection connection = new SqlConnection(_connectionString))
            {
                conversaciones = new List<ConversacionChat>(connection.Query<ConversacionChat, Usuario, ConversacionChat>(
                    query,
                    (conversacion, usuario) =>
                    {
                        conversacion.otroUsuario = usuario;
                        return conversacion;
                    },
                    new { idUsuario },
                    splitOn: "id").ToList());
            }

            foreach (ConversacionChat conversacion in conversaciones)
            {
                using (SqlConnection connection = new SqlConnection(_connectionString))
                {
                    conversacion.ultimoMensaje = connection.QueryFirstOrDefault<MensajeChat>(
                        ultimoQuery,
                        new { idConversacion = conversacion.id });
                }

                if (conversacion.ultimoMensaje != null)
                {
                    conversacion.ultimoMensaje.fecha = DateTime.SpecifyKind(
                        conversacion.ultimoMensaje.fecha,
                        DateTimeKind.Utc);
                }
            }

            return conversaciones;
        }
    }
