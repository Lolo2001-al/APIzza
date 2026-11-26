using APIzza.Web.Data;
using APIzza.Web.Dtos;
using APIzza.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace APIzza.Web.Controllers.Api;

/// <summary>Menú de pizzas. Leer es público; crear, modificar y borrar es solo del admin.</summary>
[ApiController]
[Route("api/pizzas")]
public class PizzasApiController : ControllerBase
{
    private readonly ApizzaDbContext _contexto;

    public PizzasApiController(ApizzaDbContext contexto)
    {
        _contexto = contexto;
    }

    // GET /api/pizzas?categoria=clasica
    [HttpGet]
    public async Task<ActionResult<List<PizzaDto>>> Listar([FromQuery] string? categoria)
    {
        var consulta = _contexto.Pizzas.AsQueryable();

        if (!string.IsNullOrWhiteSpace(categoria))
        {
            consulta = consulta.Where(p => p.Categoria == categoria);
        }

        var pizzas = await consulta.OrderBy(p => p.Id).ToListAsync();
        return pizzas.Select(p => p.ADto()).ToList();
    }

    // GET /api/pizzas/3
    [HttpGet("{id:int}")]
    public async Task<ActionResult<PizzaDto>> Obtener(int id)
    {
        Pizza? pizza = await _contexto.Pizzas.FindAsync(id);
        if (pizza == null) return NotFound();

        return pizza.ADto();
    }

    // POST /api/pizzas  -> solo admin. Devuelve 201 Created + la pizza creada
    [Authorize(Roles = Roles.Admin)]
    [HttpPost]
    public async Task<ActionResult<PizzaDto>> Crear(PizzaGuardarDto dto)
    {
        if (!CategoriasPizza.Todas.Contains(dto.Categoria))
        {
            ModelState.AddModelError(nameof(dto.Categoria), "Elegí una categoría válida: clasica, especial o vegetariana.");
            return ValidationProblem(ModelState);
        }

        var pizza = new Pizza
        {
            Nombre = dto.Nombre.Trim(),
            Descripcion = string.IsNullOrWhiteSpace(dto.Descripcion) ? null : dto.Descripcion.Trim(),
            Precio = dto.Precio,
            Categoria = dto.Categoria
        };

        _contexto.Pizzas.Add(pizza);
        await _contexto.SaveChangesAsync();

        // 201 + header Location: /api/pizzas/{id}
        return CreatedAtAction(nameof(Obtener), new { id = pizza.Id }, pizza.ADto());
    }

    // PUT /api/pizzas/3  -> solo admin. Reemplaza los datos de la pizza
    [Authorize(Roles = Roles.Admin)]
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Reemplazar(int id, PizzaGuardarDto dto)
    {
        if (!CategoriasPizza.Todas.Contains(dto.Categoria))
        {
            ModelState.AddModelError(nameof(dto.Categoria), "Elegí una categoría válida: clasica, especial o vegetariana.");
            return ValidationProblem(ModelState);
        }

        Pizza? pizza = await _contexto.Pizzas.FindAsync(id);
        if (pizza == null) return NotFound();

        pizza.Nombre = dto.Nombre.Trim();
        pizza.Descripcion = string.IsNullOrWhiteSpace(dto.Descripcion) ? null : dto.Descripcion.Trim();
        pizza.Precio = dto.Precio;
        pizza.Categoria = dto.Categoria;

        await _contexto.SaveChangesAsync();
        return NoContent();   // 204: se hizo, no hay nada para devolver
    }

    // DELETE /api/pizzas/3  -> solo admin
    [Authorize(Roles = Roles.Admin)]
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Eliminar(int id)
    {
        Pizza? pizza = await _contexto.Pizzas.FindAsync(id);
        if (pizza == null) return NotFound();

        _contexto.Pizzas.Remove(pizza);
        try
        {
            await _contexto.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            // ItemsPedido -> Pizzas está en Restrict: no se puede borrar una pizza que ya fue pedida
            return Problem(
                title: "No se puede eliminar una pizza que ya fue pedida.",
                statusCode: StatusCodes.Status409Conflict);
        }

        return NoContent();
    }
}
