using System.Text;
using APIzza.Web.Data;
using APIzza.Web.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllersWithViews();

var connectionString = builder.Configuration.GetConnectionString("ApizzaDb")
    ?? throw new InvalidOperationException("No se encontró ConnectionStrings:ApizzaDb en appsettings.json.");
builder.Services.AddDbContext<ApizzaDbContext>(opciones => opciones.UseMySQL(connectionString));

// Crea los JWT: lo usan la web (cookie) y la API (JSON)
builder.Services.AddSingleton<TokenServicio>();

var jwtKey = builder.Configuration["Jwt:Key"]
    ?? throw new InvalidOperationException("Falta configurar Jwt:Key en appsettings.json.");
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(opciones =>
    {
        opciones.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidAudience = builder.Configuration["Jwt:Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
            ClockSkew = TimeSpan.FromSeconds(30)
        };
        opciones.Events = new JwtBearerEvents
        {
            OnMessageReceived = contexto =>
            {
                if (contexto.Request.Cookies.TryGetValue("APIzza.Auth", out var jwt))
                    contexto.Token = jwt;
                return Task.CompletedTask;
            },
            // Sin sesión iniciada -> lo mandamos a iniciar sesión y vuelve a la página que quería
            OnChallenge = contexto =>
            {
                contexto.HandleResponse();

                // La API no redirige a una página: responde 401 y listo
                if (contexto.Request.Path.StartsWithSegments("/api"))
                {
                    contexto.Response.StatusCode = StatusCodes.Status401Unauthorized;
                    return Task.CompletedTask;
                }

                string destino = Uri.EscapeDataString(contexto.Request.Path + contexto.Request.QueryString);
                contexto.Response.Redirect($"/Cuenta/IniciarSesion?returnUrl={destino}");
                return Task.CompletedTask;
            },
            // Con sesión pero sin el rol necesario (cliente en una página de admin)
            OnForbidden = contexto =>
            {
                // La API deja el 403 tal cual; la web redirige a la página de acceso denegado
                if (!contexto.Request.Path.StartsWithSegments("/api"))
                    contexto.Response.Redirect("/Cuenta/AccesoDenegado");
                return Task.CompletedTask;
            }
        };
    });
builder.Services.AddAuthorization();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var contexto = scope.ServiceProvider.GetRequiredService<ApizzaDbContext>();
    SeedData.Inicializar(contexto, app.Configuration);
}

app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
