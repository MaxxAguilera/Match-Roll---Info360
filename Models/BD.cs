using Dapper;
using Microsoft.Data.SqlClient;
namespace MatchRollInfo360.Models
{
    public class BD
    {
        private static string _connectionString = @"Server=localhost;DataBase=MatchAndRoll;Integrated Security=True;TrustServerCertificate=True;";

        public string BuscarSesion(string email, string contraseña)
        {
            string id = "-1";

            string query = @"
                    SELECT idUsuario
                    FROM Usuarios
                    WHERE email = @Email
                    AND contraseña = @contraseña";

            using (SqlConnection connection = new SqlConnection(_connectionString))
            {
                string? resultado = connection.QueryFirstOrDefault<string>(query, new { Email = email, contraseña = contraseña });

                if (resultado != null)
                {
                    id = resultado;
                }
            }
            return id;
        }

        public bool ValidarNombreUsuario(string apodo)
        {
            string query = @"
                SELECT COUNT(apodo)
                FROM Usuarios
                WHERE apodo = @apodo";

            int count = 0;
            using (SqlConnection connection = new SqlConnection(_connectionString))
            {
                count = connection.QueryFirstOrDefault<int>(query, new { apodo = apodo});
            }

            if (count > 0)
            {
                return false; 
            }
            else
            {
                return true; 
            }
        }
        public bool ValidarCambiodeNombreUsuario(string apodo)
        {
            string query = @"
                SELECT COUNT(apodo)
                FROM Usuarios
                WHERE apodo = @apodo";

            int count = 0;
            using (SqlConnection connection = new SqlConnection(_connectionString))
            {
                count = connection.Query<int>(query, new { apodo = apodo}).ToList().Count;
            }

            if (count > 1)
            {
                return false; 
            }
            else
            {
                return true; 
            }
        }

        public bool ValidarCambiodeEmail(string email)
        {
            string query = @"
                SELECT COUNT(email)
                FROM Usuarios
                WHERE email = @email";

            int count = 0;
            using (SqlConnection connection = new SqlConnection(_connectionString))
            {
                count = connection.Query<int>(query, new { email = email}).ToList().Count;
            }

            if (count > 1)
            {
                return false; 
            }
            else
            {
                return true; 
            }
        }
        public bool ValidarEmail(string email)
        {
            string query = @"
                    SELECT COUNT(email)
                    FROM Usuarios
                    WHERE email = @Email";
            int count = 0;

            using (SqlConnection connection = new SqlConnection(_connectionString))
            {
                count = connection.QueryFirstOrDefault<int>(query, new { Email = email });
            }

            if (count > 0)
            {
                return false; 
            }
            else
            {
                return true; 
            }
        }

        public void ActualizarUsuarioEtiquetas(int idUsuario, List<int> IdsEtiquetas)
        {
            using (SqlConnection connection = new SqlConnection(_connectionString))
            {
                var ids = (IdsEtiquetas ?? new List<int>())
                    .Where(x => x > 0)
                    .Distinct()
                    .ToList();

                connection.Execute("DELETE FROM UsuarioEtiquetas WHERE idUsuario = @idUsuario", new { idUsuario = idUsuario });

                if (!ids.Any())
                {
                    AsegurarEtiquetaAleatoria(idUsuario);
                    return;
                }

                foreach (var idEtiqueta in ids)
                {
                    connection.Execute(@"
                        IF NOT EXISTS (
                            SELECT 1
                            FROM UsuarioEtiquetas
                            WHERE idUsuario = @idUsuario
                              AND idEtiqueta = @idEtiqueta)
                        BEGIN
                            INSERT INTO UsuarioEtiquetas (idUsuario, idEtiqueta)
                            VALUES (@idUsuario, @idEtiqueta)
                        END;",
                        new { idUsuario = idUsuario, idEtiqueta = idEtiqueta });
                }
            }
        }
        public void ActualizarUsuario(Usuario usuario)
        {
            using (SqlConnection connection = new SqlConnection(_connectionString))
            {
                var sql = @"
                    UPDATE Usuarios
                    SET apodo = @apodo,
                        contraseña = @contraseña,
                        nombre = @nombre,
                        apellido = @apellido,
                        tipoUsuario = @tipoUsuario,
                        idUbicacion = @idUbicacion,
                        email = @email,
                        biografia = @biografia,
                        instrumentoPrincipal = @instrumentoPrincipal,
                        nivelExperiencia = @nivelExperiencia,
                        genero = @genero,
                        edad = @edad,
                        videoPrincipal = @videoPrincipal
                    WHERE idUsuario = @idUsuario;";

                connection.Execute(sql, new
                {
                    usuario.idUsuario,
                    usuario.apodo,
                    usuario.contraseña,
                    usuario.nombre,
                    usuario.apellido,
                    usuario.tipoUsuario,
                    usuario.idUbicacion,
                    usuario.email,
                    usuario.biografia,
                    usuario.instrumentoPrincipal,
                    usuario.nivelExperiencia,
                    usuario.genero,
                    usuario.edad,
                    usuario.videoPrincipal,
                    usuario.fechaNacimiento});
            }
        }
        public void GuardarVideoDesdeUsuario(Usuario usuario)
        {
            using (SqlConnection connection = new SqlConnection(_connectionString))
            {
                connection.Execute(
                    "UPDATE Usuarios SET videoPrincipal = @videoPrincipal WHERE idUsuario = @idUsuario",
                    new { idUsuario = usuario.idUsuario, videoPrincipal = usuario.videoPrincipal.Trim() });
            }
        }

        public List<Usuario> ObtenerUsuarios()
        {
            List<Usuario> usuarios = new List<Usuario>();
            using (SqlConnection connection = new SqlConnection(_connectionString))
            {
                usuarios = connection.Query<Usuario>("SELECT * FROM Usuarios").ToList();

                foreach (var usuario in usuarios)
                {
                    usuario.etiquetas = connection.Query<Etiqueta>(@"
                        SELECT e.idEtiqueta, e.nombreEtiqueta
                        FROM Etiquetas e
                        INNER JOIN UsuarioEtiquetas ue ON e.idEtiqueta = ue.idEtiqueta
                        WHERE ue.idUsuario = @IdUsuario
                        ORDER BY e.idEtiqueta",
                        new { IdUsuario = usuario.idUsuario }).ToList();
                }
            }
            return usuarios;
        }

        public List<SalaEnsayo> ObtenerSalas()
        {
            List<SalaEnsayo> salas = new List<SalaEnsayo>();

            using (SqlConnection connection = new SqlConnection(_connectionString))
            {
                salas = connection.Query<SalaEnsayo>("SELECT * FROM SalasEnsayo").ToList();
            }
            return salas;
        }

        public List<Reserva> ObtenerReservas()
        {
            List<Reserva> reservas = new List<Reserva>();

            using (SqlConnection connection = new SqlConnection(_connectionString))
            {
                reservas = connection.Query<Reserva>("SELECT * FROM Reservas").ToList();
            }
            return reservas;
        }

        public Usuario? ObtenerUsuarioPorId(int idUsuario)
        {
            Usuario? user = null;
            using (SqlConnection connection = new SqlConnection(_connectionString))
            {
                user = connection.QueryFirstOrDefault<Usuario>("SELECT * FROM Usuarios WHERE IdUsuario = @IdUsuario", new { IdUsuario = idUsuario });
            }
            return user;
        }
        public void CrearUsuarioNoCompleto(Usuario usuario)
        {
            using (SqlConnection connection = new SqlConnection(_connectionString))
            {
                var sql = @"
                    INSERT INTO Usuarios (email, contraseña, apodo, edad, genero)
                    VALUES (@email, @contraseña, @apodo, @edad, @genero); SELECT SCOPE_IDENTITY();";

                usuario.idUsuario = connection.QueryFirstOrDefault<int>(sql, usuario);
            }
        }


        public void CrearUsuarioEtiquetas(int id, List<int> IdsEtiquetas)
        {
            using (SqlConnection connection = new SqlConnection(_connectionString))
            {
                foreach (var idEtiqueta in IdsEtiquetas)
                {
                    var sql = @"
                            INSERT INTO UsuarioEtiquetas (idUsuario, idEtiqueta)
                            VALUES (@idUsuario, @idEtiqueta)";

                    connection.Execute(sql, new { idUsuario = id, idEtiqueta = idEtiqueta });
                }
            }
        }

        public void CrearReserva(Reserva reserva)
        {
            using (SqlConnection connection = new SqlConnection(_connectionString))
            {
                var sql = @"
                            INSERT INTO Reservas (IdSala, IdUsuario, FechaHoraInicio, FechaHoraFin, MontoTotal, EstadoReserva, ResenaComentario, PuntajeResena)
                            VALUES (@IdSala, @IdUsuario, @FechaHoraInicio, @FechaHoraFin, @MontoTotal, @EstadoReserva, @ResenaComentario, @PuntajeResena);";

                connection.Execute(sql, reserva);
            }
        }

        public List<ProyectoMusical> ObtenerProyectos()
        {
            List<ProyectoMusical> proyectos = new List<ProyectoMusical>();
            using (SqlConnection connection = new SqlConnection(_connectionString))
            {
                proyectos = connection.Query<ProyectoMusical>("SELECT * FROM ProyectosMusicales").ToList();
            }
            return proyectos;
        }

        public List<Match> ObtenerMatches()
        {
            List<Match> matches = new List<Match>();
            using (SqlConnection connection = new SqlConnection(_connectionString))
            {
                matches = connection.Query<Match>("SELECT * FROM Matches").ToList();
            }
            return matches;
        }

        public List<Etiqueta> DevolverEtiquetasPorIds(List<int> ids)
        {
            List<Etiqueta> etiquetas = new List<Etiqueta>();

            using (SqlConnection connection = new SqlConnection(_connectionString))
            {
                etiquetas = connection.Query<Etiqueta>("SELECT * FROM Etiquetas WHERE idEtiqueta IN @ids", new { ids }).ToList();
            }
            return etiquetas;
        }

        public List<Etiqueta> ObtenerEtiquetasPorUsuario(int idUsuario)
        {
            List<Etiqueta> etiquetas = new List<Etiqueta>();
            using (SqlConnection connection = new SqlConnection(_connectionString))
            {
                etiquetas = connection.Query<Etiqueta>(@"
                    SELECT e.*
                    FROM Etiquetas e
                    INNER JOIN UsuarioEtiquetas ue ON e.idEtiqueta = ue.idEtiqueta
                    WHERE ue.idUsuario = @IdUsuario
                    ORDER BY e.idEtiqueta", new { IdUsuario = idUsuario }).ToList();
            }
            return etiquetas;
        }

        public List<Etiqueta> MostrarEtiquetas()
        {
            List<Etiqueta> etiquetas = new List<Etiqueta>();

            using (SqlConnection connection = new SqlConnection(_connectionString))
            {
                etiquetas = connection.Query<Etiqueta>("SELECT * FROM Etiquetas").ToList();
            }
            return etiquetas;
        }

        public Usuario MostrarUsuario(int id)
        {
            Usuario user = new Usuario();

            string query = "SELECT * FROM Usuarios WHERE idUsuario = @Id";

            using (SqlConnection connection = new SqlConnection(_connectionString))
            {
                user = connection.QueryFirstOrDefault<Usuario>(query, new { Id = id }) ?? new Usuario();
            }

            return user;
        }

        public bool ExisteUsuario(int idUsuario)
        {
            bool existe = false;
            int count = 0;
            using (SqlConnection connection = new SqlConnection(_connectionString))
            {
                count = connection.QueryFirstOrDefault<int>(
                    "SELECT 1 FROM Usuarios WHERE idUsuario = @idUsuario",
                    new { idUsuario });
            }
            
            if (count > 0)
            {
                existe = true;
            }
            return existe;
        }

        public void AsegurarEtiquetaAleatoria(int idUsuario)
        {
            using (SqlConnection connection = new SqlConnection(_connectionString))
            {
                int cantidad = connection.QuerySingle<int>(
                    "SELECT COUNT(*) FROM UsuarioEtiquetas WHERE idUsuario = @idUsuario",
                    new { idUsuario });

                if (cantidad > 0)
                {
                    return;
                }

                var ids = connection.Query<int>("SELECT idEtiqueta FROM Etiquetas").ToList();
                if (!ids.Any())
                {
                    return;
                }

                int idEtiqueta = ids.OrderBy(_ => Guid.NewGuid()).First();

                connection.Execute(
                    "INSERT INTO UsuarioEtiquetas (idUsuario, idEtiqueta) VALUES (@idUsuario, @idEtiqueta)",
                    new { idUsuario, idEtiqueta });
            }
        }
        public bool DarLike(int idUsuarioSolicitante, int idUsuarioReceptor)
        {
            bool yaHabiaLikeReciproco = false;
            int existeLikeReciproco = 0;

            using (SqlConnection connection = new SqlConnection(_connectionString))
            {
                existeLikeReciproco = connection.QueryFirstOrDefault<int>(@"
                    SELECT COUNT(*)
                    FROM Matches
                    WHERE idUsuarioSolicitante = @idUsuarioReceptor
                      AND idUsuarioReceptor = @idUsuarioSolicitante",
                    new { idUsuarioSolicitante, idUsuarioReceptor });

                if (existeLikeReciproco > 0)
                {
                    yaHabiaLikeReciproco = true;

                    connection.Execute(@"
                        UPDATE Matches
                        SET estadoMatch = 'Match'
                        WHERE (idUsuarioSolicitante = @idUsuarioSolicitante AND idUsuarioReceptor = @idUsuarioReceptor)
                           OR (idUsuarioSolicitante = @idUsuarioReceptor AND idUsuarioReceptor = @idUsuarioSolicitante)",
                        new { idUsuarioSolicitante, idUsuarioReceptor });

                    return true;
                }

                var existeRelacion = connection.QueryFirstOrDefault<int>(@"
                    SELECT COUNT(*)
                    FROM Matches
                    WHERE idUsuarioSolicitante = @idUsuarioSolicitante
                      AND idUsuarioReceptor = @idUsuarioReceptor",
                    new { idUsuarioSolicitante, idUsuarioReceptor });

                if (existeRelacion == 0)
                {
                    connection.Execute(@"
                        INSERT INTO Matches (idUsuarioSolicitante, idUsuarioReceptor, fechaMatch, estadoMatch)
                        VALUES (@idUsuarioSolicitante, @idUsuarioReceptor, GETDATE(), 'Pendiente')",
                        new { idUsuarioSolicitante, idUsuarioReceptor });
                }
            }

            return yaHabiaLikeReciproco;
        }

        public int CrearChatSiNoExiste(int u1, int u2)
        {
            int existente = -1;
            using (SqlConnection connection = new SqlConnection(_connectionString))
            {
                    existente = connection.QueryFirstOrDefault<int>(@"
                    SELECT TOP 1 idChat
                    FROM Chats
                    WHERE (idUsuario1 = @u1 AND idUsuario2 = @u2)
                       OR (idUsuario1 = @u2 AND idUsuario2 = @u1)",
                    new { u1, u2 });

                if (existente > 0)
                {
                    return existente;
                }
                else
                {
                    existente = connection.QuerySingle<int>(@"
                    INSERT INTO Chats (idUsuario1, idUsuario2, fechaCreacion)
                    VALUES (@u1, @u2, GETDATE());
                    SELECT CAST(SCOPE_IDENTITY() AS INT);",
                    new { u1, u2 });   
                }
                 
            }
            return existente;
        }

        public List<Chat> ObtenerChatsUsuario(int idUsuario)
        {
            List<Chat> chats = new List<Chat>();
            using (SqlConnection connection = new SqlConnection(_connectionString))
            {
                string query = @"
                    SELECT
                        c.idChat,
                        CASE
                            WHEN c.idUsuario1 = @idUsuario THEN c.idUsuario2
                            ELSE c.idUsuario1
                        END AS idOtroUsuario,
                        u.apodo,
                        ISNULL(m.contenido, '') AS ultimoMensaje,
                        ISNULL(m.fechaEnvio, c.fechaCreacion) AS fechaUltimoMensaje,
                        0 AS mensajesNoLeidos
                    FROM Chats c
                    INNER JOIN Usuarios u
                        ON u.idUsuario = CASE
                            WHEN c.idUsuario1 = @idUsuario THEN c.idUsuario2
                            ELSE c.idUsuario1
                        END
                    LEFT JOIN (
                        SELECT idChat, contenido, fechaEnvio,
                               ROW_NUMBER() OVER (PARTITION BY idChat ORDER BY fechaEnvio DESC, idMensaje DESC) AS rn
                        FROM Mensajes
                    ) m ON m.idChat = c.idChat AND m.rn = 1
                    WHERE c.idUsuario1 = @idUsuario OR c.idUsuario2 = @idUsuario
                    ORDER BY fechaUltimoMensaje DESC, c.idChat DESC";

                chats = connection.Query<Chat>(query, new { idUsuario }).ToList();
            }
            return chats;
        }

        public List<(int idUsuarioEmisor, string contenido, DateTime fechaEnvio)> ObtenerMensajesChat(int idChat)
        {
            List<(int idUsuarioEmisor, string contenido, DateTime fechaEnvio)> mensajes = new List<(int, string, DateTime)>();
            using (SqlConnection connection = new SqlConnection(_connectionString))
            {
                mensajes = connection.Query<(int idUsuarioEmisor, string contenido, DateTime fechaEnvio)>(@"
                    SELECT idUsuarioEmisor, contenido, fechaEnvio
                    FROM Mensajes
                    WHERE idChat = @idChat
                    ORDER BY fechaEnvio ASC, idMensaje ASC",
                    new { idChat }).ToList();
            }
            return mensajes;
        }

        public void GuardarMensaje(int idChat, int idUsuarioEmisor, string contenido)
        {
            if (idChat <= 0 || idUsuarioEmisor <= 0 || string.IsNullOrWhiteSpace(contenido))
            {
                return;
            }

            using (SqlConnection connection = new SqlConnection(_connectionString))
            {
                connection.Execute(@"
                    INSERT INTO Mensajes (idChat, idUsuarioEmisor, contenido, fechaEnvio, leido)
                    VALUES (@idChat, @idUsuarioEmisor, @contenido, GETDATE(), 0)",
                    new { idChat, idUsuarioEmisor, contenido = contenido.Trim() });
            }
        }

        public int ObtenerMensajesNoLeidos(int idUsuario)
        {
            int count = 0;
            using (SqlConnection connection = new SqlConnection(_connectionString))
            {
                count += connection.QueryFirstOrDefault<int>(@"
                    SELECT COUNT(*)
                    FROM Mensajes m
                    INNER JOIN Chats c ON c.idChat = m.idChat
                    WHERE m.leido = 0
                      AND m.idUsuarioEmisor <> @idUsuario
                      AND (c.idUsuario1 = @idUsuario OR c.idUsuario2 = @idUsuario)",
                    new { idUsuario });
            }
            return count;
        }

        public void MarcarMensajesComoLeidos(int idChat, int idUsuario)
        {
            using (SqlConnection connection = new SqlConnection(_connectionString))
            {
                connection.Execute(@"
                    UPDATE Mensajes
                    SET leido = 1
                    WHERE idChat = @idChat
                      AND idUsuarioEmisor <> @idUsuario
                      AND leido = 0
                      AND EXISTS (
                          SELECT 1
                          FROM Chats
                          WHERE idChat = @idChat
                            AND (idUsuario1 = @idUsuario OR idUsuario2 = @idUsuario)
                      )",
                    new { idChat, idUsuario });
            }
        }
        public int ObtenerIdChatEntreUsuarios(int idUsuario1, int idUsuario2)
        {
            int idChat = -1;
            using (SqlConnection connection = new SqlConnection(_connectionString))
            {
                idChat = connection.QueryFirstOrDefault<int>(@"
                    SELECT TOP 1 idChat
                    FROM Chats
                    WHERE (idUsuario1 = @idUsuario1 AND idUsuario2 = @idUsuario2)
                       OR (idUsuario1 = @idUsuario2 AND idUsuario2 = @idUsuario1)",
                    new { idUsuario1, idUsuario2 });
            }
            return idChat;
        }

        public List<int> ObtenerIdsEtiquetasPorUsuario(int idUsuario)
        {
            List<int> idsEtiquetas = new List<int>();
            using (SqlConnection connection = new SqlConnection(_connectionString))
            {
                idsEtiquetas = connection.Query<int>(@"
                    SELECT idEtiqueta
                    FROM UsuarioEtiquetas
                    WHERE idUsuario = @idUsuario",
                    new { idUsuario }).ToList();
            }
            return idsEtiquetas;
        }

        public void ActualizarFotoPerfil(int idUsuario, byte[] fotoPerfil)
        {
            using (SqlConnection connection = new SqlConnection(_connectionString))
            {
                connection.Execute(
                    "UPDATE Usuarios SET fotoPerfil = @fotoPerfil WHERE idUsuario = @idUsuario",
                    new { idUsuario, fotoPerfil });
            }
        }

        public List<Usuario> ObtenerUsuariosParaMatch(int idUsuarioActual)
        {
            List<Usuario> usuarios = new List<Usuario>();
            using (SqlConnection connection = new SqlConnection(_connectionString))
            {
                usuarios = connection.Query<Usuario>(
                    @"SELECT idUsuario, apodo, edad, genero, idUbicacion,
                             instrumentoPrincipal, biografia, videoPrincipal, fechaNacimiento
                      FROM Usuarios
                      WHERE tipoUsuario = 'Músico' AND idUsuario != @idUsuario",
                    new { idUsuario = idUsuarioActual }).ToList();

                foreach (Usuario usuario in usuarios)
                {
                    usuario.etiquetas = ObtenerEtiquetasPorUsuario(usuario.idUsuario);
                }
            }
            return usuarios;
        }
    }
}
