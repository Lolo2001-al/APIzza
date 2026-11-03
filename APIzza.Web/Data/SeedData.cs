using System.Data;
using APIzza.Web.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace APIzza.Web.Data;

/// <summary>
/// Garantiza que la base exista, que Clientes tenga la columna Rol, que haya pizzas de ejemplo
/// y que exista la cuenta de administrador (datos en appsettings.json, sección "Admin").
/// </summary>
public static class SeedData
{
    public static void Inicializar(ApizzaDbContext contexto, IConfiguration configuracion)
    {
        contexto.Database.EnsureCreated();
        AsegurarColumnaRol(contexto);
        AgregarPizzasDeEjemplo(contexto);
        AsegurarAdmin(contexto, configuracion);
    }

    // EnsureCreated no modifica tablas que ya existen: si la base se creó antes de que existieran
    // los roles, agregamos la columna Rol una sola vez (los clientes actuales quedan como 'cliente').
    private static void AsegurarColumnaRol(ApizzaDbContext contexto)
    {
        var conexion = contexto.Database.GetDbConnection();
        bool estabaAbierta = conexion.State == ConnectionState.Open;
        if (!estabaAbierta) conexion.Open();

        try
        {
            using var consulta = conexion.CreateCommand();
            consulta.CommandText =
                "SELECT COUNT(*) FROM information_schema.COLUMNS " +
                "WHERE TABLE_SCHEMA = DATABASE() AND LOWER(TABLE_NAME) = 'clientes' AND LOWER(COLUMN_NAME) = 'rol'";
            if (Convert.ToInt32(consulta.ExecuteScalar()) > 0) return;

            using var alterar = conexion.CreateCommand();
            alterar.CommandText = "ALTER TABLE Clientes ADD COLUMN Rol VARCHAR(20) NOT NULL DEFAULT 'cliente'";
            alterar.ExecuteNonQuery();
        }
        finally
        {
            if (!estabaAbierta) conexion.Close();
        }
    }

    private static void AgregarPizzasDeEjemplo(ApizzaDbContext contexto)
    {
        if (contexto.Pizzas.Any())
        {
            return;
        }

        contexto.Pizzas.AddRange(
            new Pizza { Nombre = "Muzzarella", Descripcion = "La clásica de siempre: salsa de tomate y muzzarella extra", Precio = 6500, Categoria = "clasica" },
            new Pizza { Nombre = "Napolitana", Descripcion = "Muzzarella, tomate en rodajas, ajo y aceite de oliva", Precio = 7200, Categoria = "clasica" },
            new Pizza { Nombre = "Fugazzeta", Descripcion = "Doble muzzarella y cebolla a la parrilla", Precio = 7500, Categoria = "especial" },
            new Pizza { Nombre = "Cuatro Quesos", Descripcion = "Muzzarella, provolone, roquefort y parmesano", Precio = 8300, Categoria = "especial" },
            new Pizza { Nombre = "Vegetariana", Descripcion = "Muzzarella, morrón, cebolla, aceitunas y choclo", Precio = 7800, Categoria = "vegetariana" });

        contexto.SaveChanges();
    }

    private static void AsegurarAdmin(ApizzaDbContext contexto, IConfiguration configuracion)
    {
        string email = (configuracion["Admin:Email"] ?? "admin@apizza.local").Trim().ToLowerInvariant();
        var admin = contexto.Clientes.FirstOrDefault(c => c.Email == email);

        if (admin == null)
        {
            string contrasena = configuracion["Admin:Contrasena"]
                ?? throw new InvalidOperationException("Falta configurar Admin:Contrasena en appsettings.json.");

            admin = new Cliente
            {
                Nombre = configuracion["Admin:Nombre"] ?? "Administrador",
                Email = email,
                Direccion = "",
                Rol = Roles.Admin
            };
            admin.PasswordHash = new PasswordHasher<Cliente>().HashPassword(admin, contrasena);
            contexto.Clientes.Add(admin);
        }
        else if (admin.Rol != Roles.Admin)
        {
            admin.Rol = Roles.Admin;   // la cuenta ya existía con ese correo: la dejamos como admin
        }
        else
        {
            return;   // ya está todo listo
        }

        contexto.SaveChanges();
    }
}
