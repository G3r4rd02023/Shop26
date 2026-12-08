# Product

<!-- impeccable:product-schema 1 -->

## Platform

web

## Users

Compradores de público mixto en Honduras: hogares, estudiantes y profesionales que buscan productos variados y quieren comprar desde móvil o desktop.

## Product Purpose

OneClick es un ecommerce modular que permite descubrir productos, añadirlos al carrito, completar un checkout en español, pagar con PayPal y consultar pedidos e historial de compra.

## Positioning

Compra simple y confiable: precios transparentes en lempiras, stock visible, checkout directo, pago PayPal y confirmación de pedido por email.

## Operating Context

La tienda se usa principalmente para compras rápidas y prácticas. Los compradores navegan por categorías, buscan productos, revisan disponibilidad, completan datos de envío y gestionan sus pedidos desde una cuenta.

## Capabilities and Constraints

- Catálogo con búsqueda, categorías, detalle de producto y paginación.
- Carrito persistente y checkout con revalidación de precio y stock.
- PayPal procesa pagos en USD; la tienda muestra HNL.
- Registro, login, cuenta e historial de pedidos.
- Panel administrativo separado para catálogo.
- Toda la UI debe estar en español.
- Debe funcionar en móvil, tablet y desktop.
- El rediseño debe conservar las funcionalidades existentes.

## Brand Commitments

- Nombre comercial: OneClick.
- Rediseño visual completo autorizado.
- Se requiere alternancia entre modo claro y oscuro.
- La nueva identidad debe comunicar claridad, rapidez, confianza y compra sin fricción.

## Evidence on Hand

- Catálogo y productos sembrados en la base de datos.
- Flujo PayPal Sandbox configurado en user-secrets.
- Emails de confirmación verificados con Mailpit.
- Componentes existentes en `src/Web/Shop.Web/Components`.
- No hay logotipo gráfico aprobado; el wordmark OneClick debe funcionar inicialmente como texto.

## Product Principles

- La acción principal siempre debe ser evidente.
- Mostrar precio, stock y estado sin ambigüedad.
- Reducir pasos y preservar el contexto durante la compra.
- La confianza se demuestra con estados, mensajes y detalles verificables.
- El diseño debe sentirse rápido y accesible antes que ornamental.

## Accessibility & Inclusion

La interfaz debe mantener navegación por teclado, focus visible, contraste suficiente en ambos temas, labels explícitos, mensajes de error comprensibles y layouts utilizables en pantallas pequeñas.
