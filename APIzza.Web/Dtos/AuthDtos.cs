using System.ComponentModel.DataAnnotations;

namespace APIzza.Web.Dtos;

public class LoginDto
{
    [Required, EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required]
    public string Contrasena { get; set; } = string.Empty;
}

public class RegistroDto
{
    [Required, StringLength(120)]
    public string Nombre { get; set; } = string.Empty;

    [Required, EmailAddress, StringLength(160)]
    public string Email { get; set; } = string.Empty;

    [Required, MinLength(8)]
    public string Contrasena { get; set; } = string.Empty;
}

/// <summary>Respuesta de login/registro: el token que hay que mandar en cada request.</summary>
public record TokenDto(string Token, string Tipo, DateTime ExpiraEnUtc, int ClienteId, string Nombre, string Rol);
