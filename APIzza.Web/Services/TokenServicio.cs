using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using APIzza.Web.Models;
using Microsoft.IdentityModel.Tokens;

namespace APIzza.Web.Services;

/// <summary>El JWT ya firmado y el momento en que vence.</summary>
public record TokenCreado(string Jwt, DateTime ExpiraEnUtc);

/// <summary>
/// Crea el JWT de un cliente. Lo usan los dos "frentes" del proyecto:
/// la web MVC (lo guarda en una cookie) y la API (lo devuelve en el JSON).
/// </summary>
public class TokenServicio
{
    private const int HorasDeVida = 2;
    private readonly IConfiguration _configuracion;

    public TokenServicio(IConfiguration configuracion)
    {
        _configuracion = configuracion;
    }

    public TokenCreado Crear(Cliente cliente)
    {
        string clave = _configuracion["Jwt:Key"]
            ?? throw new InvalidOperationException("Falta configurar Jwt:Key.");
        var seguridad = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(clave));
        var credenciales = new SigningCredentials(seguridad, SecurityAlgorithms.HmacSha256);

        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, cliente.Id.ToString()),
            new Claim(ClaimTypes.Name, cliente.Nombre),
            new Claim(ClaimTypes.Email, cliente.Email),
            new Claim(ClaimTypes.Role, cliente.Rol)
        };

        DateTime expira = DateTime.UtcNow.AddHours(HorasDeVida);
        var token = new JwtSecurityToken(
            issuer: _configuracion["Jwt:Issuer"],
            audience: _configuracion["Jwt:Audience"],
            claims: claims,
            expires: expira,
            signingCredentials: credenciales);

        return new TokenCreado(new JwtSecurityTokenHandler().WriteToken(token), expira);
    }
}
