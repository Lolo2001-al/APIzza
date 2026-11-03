namespace APIzza.Web.Models;

/// <summary>Cliente que hizo uno o mas pedidos.</summary>
public class Cliente
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? PasswordHash { get; set; }
    public string? Telefono { get; set; }
    public string Direccion { get; set; } = string.Empty;

    /// <summary>admin o cliente. Solo el admin puede agregar pizzas.</summary>
    public string Rol { get; set; } = Roles.Cliente;

    public List<Pedido> Pedidos { get; set; } = new();
}
