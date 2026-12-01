namespace VEMOS.Models;

public class PerfilViewModel
{
    public Usuario Usuario { get; set; } = new();
    public string NombreCompleto { get; set; } = "Tu perfil";
    public string Inicial { get; set; } = "U";
    public List<Restriccion> Restricciones { get; set; } = new List<Restriccion>();
    public List<Usuario> Amigos { get; set; } = new List<Usuario>();
    public List<Restaurante> Favoritos { get; set; } = new List<Restaurante>();
    public string Mensaje { get; set; } = string.Empty;
}
