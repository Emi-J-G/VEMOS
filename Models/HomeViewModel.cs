namespace VEMOS.Models;

public class HomeViewModel
{
    public List<Restriccion> FiltrosActivos { get; set; } = new List<Restriccion>();
    public List<string> RestriccionesDisponibles { get; set; } = new List<string>();
    public List<Plato> PlatosFavoritos { get; set; } = new List<Plato>();
    public List<Restaurante> RestaurantesFavoritos { get; set; } = new List<Restaurante>();
    public bool HayFavoritos { get; set; }
    public string TituloFavoritos { get; set; } = "Sin favoritos";
}
