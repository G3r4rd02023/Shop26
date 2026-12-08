# Feature: Notificaciones por email

## 1. Objetivo

Enviar un email de confirmación al comprador cuando su pedido queda pagado, sin que un fallo del servidor de correo pueda afectar al pago ya confirmado.

## 2. Alcance

- Módulo `Shop.Modules.Notifications` con envío de email vía SMTP usando MailKit.
- Contrato `IEmailSender` en `Shop.Contracts`.
- Email de confirmación de pedido pagado, en español, con los datos del pedido.
- Envío en segundo plano mediante un `BackgroundService` con cola en memoria y reintentos.
- Configuración por `Email:*` vía user-secrets en desarrollo y variables de entorno en producción.
- En desarrollo, Mailhog local como servidor SMTP de pruebas (SMTP `127.0.0.1:1025`, interfaz web `http://127.0.0.1:8025`).
- Sin configuración de email, la aplicación arranca igual y el envío queda registrado como omitido.

## 3. Decisiones técnicas

- **SMTP genérico en lugar de una API de proveedor.** SMTP es un estándar y permite cambiar de proveedor (SendGrid, Amazon SES, Mailgun, Postmark) solo con configuración. La API REST de un proveedor concreto no aporta ventaja para un email de texto plano.
- **MailKit como cliente SMTP.** Es la biblioteca SMTP consolidada en .NET, con soporte de TLS, SPF/DKIM y reintentos.
- **El módulo no persiste datos.** Envía y registra; no necesita esquema de base de datos propio. No participa de las transacciones de checkout.
- **Contrato `IEmailSender` en `Shop.Contracts`.** El módulo Checkout publica `OrderPaid`; el módulo Notifications lo consume a través del bus de eventos en memoria ya existente (`IIntegrationEventBus`). Ningún módulo referencia la implementación de otro.
- **Envío asíncrono y tolerante a fallos.** El publicador encola el email y devuelve. El `BackgroundService` lo envía con reintentos. Si el envío falla definitivamente, se registra el error y el pedido permanece `Pagado`.
- **Destinatario.** El email se envía al correo del usuario de Identity cuando el pedido tiene `UserId`. Para pedidos anónimos se añade el campo de correo al formulario de envío y al snapshot de la dirección.
- **Plantilla en español** con número de pedido, fecha, estado, total en lempiras, líneas y dirección de envío.
- **Sin datos de pago sensibles.** El email no incluye identificadores de PayPal ni la referencia de captura.
- **La aplicación arranca sin configuración de email.** En ese caso el remitente no está definido y el envío se omite con aviso en el log.

## 4. Plan de implementación

1. Añadir `Correo` al value object `DireccionEnvio` y al formulario/contratos de checkout; migración del esquema `orders`.
2. Crear el módulo `Shop.Modules.Notifications` con `IEmailSender`, implementación MailKit, plantilla de confirmación y worker en segundo plano.
3. Registrar el módulo en `Shop.Web` y publicar el evento `OrderPaid` con los datos necesarios para el email.
4. Añadir el campo de correo al formulario de checkout y a la página de pedido.
5. Añadir pruebas: contrato de email, construcción del mensaje, encolado y omisión sin configuración.
6. Verificar build, pruebas y envío real contra Mailhog en desarrollo.

## 5. Criterios de aceptación

- [x] Un pedido pagado dispara el envío de un email de confirmación al comprador.
- [x] El email contiene número de pedido, fecha, estado, total en lempiras, líneas y dirección de envío.
- [x] El email se escribe en español.
- [x] El envío ocurre en segundo plano y no bloquea ni falla la confirmación del pago.
- [x] Un fallo del servidor SMTP no deja el pedido en un estado inconsistente y se reintenta.
- [x] Sin configuración de email, la aplicación arranca y el envío queda omitido con aviso.
- [x] Las credenciales no están en el repositorio.
- [x] Las migraciones se aplican correctamente y las pruebas pasan.

## 6. Fuera de alcance

- Emails de otros estados (enviado, entregado, cancelado).
- Confirmación de correo del usuario o recuperación de contraseña.
- Suscripciones a newsletters o emails de marketing.
- Adjuntos, plantillas HTML editables por el administrador o varios proveedores a la vez.

## 7. Verificación (2026-12-08)

- Módulo `Shop.Modules.Notifications` con MailKit 5.0.0 sobre SMTP genérico.
- Mailpit local instalado como servidor SMTP de pruebas (`127.0.0.1:1025`, UI `http://127.0.0.1:8025`).
- Email recibido y verificado en Mailpit: `Confirmación de tu pedido PED-0006`, remitente `tienda@shop.local`, destinatario `cliente.prueba@shop.local`, cuerpo en español con estado, líneas, total en lempiras y total en dólares.
- El log confirma el flujo asíncrono: `Pedido PED-0006 pagado: se encola el email de confirmación` y `Email enviado a cliente.prueba@shop.local`.
- Migración `20261208162215_AddOrderShippingEmail` aplicada (`orders.Pedidos.EnvioCorreo`).
- Pruebas: 44 unitarias y 1 de integración en verde.

## 8. Notas de implementación

- El bus de eventos en memoria es singleton; el manejador `OrderPaidEmailHandler` se registra como singleton para poder resolverse desde el proveedor raíz sin crear un ámbito por publicación.
- `POST /diagnostico/notificaciones/simular-pago` existe solo en `Development` y permite publicar un `OrderPaid` simulado para verificar el envío sin pasar por PayPal.
- El checkout pide el correo del comprador; si no se indica, el email se omite con aviso en el log y el pedido se mantiene intacto.
