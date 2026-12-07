# Feature: Usuarios e historial de pedidos

## 1. Objetivo

Permitir que los compradores creen una cuenta, inicien y cierren sesión, y consulten únicamente sus pedidos y el detalle de cada pedido.

## 2. Alcance

- Registro público en `/cuenta/registro`.
- Inicio de sesión en `/cuenta/login`.
- Cierre de sesión en `/cuenta/logout`.
- Perfil básico autenticado en `/cuenta`.
- Asociación de nuevos pedidos al usuario autenticado mediante el identificador de Identity.
- Historial protegido en `/cuenta/pedidos`.
- Detalle protegido en `/cuenta/pedidos/{numero}`.
- Los pedidos pendientes muestran un botón **Pagar** que lleva al flujo PayPal.
- Los pedidos creados antes de esta feature o por compradores anónimos permanecen válidos y no se muestran en el historial de usuarios.
- Mensajes, validaciones y UI en español.

## 3. Decisiones técnicas

- Se reutiliza ASP.NET Core Identity ya compuesto en `Shop.Web`, con el esquema `identity`.
- Se utiliza `IdentityUser` y cookie de aplicación; no se crea un módulo de usuarios independiente.
- `Shop.Modules.Orders` almacenará un `UserId` nullable como referencia lógica al usuario de Identity. No habrá foreign key entre los esquemas `orders` e `identity`, respetando los límites del monolito modular.
- `CreateOrderData` transportará opcionalmente `UserId`; el checkout lo obtendrá del `AuthenticationState`.
- El historial se consultará mediante contratos de `Shop.Contracts` y filtrado por `UserId` dentro del módulo Orders.
- La cuenta no incluirá recuperación de contraseña, confirmación por correo ni edición avanzada de perfil.
- Los pedidos anónimos seguirán protegidos por su token de carrito actual.

## 4. Plan de implementación

1. Añadir `UserId` nullable a la entidad `Pedido`, al contrato de creación y a la migración de Orders.
2. Añadir contratos y consultas de historial/detalle por usuario en `Shop.Contracts` y `Shop.Modules.Orders`.
3. Actualizar Checkout para asociar el usuario autenticado al crear el pedido.
4. Crear páginas Blazor de registro, login, cuenta, historial y detalle.
5. Añadir navegación de cuenta, logout y protección por autorización.
6. Añadir pruebas unitarias de asociación, aislamiento del historial y validaciones.
7. Verificar migraciones, build, pruebas y flujo autenticado.

## 5. Criterios de aceptación

- [x] Un visitante puede registrar una cuenta válida.
- [x] Un usuario registrado puede iniciar y cerrar sesión.
- [x] El correo no puede duplicarse y la contraseña cumple las reglas configuradas.
- [x] Un pedido creado con sesión autenticada queda asociado al usuario.
- [x] Un usuario solo puede listar sus propios pedidos.
- [x] Un usuario no puede abrir el detalle de un pedido de otra cuenta.
- [x] Los pedidos anónimos existentes no se asignan automáticamente a usuarios.
- [x] Las rutas de cuenta e historial exigen autenticación.
- [x] Un pedido pendiente ofrece pagar desde el historial y valida la propiedad por usuario.
- [x] Las migraciones y pruebas pasan.
- [x] No se guardan secretos en el repositorio.

## 6. Fuera de alcance

- Confirmación de correo.
- Recuperación o cambio de contraseña.
- Edición de dirección o perfil completo.
- Vinculación retroactiva de pedidos anónimos.
- Gestión administrativa de usuarios.
