# Feature: Panel de administración

## 1. Objetivo

Permitir que un usuario con rol `Administrador` gestione categorías y productos desde un panel protegido, sin exponer las operaciones administrativas a compradores anónimos.

## 2. Alcance

- ASP.NET Core Identity con usuarios y roles almacenados en el esquema `identity`.
- Inicio y cierre de sesión en `/admin/login`.
- Rol `Administrador` requerido para todas las rutas `/admin/*`.
- Seed de un administrador de desarrollo mediante user-secrets; nunca guardar credenciales en el repositorio.
- CRUD de categorías:
  - listar;
  - crear;
  - editar;
  - activar/desactivar.
- CRUD de productos:
  - listar;
  - crear;
  - editar;
  - activar/desactivar;
  - nombre, slug, descripción, precio HNL, stock, categoría e `ImageUrl`.
- Validaciones y mensajes de interfaz en español.
- Las imágenes se gestionan solo como URL; la subida a Cloudinary pertenece a `feature_009`.

## 3. Decisiones técnicas

- Identity se compone en `Shop.Web`, que es el único proyecto ejecutable y punto de composición.
- Las entidades de Identity viven en `Shop.Web/Infrastructure/Identity`; no se crea una referencia entre módulos de negocio.
- Se usará cookie de autenticación de ASP.NET Core Identity y autorización por rol.
- El panel usará servicios administrativos del módulo Catalog a través de contratos en `Shop.Contracts`; no accederá directamente al `CatalogDbContext` desde componentes Blazor.
- Se mantiene `IDbContextFactory<CatalogDbContext>` para operaciones de catálogo.
- El usuario administrador inicial se configura con:
  - `Admin:Email`;
  - `Admin:Password`;
  mediante user-secrets en desarrollo y variables de entorno en producción.
- Si faltan esas credenciales, la aplicación arranca sin crear un administrador.
- Los productos y categorías se desactivan lógicamente para conservar referencias históricas.

## 4. Plan de implementación

1. Añadir paquetes y modelo de Identity, `IdentityDbContext`, configuración de cookie, roles y seed seguro del administrador.
2. Crear migración del esquema `identity` y aplicarla desde `Shop.Web`.
3. Ampliar contratos y servicios administrativos del módulo Catalog para categorías y productos.
4. Crear páginas Blazor de login, panel, listado, alta y edición de categorías y productos.
5. Proteger rutas y acciones administrativas con autorización por rol.
6. Añadir pruebas unitarias de validación, operaciones CRUD y seed; verificar build y flujo de acceso.

## 5. Criterios de aceptación

- [x] Un usuario anónimo no puede acceder a `/admin/*`.
- [x] Un usuario autenticado sin rol `Administrador` tampoco puede acceder al panel.
- [x] Un administrador puede iniciar sesión y cerrar sesión.
- [x] El administrador puede listar, crear, editar y activar/desactivar categorías.
- [x] El administrador puede listar, crear, editar y activar/desactivar productos.
- [x] El precio se guarda en HNL con dos decimales y el stock no puede ser negativo.
- [x] Los productos muestran la categoría y aceptan una URL de imagen opcional.
- [x] La aplicación arranca sin credenciales de administrador configuradas.
- [x] No hay credenciales en el repositorio.
- [x] Las migraciones se aplican correctamente y las pruebas pasan.
- [x] La subida de archivos y Cloudinary no forman parte de esta feature.

## 6. Fuera de alcance

- Registro público de usuarios.
- Recuperación de contraseña.
- Historial de pedidos para usuarios.
- Subida de archivos y gestión de imágenes en Cloudinary.
- Gestión administrativa de pedidos.
