# Roadmap del Proyecto

## Fase 0 — Fundaciones
- [x] feature_001_estructura_solucion — esqueleto del monolito modular, contratos y arranque de Blazor
- [ ] Infraestructura de pruebas (xUnit + Testcontainers) y CI básico

## Fase 1 — MVP (Catálogo + Carrito + Checkout)
- [x] feature_002_modulo_catalogo — productos, categorías, listado y detalle
- [x] feature_003_modulo_carrito — carrito persistente por sesión/usuario
- [x] feature_004_checkout_y_pedidos — checkout con datos de envío y creación de pedido
- [x] feature_005_pagos_paypal — integración PayPal Checkout Orders (sandbox)

## Fase 2 — Iteración
- [x] feature_006_panel_administracion — gestión de productos y categorías (Identity)
- [x] feature_007_usuarios_y_historial — registro/login e historial de pedidos
- [x] feature_008_notificaciones — emails de confirmación de pedido
- [x] feature_009_imagenes_cloudinary — subida/gestión de imágenes en Cloudinary (requiere feature_006)

## Fase 3 — Producción
- [ ] Contenedores Docker y despliegue
- [ ] PayPal en modo live
- [ ] Observabilidad (logs estructurados, health checks)

## Fase 4 — Deuda técnica y UI
- [ ] feature_010_migracion_tailwind — reemplazo de Bootstrap por Tailwind v4 + DaisyUI (plan documentado, sin implementar)

## Estado de features
| Feature | Estado | Notas |
|---|---|---|
| feature_001_estructura_solucion | Completada | Solución, módulos, contratos, DI, EF base y Blazor funcionando |
| feature_002_modulo_catalogo | Completada | Catálogo, filtros, paginación, detalle, seed, migración y pruebas |
| feature_003_modulo_carrito | Completada | Cookie HttpOnly, persistencia, snapshot de precios, validación de stock, UI, `IDbContextFactory` y token persistido al circuito |
| feature_004_checkout_y_pedidos | Completada | Checkout validado; pedido PED secuencial, protegido por cookie; stock/carrito/pedido en transacción compartida |
| feature_005_pagos_paypal | Completada | Sandbox E2E validado (PED-0003, US$2.26 @ 26.50); tasa congelada por pedido; rechazo permite reintentar |
| feature_006_panel_administracion | Completada | Identity (`identity`), rol `Administrador`, login/logout, CRUD de categorías y productos validado E2E y con pruebas |
| feature_007_usuarios_y_historial | Completada | Registro/login, asociación de pedidos a Identity e historial protegido |
| feature_008_notificaciones | Completada | Módulo Notifications con MailKit (SMTP), envío en segundo plano, correo en el checkout y verificación E2E con Mailpit |
| feature_009_imagenes_cloudinary | Completada | Subida y reemplazo validados E2E con Cloudinary real; credenciales corregidas en user-secrets |
| feature_010_migracion_tailwind | Propuesta | Plan completo en `features/feature_010_migracion_tailwind.md`; Bootstrap sigue vigente hasta aprobar la Fase A |
