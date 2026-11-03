using APIzza.Web.Data;
using APIzza.Web.Models;
using System.Security.Claims;
using APIzza.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace APIzza.Web.Controllers;

/// <summary>Crear y consultar pedidos.</summary>
public class PedidosController : Controller
{
    private readonly ApizzaDbContext _contexto;
    private readonly ILogger<PedidosController> _logger;
    private readonly IWebHostEnvironment _entorno;

    public PedidosController(ApizzaDbContext contexto, ILogger<PedidosController> logger, IWebHostEnvironment entorno)
    {
        _contexto = contexto;
        _logger = logger;
        _entorno = entorno;
    }

    // GET /Pedidos  -> lista de pedidos, del mas nuevo al mas viejo
    public async Task<IActionResult> Index()
    {
        List<Pedido> pedidos = await _contexto.Pedidos
            .Include(p => p.Cliente)
            .OrderByDescending(p => p.CreadoEn)
            .ToListAsync();

        return View(pedidos);
    }

    // GET /Pedidos/Detalles/5
    public async Task<IActionResult> Detalles(int id)
    {
        Pedido? pedido = await _contexto.Pedidos
            .Include(p => p.Cliente)
            .Include(p => p.Items)
                .ThenInclude(i => i.Pizza)
            .FirstOrDefaultAsync(p => p.Id == id);

        if (pedido == null)
        {
            return NotFound();
        }

        return View(pedido);
    }

    // GET /Pedidos/Crear  (o /Pedidos/Crear?pizzaId=2 para venir con una pizza elegida)
    // Hay que haber iniciado sesión: el nombre y el email salen de la cuenta.
    [Authorize]
    public async Task<IActionResult> Crear(int? pizzaId)
    {
        var pizzas = await _contexto.Pizzas.OrderBy(p => p.Id).ToListAsync();
        var clienteActual = await ObtenerClienteActualAsync();

        // Convertimos el Model (Pizza) en lineas del formulario (ViewModel)
        var modelo = new PedidoViewModel
        {
            Telefono = clienteActual?.Telefono,          // se rellenan con lo que ya guardó en su cuenta
            Direccion = clienteActual?.Direccion ?? string.Empty,
            Lineas = pizzas.Select(p => new LineaPedidoViewModel
            {
                PizzaId = p.Id,
                Nombre = p.Nombre,
                Descripcion = p.Descripcion,
                Precio = p.Precio,
                Cantidad = p.Id == pizzaId ? 1 : 0,
            }).ToList(),
        };

        return View(modelo);
    }

    // POST /Pedidos/Crear  -> el formulario llega ya convertido en un PedidoViewModel (model binding)
    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Crear(PedidoViewModel modelo)
    {
        var elegidas = modelo.Lineas.Where(l => l.Cantidad > 0).ToList();

        if (elegidas.Count == 0)
        {
            ModelState.AddModelError(string.Empty, "Elegí al menos una pizza.");
        }

        // Los precios se leen de la base, nunca de lo que mande el navegador
        var ids = elegidas.Select(l => l.PizzaId).Distinct().ToList();
        var pizzas = await _contexto.Pizzas.Where(p => ids.Contains(p.Id)).ToListAsync();

        if (pizzas.Count != ids.Count)
        {
            ModelState.AddModelError(string.Empty, "Alguna de las pizzas elegidas ya no existe.");
        }

        if (!ModelState.IsValid)
        {
            // Volvemos a mostrar el formulario con los datos cargados y los errores
            await CompletarLineasAsync(modelo);
            return View(modelo);
        }

        // Cliente: el de la sesión iniciada (su nombre y email ya los tenemos de la cuenta)
        var cliente = await ObtenerClienteActualAsync();
        if (cliente == null) return Challenge();

        cliente.Telefono = modelo.Telefono;
        cliente.Direccion = modelo.Direccion;

        // Paso 1: guardar teléfono y dirección en la cuenta (UPDATE en Clientes)
        try
        {
            await _contexto.SaveChangesAsync();
        }
        catch (DbUpdateException ex)
        {
            ModelState.AddModelError(string.Empty, MensajeDeError(ex, "tus datos de contacto"));
            await CompletarLineasAsync(modelo);
            return View(modelo);
        }

        // Paso 2: guardar el pedido y sus items (INSERT en Pedidos e ItemsPedido)
        var pedido = new Pedido { ClienteId = cliente.Id };

        foreach (var linea in elegidas)
        {
            var pizza = pizzas.First(p => p.Id == linea.PizzaId);
            pedido.Items.Add(new ItemPedido
            {
                PizzaId = pizza.Id,
                Cantidad = linea.Cantidad,
                PrecioUnitario = pizza.Precio,
            });
            pedido.Total += pizza.Precio * linea.Cantidad;
        }

        _contexto.Pedidos.Add(pedido);
        try
        {
            await _contexto.SaveChangesAsync();
        }
        catch (DbUpdateException ex)
        {
            ModelState.AddModelError(string.Empty, MensajeDeError(ex, "el pedido"));
            await CompletarLineasAsync(modelo);
            return View(modelo);
        }

        // TempData sobrevive a la redireccion (patron Post/Redirect/Get)
        TempData["Mensaje"] = $"¡Pedido #{pedido.Id} confirmado!";
        return RedirectToAction(nameof(Detalles), new { id = pedido.Id });
    }

    // POST /Pedidos/CambiarEstado  -> solo admin: pendiente, cancelado o entregado
    [Authorize(Roles = Roles.Admin)]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CambiarEstado(int id, string? estado)
    {
        if (estado is null || !EstadosPedido.Todos.Contains(estado))
        {
            TempData["Mensaje"] = "Ese estado no es válido.";
            return RedirectToAction(nameof(Index));
        }

        Pedido? pedido = await _contexto.Pedidos.FindAsync(id);
        if (pedido == null)
        {
            return NotFound();
        }

        pedido.Estado = estado;
        try
        {
            await _contexto.SaveChangesAsync();
        }
        catch (DbUpdateException ex)
        {
            TempData["Mensaje"] = MensajeDeError(ex, $"el estado del pedido #{pedido.Id}");
            return RedirectToAction(nameof(Index));
        }

        TempData["Mensaje"] = $"El pedido #{pedido.Id} ahora está {estado}.";
        return RedirectToAction(nameof(Index));
    }

    // Si MySQL rechaza un guardado: queda en el log y, en desarrollo, se muestra el motivo real en pantalla
    private string MensajeDeError(DbUpdateException ex, string queGuardaba)
    {
        _logger.LogError(ex, "No se pudo guardar {Que}", queGuardaba);
        return _entorno.IsDevelopment()
            ? $"No se pudo guardar {queGuardaba}. Motivo de MySQL: {ex.GetBaseException().Message}"
            : $"No pudimos guardar {queGuardaba}. Probá de nuevo en unos minutos.";
    }

    // Busca en la base al cliente que tiene la sesión iniciada (el id viaja en el JWT)
    private async Task<Cliente?> ObtenerClienteActualAsync()
    {
        string? idTexto = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return int.TryParse(idTexto, out int id) ? await _contexto.Clientes.FindAsync(id) : null;
    }

    // Vuelve a cargar nombre/precio de cada linea (solo se postean PizzaId y Cantidad)
    private async Task CompletarLineasAsync(PedidoViewModel modelo)
    {
        var pizzas = await _contexto.Pizzas.ToListAsync();

        foreach (var linea in modelo.Lineas)
        {
            var pizza = pizzas.FirstOrDefault(p => p.Id == linea.PizzaId);
            if (pizza == null) continue;

            linea.Nombre = pizza.Nombre;
            linea.Descripcion = pizza.Descripcion;
            linea.Precio = pizza.Precio;
        }
    }
}
