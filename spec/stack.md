# Stack Tecnológico

## Lenguajes y frameworks
- **Lenguaje:** C# 14 / .NET 10 (LTS)
- **Backend:** ASP.NET Core 10 (Minimal APIs para contratos internos si se requieren)
- **Frontend:** Blazor Web App (render interactivo con Server) — UI de tienda y, en fase 2, panel de administración
- **ORM:** Entity Framework Core 10

## Arquitectura
- **Estilo:** Monolito Modular
  - Un único proyecto ejecutable (`src/Web/Shop.Web`) con Blazor.
  - Cada módulo de negocio es un proyecto de biblioteca de clases independiente: `Shop.Modules.Catalog`, `Shop.Modules.Cart`, `Shop.Modules.Checkout`, `Shop.Modules.Payments`, `Shop.Modules.Orders`.
  - Los módulos **no se referencian entre sí por implementación**: se comunican a través de interfaces de contratos (`Shop.Contracts`) y eventos en memoria.
  - Base de datos única (SQL Server) con **un esquema por módulo** (`catalog.`, `cart.`, `checkout.`, `orders.`).
  - **DbContext por operación:** los módulos registran `AddDbContextFactory<TContext>` y sus servicios crean el contexto con `CreateDbContextAsync`. Nunca se inyecta un `DbContext` scoped en componentes de Blazor (varios componentes se inicializan en paralelo y compartirían la misma instancia, provocando errores de concurrencia).
  - **Token de carrito en el circuito:** la cookie `shop_cart` se expone con un servicio `[PersistentState]` registrado con `RegisterPersistentService<T>(RenderMode.InteractiveServer)`; así el token del prerender se restaura al arrancar el circuito interactivo.

## UI y estilos
- **Framework CSS actual:** Bootstrap 5.3.3 (vendorizado en `wwwroot/lib/bootstrap`).
  - Se usa **solo el CSS**: `bootstrap.bundle.js` no se carga y ningún componente depende de JavaScript de Bootstrap (sin modales, dropdowns, collapse ni tooltips).
  - El tema visual propio "OneClick" vive en `wwwroot/app.css` mediante variables `--oc-*` y reescribe selectores de Bootstrap (`.btn-primary`, `.card`, `.alert`, `.table`, `.form-control`, etc.).
  - `wwwroot/js/oneclick-theme.js` alterna claro/oscuro escribiendo `data-theme` y `data-bs-theme` en `<html>`.
- **Decisión pendiente (feature_010):** evaluar el reemplazo de Bootstrap por **Tailwind CSS v4 + DaisyUI**. No se implementa hasta cerrar el plan y la validación visual de `feature_010_migracion_tailwind.md`. Hasta entonces, **Bootstrap sigue siendo el único framework CSS permitido**.

## Bases de datos y servicios
- **BD principal:** SQL Server 2022 (LocalDB para desarrollo)
- **Cache:** IMemoryCache (carrito de sesión); Redis solo si el perfilado lo exige
- **Pagos:** PayPal Checkout Orders API (Sandbox); la tienda muestra HNL y PayPal cobra USD usando tasa manual configurable y congelada por pedido
- **Identidad (fase 2):** ASP.NET Core Identity

## Pruebas
- **Unit:** xUnit + NSubstitute
- **Integración:** WebApplicationFactory + Testcontainers (SQL Server)

## Comandos de infraestructura
- **Arrancar:** `dotnet run --project src/Web/Shop.Web`
- **Testear:** `dotnet test`
- **Migraciones:** `dotnet ef migrations add <Nombre> --project src/Modules/Shop.Modules.<Modulo> --startup-project src/Web/Shop.Web`
- **Restaurar BD:** `dotnet ef database update --project src/Modules/Shop.Modules.<Modulo> --startup-project src/Web/Shop.Web`
- **Desplegar:** contenedor Docker (fase 3) o publish a IIS/Azure App Service

## Versiones exactas
| Herramienta | Versión |
|---|---|
| .NET SDK | 10.0.x |
| EF Core SqlServer | 10.0.15 |
| Microsoft.Extensions.DependencyInjection.Abstractions | 10.0.15 |
| Blazor | incluido en ASP.NET Core 10 |
| Bootstrap (CSS) | 5.3.3 (actual; ver feature_010 para el posible reemplazo) |
| Tailwind CSS | 4.x (propuesta en feature_010, no instalado) |
| DaisyUI | 5.x (propuesta en feature_010, no instalado) |
| PayPal Checkout SDK | 2.x (NuGet `PayPalCheckoutSdk`) |
| xUnit | 2.9+ |
| Testcontainers | 4.x |
