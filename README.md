#🍕 APIzza

Aplicativo — Utilización de APIs

Aplicación de pizzería hecha con ASP.NET Core (C#, .NET 10), Entity Framework Core y MySQL. Incluye una API REST propia (JSON) protegida con JWT y una web con vistas Razor que usa la misma base de datos y la misma seguridad.

1. Descripción del proyecto
1.1 ¿Qué es APIzza?

APIzza permite que una pizzería gestione su menú y sus pedidos por internet:

Los visitantes pueden ver el menú y filtrar las pizzas por categoría.
Los clientes se registran, inician sesión y hacen pedidos.
El administrador agrega, modifica y elimina pizzas, y cambia el estado de los pedidos.
1.2 Objetivo

Demostrar la utilización de APIs: diseñar y publicar una API REST, protegerla con autenticación por token (JWT), controlar el acceso por roles y probarla desde un cliente HTTP.

1.3 Cómo se usan las APIs en el proyecto
Aspecto	Qué se hizo

API REST propia	Tres controladores en Controllers/Api/ (auth, pizzas, pedidos) que reciben y devuelven JSON.

Autenticación	Login que devuelve un JWT; los endpoints protegidos lo reciben en el header Authorization: Bearer <token>.

Autorización	Roles admin y cliente: la API responde 401 (sin token) o 403 (sin permiso).

DTOs	Las entidades de la base nunca se devuelven directamente: se usan clases de entrada y salida (Dtos/).

Códigos HTTP	200, 201, 204, 400, 401, 403, 404 y 409, cada uno con su significado.

Consumo / pruebas	Pruebas/api.http trae 15 requests listos para ejecutar con REST Client (VS Code) o herramientas como Postman.


La web MVC y la API comparten el mismo ApizzaDbContext, los mismos roles y el mismo JWT. En la web, el token se guarda en una cookie.

1.4 Tecnologías

Componente	Tecnología

Lenguaje	C#

Framework	ASP.NET Core MVC + API (.NET 10)

Acceso a datos	Entity Framework Core 10 (MySql.EntityFrameworkCore)

Base de datos	MySQL 8 o superior

Autenticación	JWT (Microsoft.AspNetCore.Authentication.JwtBearer)

Vistas	Razor, HTML y CSS

Pruebas de la API	REST Client (api.http)

1.5 Endpoints de la API

Método	Ruta	Acceso	Respuesta

POST	/api/auth/registro	Público	201 + token / 409 si el correo ya existe

POST	/api/auth/login	Público	200 + token / 401

GET	/api/auth/yo	Con token	200 (datos del token)

GET	/api/pizzas?categoria=	Público	200 (lista)

GET	/api/pizzas/{id}	Público	200 / 404

POST	/api/pizzas	Admin	201 / 400 / 403

PUT	/api/pizzas/{id}	Admin	204 / 400 / 404

DELETE	/api/pizzas/{id}	Admin	204 / 404 / 409 (la pizza ya fue pedida)

GET	/api/pedidos	Con token	Admin: todos · Cliente: solo los suyos

GET	/api/pedidos/{id}	Con token	200 / 403 (pedido ajeno) / 404

POST	/api/pedidos	Con token	201 / 400

PATCH	/api/pedidos/{id}/estado	Admin	200 / 400 / 404

1.6 Roles

Rol	Qué puede hacer

Visitante (sin sesión)	Ver el menú y el detalle de las pizzas, registrarse e iniciar sesión.

Cliente	Todo lo anterior, más hacer pedidos y consultarlos.

Administrador	Todo lo anterior, más agregar, modificar y eliminar pizzas y cambiar el estado de los pedidos.

2. Requerimientos
3. 
2.1 Requerimientos funcionales
   
ID	Requerimiento	Detalle

RF-01	Registro de clientes	Se registran con nombre, correo (único) y contraseña de al menos 8 caracteres, desde la web o la API. Siempre se crean con rol cliente.

RF-02	Inicio y cierre de sesión	En la web, el JWT se guarda en una cookie y se borra al cerrar sesión. En la API, el login devuelve el token.

RF-03	Consultar el menú	Listado público de pizzas, con filtro por categoría (clasica, especial, vegetariana).

RF-04	Ver el detalle de una pizza	Nombre, descripción, precio y categoría.

RF-05	Agregar pizzas	Solo el administrador, desde la web o la API.

RF-06	Modificar y eliminar pizzas	Solo el administrador, desde la API. Una pizza que ya fue pedida no se puede eliminar (409).

RF-07	Realizar un pedido	Un usuario con sesión elige pizzas y cantidades e indica teléfono y dirección de entrega.

RF-08	Calcular el total del pedido	El servidor lee los precios de la base de datos (nunca del cliente) y guarda el precio unitario de cada línea.

RF-09	Consultar pedidos	Listado y detalle de pedidos. En la API, el cliente ve solo los suyos y el administrador ve todos.

RF-10	Cambiar el estado de un pedido	Solo el administrador: pendiente, cancelado o entregado.

RF-11	Control de acceso por roles	Las acciones de administración exigen rol admin. La API responde 401/403 y la web redirige al login o a "Acceso denegado".

RF-12	Verificar el token	GET /api/auth/yo devuelve los datos que viajan dentro del JWT.

RF-13	Inicialización automática	Al arrancar, la aplicación crea la base y las tablas si no existen, carga 5 pizzas de ejemplo y crea la cuenta del 
administrador.

2.2 Requerimientos no funcionales

ID	Categoría	Requerimiento

RNF-01	Seguridad	El JWT se firma con HMAC-SHA256, se valida emisor, audiencia, vencimiento y firma, y vence a las 2 horas.

RNF-02	Seguridad	Las contraseñas se guardan hasheadas con PasswordHasher de ASP.NET Core Identity, nunca en texto plano.

RNF-03	Seguridad	La cookie de sesión es HttpOnly, SameSite=Lax y Secure cuando hay HTTPS. Los formularios POST llevan token anti-CSRF.

RNF-04	Seguridad	Todas las entradas se validan (Data Annotations). La API no expone las entidades ni el hash de contraseña (usa DTOs).

RNF-05	Seguridad	El login responde con un mensaje genérico para no revelar si un correo está registrado.

RNF-06	Rendimiento	Las consultas y los guardados usan async/await con EF Core, para no bloquear el servidor mientras se espera a MySQL.

RNF-07	Integridad de datos	Claves foráneas, índice único de correo y restricción de cantidad mayor a 0. El pedido y sus líneas se guardan en una sola operación 
(todo o nada).

RNF-08	Mantenibilidad	Arquitectura MVC por capas (Models, Data, Services, Dtos, ViewModels, Controllers, Views) e inyección de dependencias.

RNF-09	Interoperabilidad	API REST con JSON, verbos HTTP estándar y códigos de estado con sentido.

RNF-10	Portabilidad	Corre con .NET 10 y MySQL 8 o superior, sin XAMPP ni Docker.

RNF-11	Usabilidad	Interfaz en español, diseño adaptable a distintos tamaños de pantalla y mensajes claros de error y confirmación.

RNF-12	Documentación y pruebas	Incluye diagrama entidad-relación, scripts SQL y Pruebas/api.http con requests de ejemplo.

5. Repositorio del proyecto
   
🔗 Repositorio: https://github.com/<usuario>/APIzza (reemplazar por el enlace real)

bash
git clone https://github.com/<usuario>/APIzza.git

3.1 Estructura

text

APIzza/
├── APIzza.sln
├── database/
│   ├── schema.sql                 # crea la base y las tablas
│   ├── inserts.sql                # datos de prueba
│   └── DER/                       # diagrama entidad-relación
└── APIzza.Web/
    ├── Program.cs                 # servicios, autenticación JWT y pipeline
    ├── appsettings.json           # conexión MySQL, claves JWT y cuenta admin
    ├── Models/                    # entidades (Pizza, Cliente, Pedido, ItemPedido)
    ├── Data/                      # ApizzaDbContext + SeedData
    ├── Services/                  # TokenServicio (crea el JWT)
    ├── Dtos/                      # JSON de entrada y salida de la API
    ├── ViewModels/                # datos de los formularios web
    ├── Controllers/               # controladores MVC (Home, Pizzas, Pedidos, Cuenta)
    │   └── Api/                   # controladores de la API REST
    ├── Views/                     # vistas Razor
    ├── Pruebas/api.http           # requests de prueba de la API
    └── wwwroot/                   # CSS e imágenes
    
3.2 Cómo ejecutarlo

Requisitos: .NET 10 SDK y MySQL 8 o superior con el servicio iniciado.


Revisar la cadena de conexión en APIzza.Web/appsettings.json (ConnectionStrings:ApizzaDb) y ajustar usuario y contraseña de MySQL.

(Opcional) Ejecutar database/schema.sql y database/inserts.sql. Si no se hace, la aplicación crea la base y carga los datos iniciales al arrancar.

Desde la carpeta APIzza.Web:

bash

dotnet restore

dotnet run


La aplicación queda en http://localhost:5000.

3.3 Cómo probar la API

Abrir APIzza.Web/Pruebas/api.http en VS Code con la extensión REST Client.

Ejecutar primero el request de login y luego los demás. El token se reutiliza automáticamente.

Cuenta de administrador de prueba (se puede cambiar en appsettings.json, sección Admin):

Correo	Contraseña

admin@apizza.local	Admin1234!
