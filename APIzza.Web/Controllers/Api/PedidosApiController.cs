using System.Security.Claims;
using APIzza.Web.Data;
using APIzza.Web.Dtos;
using APIzza.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace APIzza.Web.Controllers.Api;

/// <summary>
/// Pedidos por API. Hace falta el token en todos los endpoints:
/// el cliente ve solo SUS pedidos y el admin ve todos.
/// </summary>
[ApiController]
[Route("api/pedidos")]
[Authorize]
public class PedidosApiController : ControllerBase
{
    private readonly ApizzaDbContext _contexto;
    private readonly ILogger<PedidosApiController> _logger;

    public PedidosApiController(ApizzaDbContext contexto, ILogger<PedidosApiController> logger)
    {
        _contexto = contexto;
        _logger = logger;
    }

    // El id del cliente viaja adentro del JWT (claim NameIdentifier)
    private int? ClienteIdActual =>
        int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out int id) ? id : null;

    private IQueryable<Pedido> ConsultaCompleta() =>
        _contexto.Pedidos
            .Include(p => p.Cliente)
            .Include(p => p.Items)
                .ThenInclude(i => i.Pizza);

    // GET /api/pedidos  -> admin: todos | cliente: solo los suyos
    [HttpGet]
    public async Task<ActionResult<List<PedidoDto>>> Listar()
    {
        var consulta = ConsultaCompleta();

        if (!User.IsInRole(Roles.Admin))
        {
            if (ClienteIdActual is not int miId) return Unauthorized();
            consulta = consulta.Where(p => p.ClienteId == miId);
        }

        var pedidos = await consulta.OrderByDescending(p => p.CreadoEn).ToListAsync();
        return pedidos.Select(p => p.ADto()).ToList();
    }

    // GET /api/pedidos/5
    [HttpGet("{id:int}")]
    public async Task<ActionResult<PedidoDto>> Obtener(int id)
    {
        Pedido? pedido = await ConsultaCompleta().FirstOrDefaultAsync(p => p.Id == id);
        if (pedido == null) return NotFound();

        // Un cliente no puede espiar el pedido de otro
        if (!User.IsInRole(Roles.Admin) && pedido.ClienteId != ClienteIdActual)
        {
            return Forbid();
        }

        return pedido.ADto();
    }

    // POST /api/pedidos  -> crea el pedido del cliente que tiene el token
    [HttpPost]
    public async Task<ActionResult<PedidoDto>> Crear(PedidoCrearDto dto)
    {
        Cliente? cliente = ClienteIdActual is int miId ? await _contexto.Clientes.FindAsync(miId) : null;
        if (cliente == null) return Unauthorized();

        // Si mandan la misma pizza dos veces, juntamos las cantidades
        var lineas = dto.Items
            .GroupBy(i => i.PizzaId)
            .Select(g => new { PizzaId = g.Key, Cantidad = g.Sum(i => i.Cantidad) })
            .ToList();

        if (lineas.Any(l => l.Cantidad > 20))
        {
            ModelState.AddModelError(nameof(dto.Items), "Máximo 20 unidades por pizza.");
            return ValidationProblem(ModelState);
        }

        // Los precios se leen de la base, nunca de lo que mande el cliente de la API
        var ids = lineas.Select(l => l.PizzaId).ToList();
        var pizzas = await _contexto.Pizzas.Where(p => ids.Contains(p.Id)).ToListAsync();

        if (pizzas.Count != ids.Count)
        {
            ModelState.AddModelError(nameof(dto.Items), "Alguna de las pizzas elegidas no existe.");
            return ValidationProblem(ModelState);
        }

        // Datos de contacto: se guardan en la cuenta, igual que en la web
        cliente.Direccion = dto.Direccion.Trim();
        if (!string.IsNullOrWhiteSpace(dto.Telefono))
        {
            cliente.Telefono = dto.Telefono.Trim();
        }

        var pedido = new Pedido { ClienteId = cliente.Id, Cliente = cliente };
        foreach (var linea in lineas)
        {
            var pizza = pizzas.First(p => p.Id == linea.PizzaId);
            pedido.Items.Add(new ItemPedido
            {
                PizzaId = pizza.Id,
                Pizza = pizza,
                Cantidad = linea.Cantidad,
                PrecioUnitario = pizza.Precio
            });
            pedido.Total += pizza.Precio * linea.Cantidad;
        }

        _contexto.Pedidos.Add(pedido);
        try
        {
            // Un solo SaveChanges: se guarda todo junto (en una transacción) o no se guarda nada
            await _contexto.SaveChangesAsync();
        }
        catch (DbUpdateException ex)
        {
            _logger.LogError(ex, "No se pudo guardar el pedido por API");
            return Problem(title: "No pudimos guardar el pedido. Probá de nuevo.", statusCode: StatusCodes.Status500InternalServerError);
        }

        return CreatedAtAction(nameof(Obtener), new { id = pedido.Id }, pedido.ADto());
    }

    // PATCH /api/pedidos/5/estado  -> solo admin: pendiente, cancelado o entregado
    [Authorize(Roles = Roles.Admin)]
    [HttpPatch("{id:int}/estado")]
    public async Task<ActionResult<PedidoDto>> CambiarEstado(int id, CambiarEstadoDto dto)
    {
        string estado = dto.Estado.Trim().ToLowerInvariant();
        if (!EstadosPedido.Todos.Contains(estado))
        {
            ModelState.AddModelError(nameof(dto.Estado), $"Estados válidos: {string.Join(", ", EstadosPedido.Todos)}.");
            return ValidationProblem(ModelState);
        }

        Pedido? pedido = await ConsultaCompleta().FirstOrDefaultAsync(p => p.Id == id);
        if (pedido == null) return NotFound();

        pedido.Estado = estado;
        await _contexto.SaveChangesAsync();

        return pedido.ADto();
    }
}
