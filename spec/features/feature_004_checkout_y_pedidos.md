# Feature: Checkout y Pedidos

## 1. Objetivo
Convertir el carrito en un pedido: formulario de datos de envío, revalidación de precios/stock, creación del pedido en estado PendienteDePago y vaciado del carrito al confirmar.

## 2. Especificaciones técnicas
- **Entidades (esquema `orders`):**
  - `Pedido`: Id, Numero (secuencia legible `PED-0001`), Estado (PendienteDePago | Pagado | Enviado | Entregado | Cancelado), DireccionEnvío (VO: Nombre, Línea1, Línea2?, Ciudad, CP, País, Teléfono), Total, FechaCreacion, PaypalOrderId?.
  - `LineaPedido`: Id, PedidoId, ProductoId, NombreProducto, PrecioUnitario, Cantidad.
- **Rutas/Archivos afectados:**
  - `src/Modules/Shop.Modules.Checkout/` (Application `CheckoutService`) y `src/Modules/Shop.Modules.Orders/` (Domain `Pedido`, Infrastructure `OrdersDbContext`).
  - UI: `Shop.Web/Components/Pages/Checkout.razor` (`/checkout`) y `PedidoConfirmado.razor` (`/pedido/{numero}`).
- **Lógica de negocio (CheckoutService.IniciarAsync / ConfirmarAsync):**
  1. **Iniciar:** lee el carrito vía `ICartReader`, revalida contra `IProductReader` que cada producto siga activo y con stock, recalcula el total con los **precios vigentes** y muestra el resumen al usuario con avisos si algo cambió.
  2. **Confirmar:** en esta feature se crea el pedido en `PendienteDePago` al enviar el formulario; la aprobación de PayPal se integra en feature_005. Persiste el snapshot de precios en `orders`, vacía el carrito, decrementa stock vía `IProductWriter` y publica `PedidoCreado` después del commit.
  - Todo ConfirmarAsync es transaccional: `Shop.Web` registra una fábrica de transacción SQL compartida (`ISharedDatabaseTransactionFactory` en `Shop.Contracts`) que abre una sola conexión y transacción. Los contratos `IOrderWriter`, `ICartWriter` e `IProductWriter` reciben esa conexión/transacción; cada módulo las usa sin referenciar implementaciones de otros módulos. Así se evita una transacción distribuida entre varios `DbContext`/conexiones y se garantiza rollback conjunto.
  - El pedido usa una secuencia SQL `orders.OrderNumberSequence` para asignar el número legible `PED-0001` sin colisiones concurrentes. Los huecos en la secuencia por rollback son aceptables.
  - Si durante la confirmación el stock ya no alcanza o el precio cambió desde la revisión, la escritura condicional de Catálogo falla y toda la transacción se revierte. Se pide al cliente volver a revisar el checkout.
  - El número secuencial del pedido no es un secreto. Como la tienda no exige cuenta en el MVP, `PedidoConfirmado` solo puede cargar el pedido cuando coincide también la cookie HttpOnly `shop_cart` usada al crearlo; conocer `/pedido/PED-0001` no debe revelar dirección ni otros datos personales.
- **Decisiones:** el estado se gestiona con enum + métodos de dominio `Pedido.MarcarPagado()`, `Pedido.Cancelar()` que validan transiciones.

## 3. Plan de implementación
1. Entidades de pedido, `OrdersDbContext` (esquema `orders`) y migración.
2. `CheckoutService` con Iniciar (revalidación) y Confirmar (transacción, pedido, vaciar carrito, stock).
3. Formulario de envío con validación (DataAnnotations + mensajes en español) y página de confirmación.
4. Contratos `IProductWriter` (decremento de stock) y `ICartReader` completados.
5. Pruebas: transiciones de estado de `Pedido`, revalidación de stock, transacción de Confirmar con Testcontainers.

## 4. Criterios de aceptación
- [x] Desde `/carrito` se llega a `/checkout`, se validan los datos de envío obligatorios en español.
- [x] Si un producto del carrito cambió de precio o no hay stock, el usuario ve el aviso y no puede confirmar.
- [x] Al confirmar se crea el pedido `PendienteDePago` con número `PED-0001`, líneas con snapshot, y el carrito queda vacío.
- [x] El stock del catálogo se decrementa según las cantidades compradas.
- [x] Estados de pedido solo avanzan por transiciones válidas (cancelado no puede pasar a enviado).

## 5. Fuera de alcance
- Pantalla de pago real (feature_005), emails (feature_008), selección de transportista o costes de envío, devoluciones.
