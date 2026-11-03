namespace APIzza.Web.Models;

/// <summary>Estados que el admin puede asignar a un pedido.</summary>
public static class EstadosPedido
{
    public const string Pendiente = "pendiente";
    public const string Cancelado = "cancelado";
    public const string Entregado = "entregado";

    public static readonly string[] Todos = { Pendiente, Cancelado, Entregado };
}
