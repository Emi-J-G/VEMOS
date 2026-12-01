namespace VEMOS.Models;

public class MapaViewModel
{
    public List<MapaFiltroViewModel> Filtros { get; set; } = new List<MapaFiltroViewModel>();
    public string RestaurantesJson { get; set; } = "[]";
    public string RestriccionesUsuarioJson { get; set; } = "[]";
    public string RestriccionesTodosJson { get; set; } = "[]";
    public int CantidadRestriccionesActivas { get; set; }
}
