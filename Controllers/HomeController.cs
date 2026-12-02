using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using MatchRollInfo360.Models;

namespace MatchRollInfo360.Controllers;

public class HomeController : Controller
{
    private bool TieneCuenta()
    {
        BD bd = new BD();
        if (!int.TryParse(HttpContext.Session.GetString("id"), out int id) || id <= 0)
        {
            return false;
        }

        if (bd.ExisteUsuario(id))
        {
            return true;
        }

        HttpContext.Session.Clear();
        return false;
    }

    public IActionResult Index()
    {
        if (!TieneCuenta())
        {
            return RedirectToAction("IndexSinCuenta");
        }

        int id = int.Parse(HttpContext.Session.GetString("id") ?? "0");
        BD bd = new BD();
        Usuario user = bd.MostrarUsuario(id);
        ViewBag.user = user;

        if (user.fotoPerfil != null && user.fotoPerfil.Length > 0)
        {
            string? fotoPerfilUrl = Url.Action("FotoPerfil", "Home", new { id = user.idUsuario });
            if (!string.IsNullOrEmpty(fotoPerfilUrl))
            {
                ViewBag.fotoPerfilUrl = fotoPerfilUrl;
                HttpContext.Session.SetString("fotoPerfilUrl", fotoPerfilUrl);
            }
        }
        else
        {
            HttpContext.Session.Remove("fotoPerfilUrl");
        }

        return View();
    }

    public IActionResult IndexSinCuenta(){
        return View();
    }

    public IActionResult salas(){
        bool tieneCuenta = TieneCuenta();
        if (!tieneCuenta)
        {
            return RedirectToAction("IndexSinCuenta");
        }

        return View();
    }

    public IActionResult VistaIniciarSesion(){
        ViewBag.msj = "";
        ViewData["HideNav"] = true;
        return View("IniciarSesion");
    }

    [HttpPost]
    public IActionResult IniciarSesion(string email, string contraseña)
    {
        BD bd = new BD();
        HttpContext.Session.SetString("id", bd.BuscarSesion(email, contraseña));
        if (HttpContext.Session.GetString("id") == "-1"){
            ViewBag.msj = "No existe ese usuario :)";
            ViewData["HideNav"] = true;
            return View();
        }
        else{
            return RedirectToAction("Index");
        }
    }

    public IActionResult CerrarSesion(){
        HttpContext.Session.Clear();
        return RedirectToAction("IndexSinCuenta");
    }

    public IActionResult Registrarse(){
        BD bd = new BD();
        ViewBag.etiquetas = bd.MostrarEtiquetas();
        ViewBag.msj = null;
        ViewData["HideNav"] = true;
        return View();
    }

    public IActionResult VistaRegistrarseConMensaje(){
        BD bd = new BD();
        ViewBag.etiquetas = bd.MostrarEtiquetas();
        ViewBag.msj = "El nombre de usuario o el email ya están en uso, por favor elija otros.";
        ViewData["HideNav"] = true;
        return View("Registrarse");
    }

    [HttpPost]
    public IActionResult RegistrarDatosPrincipales(string email, string contraseña, string contraseñaConfirmacion, string apodo, int edad, string genero, List<int> IdsEtiquetas)
    {
        BD bd = new BD();

        if (string.IsNullOrWhiteSpace(genero))
        {
            ViewBag.etiquetas = bd.MostrarEtiquetas();
            ViewBag.msj = "Debes seleccionar un género para continuar.";
            ViewData["HideNav"] = true;
            return View("Registrarse");
        }

        genero = ObtenerGeneroValido(genero);

        if (edad < 1 || edad > 100){
            ViewBag.etiquetas = bd.MostrarEtiquetas();
            ViewBag.msj = "La edad debe estar entre 1 y 100 años.";
            ViewData["HideNav"] = true;
            return View("Registrarse");
        }

        if (contraseña != contraseñaConfirmacion){
            ViewBag.etiquetas = bd.MostrarEtiquetas();
            ViewBag.msj = "Las contraseñas no coinciden.";
            ViewData["HideNav"] = true;
            return View("Registrarse");
        }
    
        if (bd.ValidarNombreUsuario(apodo) && bd.ValidarEmail(email)){
            List<Etiqueta> etiquetas = bd.DevolverEtiquetasPorIds(IdsEtiquetas);
            Usuario user = new Usuario(email, contraseña, apodo, edad, genero, etiquetas);
            bd.CrearUsuarioNoCompleto(user);
            HttpContext.Session.SetString("id", user.idUsuario.ToString());
            bd.CrearUsuarioEtiquetas(user.idUsuario, IdsEtiquetas);
            return RedirectToAction("Index");
        }
        return RedirectToAction("VistaRegistrarseConMensaje");
    }

    private static string ObtenerGeneroValido(string genero)
    {
        if (string.IsNullOrWhiteSpace(genero))
            return "Prefiero no decirlo";

        string valor = genero.Trim();
        return valor switch
        {
            "1" => "Masculino",
            "2" => "Femenino",
            "3" => "No binario",
            "Masculino" => "Masculino",
            "Femenino" => "Femenino",
            "No binario" => "No binario",
            "Prefiero no decirlo" => "Prefiero no decirlo",
            _ => valor
        };
    }
    
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult RegistrarDatosCompleto(Usuario usuario, List<int> IdsEtiquetas, IFormFile? fotoPerfil)
    {
        bool tieneCuenta = TieneCuenta();
        if (!tieneCuenta)
        {
            return RedirectToAction("IndexSinCuenta");
        }

        BD bd = new BD();

        if (string.IsNullOrWhiteSpace(usuario.genero))
        {
            usuario.genero = bd.MostrarUsuario(usuario.idUsuario).genero;
        }
        else
        {
            usuario.genero = ObtenerGeneroValido(usuario.genero);
        }
        
        bool nombreValido = bd.ValidarCambiodeNombreUsuario(usuario.apodo);
        bool emailValido = bd.ValidarCambiodeEmail(usuario.email);

        if (nombreValido && emailValido)
        {
            if (usuario.edad < 1 || usuario.edad > 100)
            {
                ViewBag.etiquetas = bd.MostrarEtiquetas();
                ViewBag.msj = "La edad debe estar entre 1 y 100 años.";
                return RedirectToAction("VistaPerfil");
            }

            byte[]? fotoPerfilBytes = null;
            if (fotoPerfil != null && fotoPerfil.Length > 0)
            {
                string? mensajeErrorFoto = ValidarFotoPerfil(fotoPerfil);
                if (mensajeErrorFoto != null)
                {
                    TempData["FotoPerfilMensaje"] = mensajeErrorFoto;
                    return RedirectToAction("VistaPerfil");
                }

                using MemoryStream memoria = new MemoryStream();
                fotoPerfil.CopyTo(memoria);
                fotoPerfilBytes = memoria.ToArray();
            }

            bd.ActualizarUsuario(usuario);
            bd.ActualizarUsuarioEtiquetas(usuario.idUsuario, IdsEtiquetas);
            if (fotoPerfilBytes != null)
            {
                bd.ActualizarFotoPerfil(usuario.idUsuario, fotoPerfilBytes);
                string? fotoPerfilUrl = Url.Action("FotoPerfil", "Home", new { id = usuario.idUsuario });
                if (!string.IsNullOrEmpty(fotoPerfilUrl))
                {
                    HttpContext.Session.SetString("fotoPerfilUrl", fotoPerfilUrl);
                }
            }

            return RedirectToAction("Index");
        }
        else
        {
            ViewBag.etiquetas = bd.MostrarEtiquetas();
            ViewBag.msj = "Nombre y email ya están en uso, por favor elija otros.";
            return RedirectToAction("VistaPerfil");
        }
    }

    public IActionResult Privacy()
    {
        bool tieneCuenta = TieneCuenta();
        if (!tieneCuenta)
        {
            return RedirectToAction("IndexSinCuenta");
        }

        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }

    public IActionResult VistaMatch(){
        bool tieneCuenta = TieneCuenta();
        if (!tieneCuenta)
        {
            return RedirectToAction("IndexSinCuenta");
        }

        BD bd = new BD();
        int idUsuarioActual = int.Parse(HttpContext.Session.GetString("id"));
        List<Usuario> usuarios = bd.ObtenerUsuariosParaMatch(idUsuarioActual);

        ViewBag.usuarios = usuarios;
        ViewBag.idUsuarioActual = idUsuarioActual;

        return View("Match");
    }

    public IActionResult VistaSalas(){
        bool tieneCuenta = TieneCuenta();
        if (!tieneCuenta)
        {
            return RedirectToAction("IndexSinCuenta");
        }

        return View("Salas");
    }

    public IActionResult VistaPerfil(){
        bool tieneCuenta = TieneCuenta();
        if (!tieneCuenta)
        {
            return RedirectToAction("IndexSinCuenta");
        }

        int id = int.Parse(HttpContext.Session.GetString("id") ?? "0");
        BD bd = new BD();
        Usuario usuario = bd.MostrarUsuario(id);
        ViewBag.usuario = usuario;
        ViewBag.etiquetas = bd.MostrarEtiquetas();
        ViewBag.etiquetasUsuario = bd.ObtenerEtiquetasPorUsuario(id);
        List<int> idsEtiquetasUsuario = bd.ObtenerIdsEtiquetasPorUsuario(id);
        ViewBag.idsEtiquetasUsuario = idsEtiquetasUsuario;
        return View("Perfil");
    }
    [HttpPost]
    public IActionResult DarLike([FromBody] DarLikeRequest? request)
    {
        string? idSesion = HttpContext.Session.GetString("id");

        if (!int.TryParse(idSesion, out int idUsuarioSolicitante))
        {
            return Unauthorized();
        }

        int idUsuarioReceptor = request?.idUsuarioReceptor ?? 0;

        if (idUsuarioSolicitante == idUsuarioReceptor || idUsuarioReceptor <= 0)
        {
            return BadRequest();
        }

        BD bd = new BD();
        bool hayMatch = bd.DarLike(idUsuarioSolicitante, idUsuarioReceptor);
        int? idChat = null;

        if (hayMatch)
        {
            idChat = bd.CrearChatSiNoExiste(idUsuarioSolicitante, idUsuarioReceptor);
        }

        return Json(new { hayMatch, idChat });
    }

    [HttpPost]
    public IActionResult GuardarMensajeChat([FromBody] MensajeChatRequest request)
    {
        if (request == null || request.idChat <= 0 || request.idUsuarioEmisor <= 0 || string.IsNullOrWhiteSpace(request.contenido))
        {
            return BadRequest();
        }

        string? idSesion = HttpContext.Session.GetString("id");
        if (!int.TryParse(idSesion, out int idUsuarioActual) || idUsuarioActual != request.idUsuarioEmisor)
        {
            return Unauthorized();
        }

        BD bd = new BD();
        bd.GuardarMensaje(request.idChat, request.idUsuarioEmisor, request.contenido);

        var mensajes = bd.ObtenerMensajesChat(request.idChat);
        return Json(new { ok = true, mensajes });
    }

    [HttpGet]
    public IActionResult ObtenerMensajesChat(int idChat)
    {
        if (idChat <= 0)
        {
            return BadRequest();
        }

        bool tieneCuenta = TieneCuenta();
        if (!tieneCuenta)
        {
            return RedirectToAction("IndexSinCuenta");
        }

        BD bd = new BD();
        var mensajes = bd.ObtenerMensajesChat(idChat)
            .Select(m => new
            {
                idUsuarioEmisor = m.idUsuarioEmisor,
                contenido = m.contenido,
                fechaEnvio = m.fechaEnvio
            }).ToList();

        return Json(mensajes);
    }

    [HttpGet]
    public IActionResult ObtenerChatPorUsuarios(int idOtroUsuario)
    {
        if (idOtroUsuario <= 0)
        {
            return BadRequest();
        }

        string? idSesion = HttpContext.Session.GetString("id");
        if (!int.TryParse(idSesion, out int idUsuarioActual))
        {
            return Unauthorized();
        }

        BD bd = new BD();
        int? idChat = bd.ObtenerIdChatEntreUsuarios(idUsuarioActual, idOtroUsuario);
        if (!idChat.HasValue)
        {
            idChat = bd.CrearChatSiNoExiste(idUsuarioActual, idOtroUsuario);
        }

        return Json(new { idChat, idOtroUsuario });
    }

    [HttpGet]
    public IActionResult Chat(int? idChat = null, int? idOtroUsuario = null, string? apodo = null)
    {
        bool tieneCuenta = TieneCuenta();
        if (!tieneCuenta)
        {
            return RedirectToAction("IndexSinCuenta");
        }

        string? idSesion = HttpContext.Session.GetString("id");
        if (!int.TryParse(idSesion, out int idUsuario))
        {
            return RedirectToAction("IniciarSesion");
        }

        BD bd = new BD();
        var chats = bd.ObtenerChatsUsuario(idUsuario);

        ViewBag.chats = chats;
        ViewBag.idUsuarioActual = idUsuario;
        ViewBag.idChatSeleccionado = idChat;
        ViewBag.idOtroUsuario = idOtroUsuario;
        ViewBag.apodoSeleccionado = apodo;

        return View("Chat");
    }

    public IActionResult VistaChat(int? idChat = null, int? idOtroUsuario = null, string? apodo = null)
    {
        return RedirectToAction("Chat", new { idChat, idOtroUsuario, apodo });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SubirFotoPerfil(IFormFile? fotoPerfil)
    {
        if (!TieneCuenta())
        {
            return RedirectToAction("IndexSinCuenta");
        }

        if (fotoPerfil == null || fotoPerfil.Length == 0)
        {
            TempData["FotoPerfilMensaje"] = "Seleccioná una imagen.";
            return RedirectToAction("VistaPerfil");
        }

        string? mensajeErrorFoto = ValidarFotoPerfil(fotoPerfil);
        if (mensajeErrorFoto != null)
        {
            TempData["FotoPerfilMensaje"] = mensajeErrorFoto;
            return RedirectToAction("VistaPerfil");
        }

        using MemoryStream memoria = new MemoryStream();
        await fotoPerfil.CopyToAsync(memoria);

        int id = int.Parse(HttpContext.Session.GetString("id") ?? "0");
        BD bd = new BD();
        bd.ActualizarFotoPerfil(id, memoria.ToArray());

        string? fotoPerfilUrl = Url.Action("FotoPerfil", "Home", new { id });
        if (!string.IsNullOrEmpty(fotoPerfilUrl))
        {
            HttpContext.Session.SetString("fotoPerfilUrl", fotoPerfilUrl);
        }

        TempData["FotoPerfilMensaje"] = "Foto de perfil actualizada.";
        return RedirectToAction("VistaPerfil");
    }

    private static string? ValidarFotoPerfil(IFormFile fotoPerfil)
    {
        string[] tiposPermitidos = { "image/jpeg", "image/png", "image/webp", "image/gif" };
        if (!tiposPermitidos.Contains(fotoPerfil.ContentType))
        {
            return "Solo se permiten imágenes JPG, PNG, WEBP o GIF.";
        }

        if (fotoPerfil.Length > 5 * 1024 * 1024)
        {
            return "La imagen no puede superar los 5 MB.";
        }

        return null;
    }

    [HttpGet]
    public IActionResult FotoPerfil(int id)
    {
        if (id <= 0)
        {
            return NotFound();
        }

        Usuario usuario = new BD().MostrarUsuario(id);
        if (usuario.fotoPerfil == null || usuario.fotoPerfil.Length == 0)
        {
            return NotFound();
        }

        string tipoContenido = "application/octet-stream";
        byte[] datos = usuario.fotoPerfil;

        if (datos.Length >= 8 && datos[0] == 0x89 && datos[1] == 0x50 && datos[2] == 0x4E && datos[3] == 0x47)
            tipoContenido = "image/png";
        else if (datos.Length >= 3 && datos[0] == 0x47 && datos[1] == 0x49 && datos[2] == 0x46)
            tipoContenido = "image/gif";
        else if (datos.Length >= 12 && datos[0] == 0x52 && datos[1] == 0x49 && datos[2] == 0x46 && datos[3] == 0x46
            && datos[8] == 0x57 && datos[9] == 0x45 && datos[10] == 0x42 && datos[11] == 0x50)
            tipoContenido = "image/webp";
        else if (datos.Length >= 2 && datos[0] == 0xFF && datos[1] == 0xD8)
            tipoContenido = "image/jpeg";

        return File(datos, tipoContenido);
    }



    public class DarLikeRequest
    {
        public int idUsuarioReceptor { get; set; }
    }

    public class MensajeChatRequest
    {
        public int idChat { get; set; }
        public int idUsuarioEmisor { get; set; }
        public string contenido { get; set; } = string.Empty;
    }

    public class MensajesLeidosRequest
    {
        public int idChat { get; set; }
    }

    [HttpGet]
    public IActionResult ObtenerMensajesNoLeidos()
    {
        if (!TieneCuenta()) return Unauthorized();

        int idUsuario = int.Parse(HttpContext.Session.GetString("id") ?? "0");
        int cantidad = new BD().ObtenerMensajesNoLeidos(idUsuario);
        return Json(new { cantidad });
    }

    [HttpPost]
    public IActionResult MarcarMensajesComoLeidos([FromBody] MensajesLeidosRequest request)
    {
        if (request == null || request.idChat <= 0) return BadRequest();
        if (!TieneCuenta()) return Unauthorized();

        int idUsuario = int.Parse(HttpContext.Session.GetString("id") ?? "0");
        BD bd = new BD();
        bd.MarcarMensajesComoLeidos(request.idChat, idUsuario);

        return Json(new
        {
            ok = true,
            cantidad = bd.ObtenerMensajesNoLeidos(idUsuario)
        });
    }
}
