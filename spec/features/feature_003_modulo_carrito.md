# Feature: Módulo Carrito

## 1. Objetivo
Carrito de compras persistente por visitante: añadir, actualizar cantidades, eliminar líneas y ver el total. Funciona sin autenticación (cookie de sesión) y es la entrada al checkout.

## 2. Especificaciones técnicas
- **Entidades (esquema `cart`):**
  - `Carrito`: Id (Guid), CarritoToken (string, índice único — valor en cookie), Lineas, FechaActualizacion, Expira (30 días).
  - `LineaCarrito`: Id, CarritoId, ProductoId, NombreProducto (snapshot), PrecioUnitario (snapshot), Cantidad (1–99).
- **Rutas/Archivos afectados:**
  - `src/Modules/Shop.Modules.Cart/` (Domain, Infrastructure `CartDbContext`, Application `CartService`).
  - Contrato: `ICartReader` en `Shop.Contracts` (leer el carrito del request actual).
  - UI: `Shop.Web/Components/Pages/Carrito.razor`; botón "Añadir al carrito" reutilizado en Tienda/Producto.
  - `CartTokenMiddleware` en Shop.Web: lee/crea la cookie `shop_cart` y expone el token vía un wrapper.
- **Decisiones de diseño:**
  - **Snapshot de precio y nombre en la línea:** si el catálogo cambia el precio, el carrito no se altera; el precio se revalida al pasar al checkout.
  - `CartService.AddAsync(token, productoId, cantidad)` consulta `IProductReader` (módulo Catálogo) para validar existencia, stock y precio actual.
  - `IIntegrationEventBus`: al añadir línea, publicar `ProductoReservado` (solo log en MVP; la reserva real de stock es del checkout).
  - **`IDbContextFactory` en lugar de `DbContext` scoped:** los componentes de Blazor (layout, menú y página) se inicializan en paralelo y compartir un `DbContext` scoped provoca `InvalidOperationException` ("A second operation was started..."). Cada operación del servicio crea y libera su propio contexto. Se aplicó también al módulo Catálogo (`CatalogoService`, `CategoryCache`, `ProductReader`).
  - **Token disponible en el circuito:** el token vive en una cookie HttpOnly, pero el circuito interactivo de Blazor no tiene `HttpContext`. `CartTokenAccessor` se registra con `RegisterPersistentService<CartTokenAccessor>(RenderMode.InteractiveServer)` y su propiedad `[PersistentState] Token` se serializa en el prerender y se restaura al arrancar el circuito.
  - **Contador de la cabecera:** `NavMenu` se marca con `@rendermode InteractiveServer` (el layout es estático) y un servicio scoped `CartState` notifica los cambios para refrescar el contador sin recargar.
  - **Alta explícita de líneas:** al añadir un producto nuevo a un carrito existente, la línea se registra con `db.CartLines.Add(...)`. Si solo se agrega a la colección del carrito, EF detecta la entidad con su clave Guid ya asignada y la marca como `Modified`, intentando un `UPDATE` de una fila inexistente (`DbUpdateConcurrencyException`). La prueba `Añadir_segunda_linea_persiste_ambas_lineas` cubre este caso.

## 3. Plan de implementación
1. Entidades, `CartDbContext` (esquema `cart`) y migración.
2. Middleware de cookie de carrito y `CartService` con las operaciones add/update/remove/clear.
3. Página Carrito con líneas, control de cantidad y totales; contador en la cabecera del layout.
4. Validación contra `IProductReader` al añadir (producto activo, stock suficiente).
5. Pruebas: unitarias de `CartService` (stock insuficiente, límite de cantidad, snapshot de precio) e integración del flujo con Testcontainers.

## 4. Criterios de aceptación
- [x] Un visitante sin sesión puede añadir productos y verlos en `/carrito` tras recargar (cookie funciona).
- [x] Actualizar cantidad recalcula totales; máximo 99 y mínimo 1; cantidad > stock se rechaza con mensaje.
- [x] El carrito guarda el precio capturado al añadir, no el vigente.
- [x] Eliminar línea y vaciar carrito funcionan.
- [x] El carrito vive en el esquema `cart` y expira a los 30 días.

## 5. Fuera de alcance
- Carrito compartido entre dispositivos por cuenta de usuario (requiere Identity, fase 2).
- Códigos de descuento, envío estimado.
