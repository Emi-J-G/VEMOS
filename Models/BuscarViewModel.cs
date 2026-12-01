namespace VEMOS.Models;

public class BuscarViewModel
{
    public List<Restaurante> Restaurantes { get; set; } = new List<Restaurante>();
    public string Query { get; set; } = string.Empty;
    public string Filtro { get; set; } = string.Empty;
    public string TituloResultados { get; set; } = "Lugares para descubrir";
}
