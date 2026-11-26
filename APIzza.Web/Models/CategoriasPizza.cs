namespace APIzza.Web.Models;

/// <summary>Categorías válidas del menú (mismas que usa la web MVC).</summary>
public static class CategoriasPizza
{
    public const string Clasica = "clasica";
    public const string Especial = "especial";
    public const string Vegetariana = "vegetariana";

    public static readonly string[] Todas = { Clasica, Especial, Vegetariana };
}
