# Misión del Proyecto — TiendaModular (Ecommerce Monolito Modular)

## Descripción
Tienda online construida como **monolito modular** sobre .NET y Blazor: un único desplegable dividido en módulos con límites claros (Catálogo, Carrito, Checkout, Pagos, Pedidos) que evoluciona hacia microservicios solo si el negocio lo exige.

## Público objetivo
- **Compradores finales** (mercado hispanohablante): usuarios que navegan el catálogo, arman un carrito y compran con PayPal.
- **Operadores de la tienda** (fase 2): personal que gestiona productos, categorías y pedidos desde un panel de administración.

## Qué es
- Tienda en español con catálogo de productos organizado por categorías.
- Carrito de compras persistente y flujo de checkout con integración de PayPal.
- Registro de pedidos con estados (pendiente → pagado → enviado → entregado).
- Un único proceso/deployment (.NET) con módulos internos independientes en código, cada uno con su propio esquema de base de datos.

## Qué NO es
- No es un sistema multi-tenant ni multi-tienda (una sola tienda por despliegue).
- No es multi-idioma: todo el contenido está en español.
- No incluye marketplace, vendedores tercerizados ni selector de monedas en el MVP: los precios se muestran en HNL y PayPal liquida en USD con la tasa de conversión configurada.
- No expone APIs públicas para terceros (los contratos internos entre módulos no son API pública).

## Visión a largo plazo
Escalar el monolito modular extrayendo módulos a servicios independientes (p. ej. Pagos) cuando el volumen lo justifique, sin reescribir la lógica de negocio gracias a los contratos entre módulos.
