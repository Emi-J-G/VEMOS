namespace VEMOS.Models;

public class AmigosViewModel
{
    public List<UsuarioListaViewModel> Amigos { get; set; } = new List<UsuarioListaViewModel>();
    public List<UsuarioListaViewModel> ResultadosBusqueda { get; set; } = new List<UsuarioListaViewModel>();
    public string Busqueda { get; set; } = string.Empty;
    public string Mensaje { get; set; } = string.Empty;
}
