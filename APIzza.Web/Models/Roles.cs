namespace APIzza.Web.Models;

/// <summary>Nombres de los roles de la web. Se usan en [Authorize(Roles = ...)] y en las vistas.</summary>
public static class Roles
{
    public const string Admin = "admin";
    public const string Cliente = "cliente";
}
