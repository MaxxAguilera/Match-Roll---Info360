namespace MatchRollInfo360.Models
{
    public class Usuario
    {
        public int idUsuario { get; set; }
        public string apodo { get; set; } = string.Empty;
        public string contraseña { get; set; } = string.Empty;
        public string nombre { get; set; } = string.Empty;
        public string apellido { get; set; } = string.Empty;
        public string tipoUsuario { get; set; } = string.Empty;
        public int idUbicacion { get; set; }
        public string email { get; set; } = string.Empty;
        public string biografia { get; set; } = string.Empty;
        public string instrumentoPrincipal { get; set; } = string.Empty;
        public string nivelExperiencia { get; set; } = string.Empty;
        public string genero { get; set; } = string.Empty;
        public int edad { get; set; }
        public byte[]? fotoPerfil { get; set; }
        public Ubicacion ubicacion { get; set; } = new Ubicacion();
        public List<Etiqueta> etiquetas { get; set; } = new List<Etiqueta>(); 
        public string videoPrincipal { get; set; } = string.Empty;

        public Usuario()
        {
        }

        public Usuario(string email, string contraseña, string apodo, int edad, string genero, List<Etiqueta> etiquetas)
        {
            this.email = email;
            this.contraseña = contraseña;
            this.apodo = apodo;
            this.edad = edad;
            this.genero = genero;
            this.etiquetas = etiquetas;
        }
    }
}
