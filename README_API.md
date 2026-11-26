# API REST de APIzza

Se **agregó** una API REST (JSON) dentro del mismo proyecto `APIzza.Web`. No se sacó ni se cambió nada de lo que ya
había: la web MVC, las vistas, los modelos, `Data/`, los scripts de la carpeta `database/` y el DER siguen igual.
La API usa **la misma base de datos**, el mismo `ApizzaDbContext`, los mismos roles y el mismo JWT.

## Endpoints

| Método | Ruta | Acceso | Respuesta |
|---|---|---|---|
| POST | `/api/auth/registro` | público | 201 + token / 409 si el correo existe |
| POST | `/api/auth/login` | público | 200 + token / 401 |
| GET | `/api/auth/yo` | con token | 200 (datos del token) |
| GET | `/api/pizzas?categoria=` | público | 200 lista |
| GET | `/api/pizzas/{id}` | público | 200 / 404 |
| POST | `/api/pizzas` | **admin** | 201 / 400 / 403 |
| PUT | `/api/pizzas/{id}` | **admin** | 204 / 400 / 404 |
| DELETE | `/api/pizzas/{id}` | **admin** | 204 / 404 / 409 (ya fue pedida) |
| GET | `/api/pedidos` | con token | admin: todos · cliente: solo los suyos |
| GET | `/api/pedidos/{id}` | con token | 200 / 403 (pedido ajeno) / 404 |
| POST | `/api/pedidos` | con token | 201 / 400 |
| PATCH | `/api/pedidos/{id}/estado` | **admin** | 200 / 400 / 404 |

En los endpoints protegidos se manda el header `Authorization: Bearer <token>`.

## Archivos nuevos (en `APIzza.Web/`)
- `Controllers/Api/` → `AuthApiController`, `PizzasApiController`, `PedidosApiController`
- `Dtos/` → clases de entrada y salida del JSON (`AuthDtos`, `PizzaDtos`, `PedidoDtos`, `Mapeos`)
- `Services/TokenServicio.cs` → arma el JWT para la API
- `Models/CategoriasPizza.cs` → categorías válidas
- `Pruebas/api.http` → requests listos para probar

## Único archivo existente que se tocó: `Program.cs` (solo se agregó, no se sacó nada)
1. `using APIzza.Web.Services;`
2. `builder.Services.AddSingleton<TokenServicio>();`
3. Dentro de `OnChallenge` y `OnForbidden`: si la ruta empieza con `/api`, responde 401/403 en vez de
   redirigir a las páginas de login/acceso denegado (una API no puede devolver una página HTML).
   Para las rutas de la web, el comportamiento es exactamente el de antes.

`CuentaController.cs` y todo lo demás quedaron como estaban.

## Cómo probarla
1. `dotnet run` dentro de `APIzza.Web` (queda en `http://localhost:5000`).
2. Abrí `APIzza.Web/Pruebas/api.http` (VS Code con la extensión REST Client, o Visual Studio) y ejecutá los requests en orden.

## Decisiones de diseño (para la defensa)
- **Controladores aparte de los MVC**: heredan de `ControllerBase` (sin vistas) y llevan `[ApiController]`,
  que valida los DTOs solo y devuelve 400 automáticamente.
- **DTOs en vez de devolver las entidades**: `Cliente` tiene `PasswordHash` y `Pedidos`, y devolverlo
  filtraría el hash y generaría un ciclo Cliente → Pedido → Cliente al serializar.
- **El precio nunca lo manda el cliente**: se lee de la base, igual que en la web.
- **Un solo `SaveChanges` al crear el pedido**: se guarda todo junto o nada.
- **Códigos HTTP con sentido**: 201 al crear, 204 al modificar/borrar, 401 sin token, 403 sin permiso, 409 en conflictos.
