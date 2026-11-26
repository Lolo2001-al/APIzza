using System.ComponentModel.DataAnnotations;

namespace APIzza.Web.Dtos;

/// <summary>Cuerpo del POST /api/pedidos.</summary>
public class PedidoCrearDto
{
    [StringLength(40)]
    public string? Telefono { get; set; }

    [Required(ErrorMessage = "Ingresá la dirección de entrega.")]
    [StringLength(250)]
    public string Direccion { get; set; } = string.Empty;

    [Required, MinLength(1, ErrorMessage = "Elegí al menos una pizza.")]
    public List<ItemPedidoCrearDto> Items { get; set; } = new();
}

/// <summary>Una pizza y cuántas quiere. Del precio se ocupa el servidor.</summary>
public class ItemPedidoCrearDto
{
    [Range(1, int.MaxValue, ErrorMessage = "PizzaId inválido.")]
    public int PizzaId { get; set; }

    [Range(1, 20, ErrorMessage = "La cantidad va de 1 a 20.")]
    public int Cantidad { get; set; }
}

/// <summary>Cuerpo del PATCH /api/pedidos/{id}/estado.</summary>
public class CambiarEstadoDto
{
    [Required]
    public string Estado { get; set; } = string.Empty;
}

public record ItemPedidoDto(int PizzaId, string Pizza, int Cantidad, decimal PrecioUnitario, decimal Subtotal);

public record PedidoDto(
    int Id,
    int ClienteId,
    string Cliente,
    string Estado,
    decimal Total,
    DateTime CreadoEn,
    List<ItemPedidoDto> Items);
