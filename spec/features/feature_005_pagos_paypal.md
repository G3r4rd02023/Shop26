# Feature: Pagos con PayPal

## 1. Objetivo
Cobrar un pedido `PendienteDePago` con PayPal Checkout Orders API en USD, aprobarlo en la ventana de PayPal y capturar el pago para marcarlo como Pagado. Los precios de la tienda y del pedido se mantienen en lempiras (HNL).

## 2. Especificaciones técnicas
- **Módulo:** `src/Modules/Shop.Modules.Payments/` con `PayPalService` sobre NuGet `PayPalCheckoutSdk` (o llamada directa a REST `v2/checkout/orders` con HttpClient + autenticación OAuth2 client credentials).
- **Configuración:** `PayPal:ClientId`, `PayPal:ClientSecret`, `PayPal:Mode` (Sandbox|Live), `PayPal:Currency` (USD) y `Pricing:ExchangeRateHnlPerUsd` (lempiras por dólar) vía user-secrets en desarrollo y variables de entorno en producción; nunca guardar secretos ni una tasa financiera asumida en el repositorio.
- **Conversión:** `importeUsd = redondear(totalHnl / ExchangeRateHnlPerUsd, 2, AwayFromZero)`. Al preparar la orden de PayPal, guardar en el pedido la tasa aplicada y el importe USD; el pago y los reintentos usan ese snapshot aun si la configuración cambia. La tasa debe ser mayor que cero; sin tasa o credenciales no se habilita el pago, pero la aplicación sigue arrancando.
- **Flujo:**
  1. En `/pedido/{numero}`, el dueño del pedido se valida con la cookie HttpOnly del carrito (feature 004). Si está pendiente y aún no tiene orden PayPal, la UI solicita crearla.
  2. `CheckoutService` calcula/congela el monto USD y llama `Payments.CreateOrderAsync`; guarda `PaypalOrderId`, tasa e importe USD en el pedido. El botón **PayPal JS SDK** usa ese id.
  3. Usuario aprueba en el popup → `onApprove` solicita capturar esa orden a través de la aplicación.
  4. La captura se valida contra el pedido asociado, `COMPLETED`, moneda USD e importe USD congelado. Entonces `Pedido.MarcarPagado(captureId)` guarda la referencia de captura y se publica `PedidoPagado`.
  5. Si el instrumento se rechaza o falla la captura, el pedido sigue `PendienteDePago`, su stock continúa reservado y se muestra cómo reintentar desde la página del pedido. El carrito sigue vacío como resultado de feature 004.
- **Decisiones:**
  - El módulo Payments no conoce EF ni Pedidos: recibe/importa DTOs de `Shop.Contracts`; la orquestación la hace Checkout.
  - Verificación: la captura es la prueba de pago (no se confía en webhooks en el MVP).
  - El precio base, subtotal y total del pedido se conservan en HNL. PayPal cobra USD. La tasa y el monto USD usado en PayPal se guardan en el pedido para auditoría y para validar la captura.
  - El pedido usa su cookie de propietario para poder reintentar desde `/pedido/{numero}` sin recrear el carrito ni otro pedido.

## 3. Plan de implementación
1. Configurar DTOs públicos en `Shop.Contracts`; implementar cliente PayPal REST en el módulo Payments con OAuth2 y caché del token.
2. `CreateOrderAsync` / `CaptureOrderAsync` con respuesta tipada, errores en español y pruebas de HTTP simuladas.
3. Agregar al pedido el snapshot de tasa/importe USD y operaciones para asociar la orden PayPal y marcar el capture como pagado.
4. Botón PayPal JS SDK en `PedidoConfirmado.razor` para crear/reintentar y capturar pagos del pedido pendiente.
5. Pruebas: redondeo/tasa, asociación orden-pedido, captura COMPLETED/DECLINED, validación de moneda/importe y acceso a pedido mediante cookie.

## 4. Criterios de aceptación
- [x] Con credenciales Sandbox y tasa configurada, un pedido se paga de principio a fin en PayPal (popup → captura → pedido Pagado).
- [x] El pedido registra `PaypalOrderId`, referencia de captura, tasa aplicada e importe USD.
- [x] Un pago rechazado deja el pedido PendienteDePago, permite reintentar y no duplica pedido ni cambia el carrito ya vaciado.
- [x] Sin configuración PayPal/tasa, la aplicación arranca y el pago aparece deshabilitado con explicación.
- [x] No hay secretos ni una tasa financiera asumida en el repositorio (user-secrets/variables de entorno).
- [x] El módulo Payments no referencia a ningún otro módulo de negocio.
- [x] Con credenciales Sandbox y una tasa real configuradas, completar una compra PayPal de extremo a extremo.

## 6. Verificación E2E (2026-12-07)
- Pedido de prueba `PED-0003`: L59.90 → US$2.26 con tasa 26.50 HNL/USD.
- Orden PayPal `186802710F9898417` capturada (`COMPLETED`), captura `4B521097W0438241L`, pagador Sandbox.
- El pedido quedó `Pagado` con `PaypalOrderId`, tasa, importe USD y `ReferenciaPago` persistidos.

## 5. Fuera de alcance
- Reembolsos, pagos con tarjeta directo (Stripe), suscripciones.
- Webhooks como fuente de verdad (se añadirán en fase de producción para reconciliación).
