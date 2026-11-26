using System.ComponentModel.DataAnnotations;

namespace APIzza.Web.Dtos;

/// <summary>Lo que la API devuelve de una pizza.</summary>
public record PizzaDto(int Id, string Nombre, string? Descripcion, decimal Precio, string Categoria);

/// <summary>Lo que el cliente de la API manda para crear o reemplazar una pizza.</summary>
public class PizzaGuardarDto
{
    [Required(ErrorMessage = "Ingresá el nombre de la pizza.")]
    [StringLength(120)]
    public string Nombre { get; set; } = string.Empty;

    [StringLength(500)]
    public string? Descripcion { get; set; }

    [Range(0.01, 99999999.99, ErrorMessage = "Ingresá un precio válido.")]
    public decimal Precio { get; set; }

    [Required]
    public string Categoria { get; set; } = string.Empty;
}
