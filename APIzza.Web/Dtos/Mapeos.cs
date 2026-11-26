using APIzza.Web.Models;

namespace APIzza.Web.Dtos;

/// <summary>Convierte las entidades (Models) en DTOs para devolver como JSON.</summary>
public static class Mapeos
{
    public static PizzaDto ADto(this Pizza pizza) =>
        new(pizza.Id, pizza.Nombre, pizza.Descripcion, pizza.Precio, pizza.Categoria);

    public static PedidoDto ADto(this Pedido pedido) =>
        new(
            pedido.Id,
            pedido.ClienteId,
            pedido.Cliente?.Nombre ?? string.Empty,
            pedido.Estado,
            pedido.Total,
            pedido.CreadoEn,
            pedido.Items
                .Select(i => new ItemPedidoDto(
                    i.PizzaId,
                    i.Pizza?.Nombre ?? string.Empty,
                    i.Cantidad,
                    i.PrecioUnitario,
                    i.PrecioUnitario * i.Cantidad))
                .ToList());
}
