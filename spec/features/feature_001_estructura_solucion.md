# Feature: Estructura de la solución (monolito modular)

## 1. Objetivo
Crear el esqueleto de la solución con los proyectos que definen los límites de cada módulo, el proyecto web Blazor que los compone, y la configuración base (DI, EF Core, cadena de conexión). Ningún módulo debe tener lógica de negocio aún.

## 2. Especificaciones técnicas
- **Estructura de la solución:**
  ```
  Shop.sln
  ├── src/
  │   ├── Web/Shop.Web/                      (Blazor Web App, punto de entrada único)
  │   ├── Contracts/Shop.Contracts/          (interfaces y DTOs públicos entre módulos)
  │   ├── BuildingBlocks/Shop.BuildingBlocks/ (Result, errores, bases comunes, Migrator)
  │   └── Modules/
  │       ├── Shop.Modules.Catalog/
  │       ├── Shop.Modules.Cart/
  │       ├── Shop.Modules.Checkout/
  │       ├── Shop.Modules.Payments/
  │       └── Shop.Modules.Orders/
  └── tests/
      ├── Shop.UnitTests/
      └── Shop.IntegrationTests/
  ```
- **Decisiones de diseño:**
  - Cada módulo expone una interfaz de registro: `public static class DependencyInjection { public static IServiceCollection AddCatalogModule(...) }` invocada solo desde `Shop.Web/Program.cs`.
  - Cada módulo usa `DbContext` propio apuntando a su **esquema** (`model.HasDefaultSchema("catalog")` etc.).
  - `Shop.Contracts` contiene SOLO interfaces (p. ej. `IProductReader`) y DTOs inmutables (records). Cero dependencia de EF.
  - `Shop.BuildingBlocks` contiene el tipo `Result<T>` para manejo de errores sin excepciones en el dominio.
  - Comunicación entre módulos en el MVP: llamadas directas a interfaces de `Shop.Contracts` resueltas por DI + eventos de integración en memoria (`IIntegrationEventBus` en BuildingBlocks, implementado sobre MediatR o delegados).
- **Nombres:** proyectos bajo prefijo `Shop.`; entidades en inglés, UI y comentarios en español.

## 3. Plan de implementación
1. Crear la solución y los 8 proyectos con `dotnet new` y referencias correctas (Web → todos los módulos; módulos → Contracts + BuildingBlocks; nada más).
2. Implementar `Result<T>` y `IIntegrationEventBus` en BuildingBlocks.
3. Configurar `Program.cs` de Shop.Web: Blazor, EF (cadena LocalDB en `appsettings.json`), registro de módulos con líneas comentadas que se activan feature por feature.
4. Crear página Blazor mínima `/` con mensaje de bienvenida para validar el arranque.
5. Añadir los proyectos de pruebas vacíos y `dotnet test` funcionando.

## 4. Criterios de aceptación
- [x] `dotnet build` compila sin errores y `dotnet run --project src/Web/Shop.Web` muestra la página de inicio.
- [x] Ningún proyecto de módulo referencia a otro proyecto de módulo (verificable con grep en los `.csproj`).
- [x] `Shop.Contracts` no tiene dependencias de EF ni de módulos.
- [x] `dotnet test` corre verde aunque no haya pruebas aún.

## 5. Fuera de alcance
- Lógica de negocio, entidades de dominio con datos, migraciones de BD.
- Autenticación, panel de administración, estilos finales de la tienda.
