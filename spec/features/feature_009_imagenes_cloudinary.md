# Feature: Imágenes de productos con Cloudinary

## 1. Objetivo
Almacenar las imágenes de productos en Cloudinary y mantener en la base de datos **únicamente la URL segura** (`SecureUrl`) devuelta por el servicio. La subida se realiza desde el panel de administración; el catálogo solo lee la URL existente.

## 2. Especificaciones técnicas
- **Paquete:** `CloudinaryDotNet` (SDK oficial de Cloudinary para .NET).
- **Configuración (user-secrets en desarrollo, variables de entorno en producción):**
  - `Cloudinary:CloudName`, `Cloudinary:ApiKey`, `Cloudinary:ApiSecret`
  - `Cloudinary:Folder` = `tiendamodular/productos`
  - `Cloudinary:MaxFileSizeBytes` = `5242880` (5 MB)
  - Nunca secretos en `appsettings.json` ni en el repositorio.
- **Contrato en `Shop.Contracts`:**
  ```csharp
  public interface IImageStorage
  {
      Task<ImageUploadResult> UploadAsync(Stream content, string fileName, CancellationToken ct = default);
      Task DeleteAsync(string publicId, CancellationToken ct = default);
      string? ExtractPublicId(string imageUrl); // útil para borrar después
  }
  ```
  - `ImageUploadResult`: record con `Url` (SecureUrl) y `PublicId`.
- **Implementación:** `CloudinaryImageStorage` dentro de `Shop.Modules.Catalog` (Infrastructure/Storage). Es el único consumidor actual; si en el futuro otros módulos necesitan imágenes (avatares), se extrae a un módulo `Shop.Modules.Media` reutilizando el mismo contrato.
- **Flujo de subida (admin, feature_006):**
  1. El usuario selecciona archivo (acepta `image/jpeg`, `image/png`, `image/webp`; máximo 5 MB — validado antes de enviar).
  2. `UploadAsync` sube a Cloudinary con carpeta configurada, transformación de thumbnail (`w_800, h_600, c_limit`) y `unique_filename`.
  3. Se guarda el `SecureUrl` en `catalog.Products.ImageUrl` y el `PublicId` en un nuevo campo `ImagePublicId` (para poder borrar/reemplazar).
  4. Al reemplazar o eliminar un producto, se llama `DeleteAsync(publicId)`; si falla, se registra el error pero no bloquea la operación.
- **Entidad `Producto`:** nuevo campo `ImagePublicId` (nullable, `nvarchar(300)`), solo para imágenes subidas a Cloudinary. Las URLs externas del seed dejan `ImagePublicId = null` y nunca se borran.
- **Datos sembrados:** el seed de feature_002 sigue usando URLs de Picsum como placeholders; si `Cloudinary:CloudName` no está configurado, el admin oculta el botón de subida con mensaje "Cloudinary no configurado".
- **Validación de arranque:** en Development, si falta alguna credencial de Cloudinary, loguear warning (no romper el arranque).

## 3. Plan de implementación
1. Instalar `CloudinaryDotNet` en `Shop.Modules.Catalog` y añadir `Microsoft.Extensions.Options` configuration binding (`CloudinaryOptions`).
2. Crear contrato `IImageStorage` + `ImageUploadResult` en `Shop.Contracts`.
3. Implementar `CloudinaryImageStorage` (subida, borrado, extracción de PublicId) con manejo de errores → `Result<T>`.
4. Migración: añadir `ImagePublicId` a `catalog.Products`.
5. Registrar en `DependencyInjection.AddCatalogModule` con validación de options.
6. Integración con el panel de admin (feature_006): subir, reemplazar y borrar imagen junto al producto.
7. Pruebas: unitarias con Cloudinary mockeado (subida OK, archivo demasiado grande, credenciales ausentes) e integración del guardado de URL en el producto.

## 4. Criterios de aceptación
- [x] El admin puede subir una imagen y el producto queda con el `SecureUrl` de Cloudinary en la BD.
- [x] Reemplazar la imagen borra la anterior en Cloudinary (`ImagePublicId` actualizado).
- [x] Archivos > 5 MB o tipos no soportados se rechazan con mensaje en español.
- [x] Sin credenciales configuradas, la app arranca con warning y la UI oculta la subida.
- [x] Ningún secreto en el repositorio (verificable en el diff).
- [x] El catálogo existente (`/tienda`, `/tienda/{slug}`) sigue funcionando igual con URLs externas.
- [x] `dotnet test` verde.

## 6. Estado de implementación (2026-12-08)

- Implementados contrato `IImageStorage`, `CloudinaryImageStorage`, opciones, validación de archivos y UI de administración.
- Migración `20261208170959_AddProductImagePublicId` aplicada.
- Build Release correcto y 50 pruebas unitarias + 1 de integración en verde.
- Validación E2E con credenciales reales de Cloudinary: subida correcta (producto con `SecureUrl` e `ImagePublicId` en BD) y reemplazo con borrado de la imagen anterior verificados en navegador.
- La subida fallaba por un `ApiSecret` mal copiado (`Invalid Signature` / `401 api_secret mismatch`); corregido en user-secrets. Los errores de credenciales de Cloudinary ahora se muestran junto al campo de imagen con un mensaje claro en español.

## 5. Fuera de alcance
- Transformaciones on-the-fly más allá del thumbnail inicial.
- CDN personalizado, carpetas por usuario, imágenes de banners o categorías.
- Migración automática de las URLs de Picsum a Cloudinary (el seed se mantiene como está).
