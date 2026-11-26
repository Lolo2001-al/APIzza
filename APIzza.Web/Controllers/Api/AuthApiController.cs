using System.Security.Claims;
using APIzza.Web.Data;
using APIzza.Web.Dtos;
using APIzza.Web.Models;
using APIzza.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace APIzza.Web.Controllers.Api;

/// <summary>Registro e inicio de sesión de la API: devuelven el JWT en el JSON.</summary>
[ApiController]
[Route("api/auth")]
public class AuthApiController : ControllerBase
{
    private readonly ApizzaDbContext _contexto;
    private readonly TokenServicio _tokens;
    private readonly PasswordHasher<Cliente> _hasher = new();

    public AuthApiController(ApizzaDbContext contexto, TokenServicio tokens)
    {
        _contexto = contexto;
        _tokens = tokens;
    }

    // POST /api/auth/registro
    [HttpPost("registro")]
    public async Task<ActionResult<TokenDto>> Registrar(RegistroDto dto)
    {
        string email = dto.Email.Trim().ToLowerInvariant();
        if (await _contexto.Clientes.AnyAsync(c => c.Email == email))
        {
            return Problem(title: "Ya existe una cuenta con ese correo.", statusCode: StatusCodes.Status409Conflict);
        }

        var cliente = new Cliente
        {
            Nombre = dto.Nombre.Trim(),
            Email = email,
            Direccion = "",
            Rol = Roles.Cliente   // igual que en la web: nadie se registra como admin
        };
        cliente.PasswordHash = _hasher.HashPassword(cliente, dto.Contrasena);

        _contexto.Clientes.Add(cliente);
        await _contexto.SaveChangesAsync();

        return StatusCode(StatusCodes.Status201Created, CrearRespuesta(cliente));
    }

    // POST /api/auth/login
    [HttpPost("login")]
    public async Task<ActionResult<TokenDto>> IniciarSesion(LoginDto dto)
    {
        string email = dto.Email.Trim().ToLowerInvariant();
        var cliente = await _contexto.Clientes.FirstOrDefaultAsync(c => c.Email == email);

        // Mensaje genérico a propósito: no revela si el correo existe
        if (cliente?.PasswordHash == null ||
            _hasher.VerifyHashedPassword(cliente, cliente.PasswordHash, dto.Contrasena) == PasswordVerificationResult.Failed)
        {
            return Problem(title: "El correo o la contraseña son incorrectos.", statusCode: StatusCodes.Status401Unauthorized);
        }

        return CrearRespuesta(cliente);
    }

    // GET /api/auth/yo  -> sirve para probar el token: devuelve lo que viaja adentro
    [Authorize]
    [HttpGet("yo")]
    public ActionResult<object> QuienSoy()
    {
        return new
        {
            Id = User.FindFirstValue(ClaimTypes.NameIdentifier),
            Nombre = User.FindFirstValue(ClaimTypes.Name),
            Email = User.FindFirstValue(ClaimTypes.Email),
            Rol = User.FindFirstValue(ClaimTypes.Role)
        };
    }

    private TokenDto CrearRespuesta(Cliente cliente)
    {
        var token = _tokens.Crear(cliente);
        return new TokenDto(token.Jwt, "Bearer", token.ExpiraEnUtc, cliente.Id, cliente.Nombre, cliente.Rol);
    }
}
