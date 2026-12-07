# Feature: Módulo Catálogo

## 1. Objetivo
Modelar y exponer el catálogo de productos: entidades Producto y Categoría, persistencia en esquema `catalog`, listado con filtro por categoría y búsqueda por nombre, y página de detalle del producto. Sembrar datos de ejemplo para poder desarrollar el resto del MVP.

## 2. Especificaciones técnicas
- **Entidades (esquema `catalog`):**
  - `Categoria`: Id (Guid), Nombre, Slug (único, índice), Activa.
  - `Producto`: Id (Guid), Nombre, Slug (único), Descripción, Precio (decimal 10,2 > 0), Stock (int ≥ 0), UrlImagen, CategoriaId, Activo, FechaCreacion.
- **Rutas/Archivos afectados:**
  - `src/Modules/Shop.Modules.Catalog/Domain/` (entidades, sin anemic: Producto valida precio/stock en `Crear(...)`).
  - `.../Infrastructure/CatalogDbContext.cs`, repositorios `ProductoRepository`, `CategoriaRepository`.
  - `.../Application/` servicios de consulta (`CatalogoService`) y `DependencyInjection.cs`.
  - Contrato público: `IProductReader` en `Shop.Contracts` (listar y obtener por slug) para que Carrito/Checkout consulten productos.
  - UI: `Shop.Web/Components/Pages/Tienda.razor` (listado) y `Producto.razor` (detalle `/tienda/{slug}`).
- **Lógica de negocio:**
  - Solo se muestran productos `Activo = true`.
  - Búsqueda por nombre con `EF.Functions.Like`, paginación de 12 por página.
  - Stock no visible para compra si es 0: el detalle muestra "Sin existencias" y el botón de añadir al carrito se deshabilita.
- **Datos sembrados:** `SeedData` con ≥ 3 categorías y ≥ 10 productos ejecutado al arrancar si la BD está vacía (solo en Development).

## 3. Plan de implementación
1. Entidades y `CatalogDbContext` con esquema por defecto `catalog`; migración inicial.
2. Servicios de aplicación y `IProductReader` con implementación `ProductReader` (inversión: el módulo implementa el contrato).
3. Componentes Blazor de listado (tarjetas con imagen, precio) y detalle; caching ligero de categorías con IMemoryCache (10 min).
4. SeedData de desarrollo.
5. Pruebas unitarias de validaciones de `Producto` e integración del listado con Testcontainers.

## 4. Criterios de aceptación
- [x] `/tienda` muestra productos paginados y filtra por categoría y búsqueda.
- [x] `/tienda/{slug}` muestra detalle; producto inexistente → 404.
- [x] Productos inactivos u agotados no permiten añadir al carrito.
- [x] Las tablas se crean en el esquema `catalog`.
- [x] `dotnet test` verde incluyendo pruebas del catálogo.

## 5. Fuera de alcance
- Variants/SKUs, reseñas, imágenes subibles por el usuario (solo URL), cupones.
- Panel de administración de productos (feature_006).
