# Feature: Migración de Bootstrap a Tailwind CSS

> **Estado: PROPUESTA — no implementada.** Este documento es el plan de migración.
> Nada de código de UI se modifica hasta aprobar la sección 3 y cerrar la decisión en `stack.md`.

## 1. Objetivo

Sustituir Bootstrap 5.3.3 por **Tailwind CSS v4 + DaisyUI 5** como sistema de estilos de `Shop.Web`,
conservando exactamente el aspecto y el comportamiento actuales de la tienda (tema OneClick, claro/oscuro, móvil).

Motivación: unificar el diseño en un sistema utility-first propio y dejar de mantener overrides
sobre las clases de Bootstrap en `app.css`. **No** hay motivación de rendimiento ni de funcionalidad:
Bootstrap hoy solo aporta CSS y ya está totalmente tematizado.

## 2. Diagnóstico del estado actual

| Métrica | Valor |
|---|---|
| Referencias a Bootstrap | `Components/App.razor:9` (solo `bootstrap.min.css`) |
| JavaScript de Bootstrap | **No se carga** (`bootstrap.bundle.js` sin referenciar) |
| Componentes JS de Bootstrap en uso | **Ninguno** (0 modales, dropdowns, offcanvas, collapse, tooltips, carousels, toasts) |
| Archivos `.razor` con clases de Bootstrap | 20 |
| Usos de `class="..."` | ~440 tokens |
| Clases distintas | ~120 |
| Selectores de Bootstrap reescritos en `app.css` | ~30 |
| Ganchos específicos de Bootstrap | `--bs-secondary-color`, `--bs-table-bg`, `data-bs-theme` |

### Clases más usadas (muestra)

`btn` (44), `form-label` (26), `alert` (25), `mb-3` (24), `form-control` (24), `btn-primary` (20),
`col-md-6` (12), `row` (11), `text-muted` (11), `mb-2` (9), `alert-warning` (8), `btn-link` (8),
`d-flex` (8), `h4` (7), `btn-outline-secondary` (6), `table` (5), `g-4` (5), `justify-content-between` (5),
`col-lg-5` (4), `list-group-item` (4), `table-responsive` (4), `col-sm-3` / `col-sm-9` (3), `align-middle` (3).

### Mapeo de referencia (Bootstrap → Tailwind/DaisyUI)

| Bootstrap | Tailwind v4 / DaisyUI |
|---|---|
| `row`, `col-md-6`, `g-4`, `row-cols-md-3` | `grid`, `md:grid-cols-6`, `gap-4`, `md:grid-cols-3` |
| `d-flex`, `flex-column`, `align-items-end`, `justify-content-between` | `flex`, `flex-col`, `items-end`, `justify-between` |
| `mb-3`, `mt-4`, `ms-2`, `px-0`, `w-100` | `mb-3`, `mt-4`, `ms-2`, `px-0`, `w-full` |
| `text-muted`, `text-danger`, `text-end` | `text-oc-muted`, `text-error`, `text-right` |
| `btn btn-primary`, `btn-outline-secondary`, `btn-sm`, `btn-link` | `btn btn-primary`, `btn btn-outline`, `btn btn-sm`, `btn btn-link` (DaisyUI) |
| `alert alert-warning` | `alert alert-warning` (DaisyUI) |
| `card`, `card-body`, `card-img-top`, `card-title` | `card`, `card-body`, `card-title` + `img` con `aspect-[4/3]` |
| `form-control`, `form-select`, `form-label`, `form-check-input` | `input`, `select`, `label`, `checkbox` (DaisyUI) |
| `table`, `table-responsive`, `align-middle` | `table` + contenedor `overflow-x-auto` |
| `list-group`, `list-group-item` | `list` + `list-row` (DaisyUI) |
| `badge`, `shadow-sm`, `h4`, `h5`, `fs-5` | `badge`, `shadow-sm`, `text-lg`/`text-xl` |

## 3. Plan de implementación

Orden pensado para migrar **página por página**, dejando el sitio siempre funcional y con
Bootstrap y Tailwind compilando en paralelo durante la transición.

### Fase A — Andamiaje (sin tocar la UI)
1. Instalar `tailwindcss` v4 y `@tailwindcss/cli` + `daisyui` como `devDependencies` en `src/Web/Shop.Web` (`package.json` nuevo).
2. Crear `src/Web/Shop.Web/Styles/site.css` con:
   - `@import "tailwindcss";` y `@plugin "daisyui";`
   - `@source "../Components/**/*.razor";`
   - `@theme { --color-oc-bg: …; --color-oc-surface: …; … }` portando las variables `--oc-*` actuales.
   - `@custom-variant dark (&:where([data-theme="dark"], [data-theme="dark"] *));` para reutilizar el mecanismo de tema existente.
3. Target MSBuild en `Shop.Web.csproj` que ejecute `npm ci` (solo si falta `node_modules`) y `npm run build:css` antes de `Build`, con soporte de modo `watch` para desarrollo.
4. `.gitignore` para `node_modules` y `wwwroot/css/site.css` (artefacto generado).
5. **Puerta de salida:** Tailwind compila, `dotnet build` limpio y la app arranca con Bootstrap aún activo.

### Fase B — Tema
6. Portar a `@theme` todos los tokens `--oc-*` (colores, radios, sombras) y eliminar del futuro `app.css` las declaraciones de variables.
7. Reescribir `oneclick-theme.js` para escribir solo `data-theme` (eliminar `data-bs-theme`).
8. Portar los estilos que **no** son de Bootstrap y deben sobrevivir: `#blazor-error-ui`, `.valid.modified`, `.invalid`, `.validation-message`, `.blazor-error-boundary`, `.content`, `.stock-label`.

### Fase C — Componentes, por orden de riesgo creciente
9. `Layout/` (`MainLayout`, `NavMenu`, `ReconnectModal`) + `Pages/Home`.
10. `Pages/Tienda`, `Pages/Producto`.
11. `Pages/Carrito`, `Pages/Checkout`, `Pages/PedidoConfirmado`.
12. `Pages/Cuenta*` (Login, Registro, Pedidos, Pedido).
13. `Pages/Admin*` (Login, Productos, Categorías) — es la más densa (43 usos de clase en `AdminProductos`).
14. `Pages/Error`, `NotFound`, `NotAuthorized`.

### Fase D — Retirada
15. Borrar `wwwroot/lib/bootstrap/`, el `<link>` de `App.razor` y las reglas de Bootstrap de `app.css`.
16. Eliminar los overrides de `app.css` ya absorbidos por Tailwind/DaisyUI y dejar el archivo final en `Styles/`.
17. Actualizar `stack.md` (Bootstrap fuera, Tailwind dentro) y `roadmap.md`.

### Riesgos conocidos y su mitigación

| Riesgo | Mitigación |
|---|---|
| **Clases dinámicas en C#** (`alert @(cond ? "alert-danger" : "alert-success")`): Tailwind no las detecta y no las genera | Reescribir como clases completas en el ternario (`alert alert-error` / `alert alert-success`) o usar `@source inline(...)` |
| Espaciado/escala distinta → regresiones de layout | Revisión visual página por página en la Fase C, no al final |
| Pérdida del dark mode | `@custom-variant dark` + prueba de ambos temas en cada página |
| Hot reload de CSS más lento en desarrollo | Script `watch` concurrente documentado en `stack.md` |
| Añadir Node como dependencia de build | Alternativa aceptada: CLI standalone de Tailwind (ejecutable sin Node); se decide en la Fase A |
| Blazor valida clases de formulario (`valid.modified`, `invalid`) | Mantener esas reglas tal cual en el CSS de entrada |

## 4. Criterios de aceptación

- [ ] `dotnet build` compila el CSS de Tailwind sin pasos manuales.
- [ ] No queda ninguna referencia a `lib/bootstrap` ni a `bootstrap.min.css`.
- [ ] `wwwroot/app.css` no contiene overrides de clases de Bootstrap.
- [ ] Las 15 páginas renderizan igual que antes en escritorio (1280px) y móvil (375px).
- [ ] Claro y oscuro funcionan y persisten al recargar (`localStorage`).
- [ ] Ningún componente depende de JavaScript de Bootstrap (ya era cierto antes).
- [ ] Validación de formularios Blazor (`valid`/`invalid`) sigue visible y en español.
- [ ] `dotnet test` verde.
- [ ] `stack.md` y `roadmap.md` actualizados.

## 5. Estimación

| Parte | Esfuerzo |
|---|---|
| Fase A (andamiaje + build) | 2–4 h |
| Fase B (tema + tokens) | 2–3 h |
| Fase C (17 componentes) | 1 día |
| Fase D (retirada + QA) | 3–4 h |
| **Total** | **~2 días** de trabajo efectivo |

## 6. Fuera de alcance

- Cambiar el diseño o la identidad visual del tema OneClick (solo se traslada).
- Introducir componentes interactivos nuevos (modales, drawers) que hoy no existen.
- Migrar a Blazor WebAssembly ni cambiar el modelo de render.
- Tailwind en el futuro panel de administración como proyecto separado: sigue siendo `Shop.Web`.

## 7. Alternativa descartada

**Tailwind v4 sin DaisyUI.** Menos dependencias, pero obliga a construir a mano `btn`, `alert`, `card`,
`input` y `table`, justo las abstracciones que hoy se reutilizan 440 veces. El ahorro en dependencias
no compensa el aumento de markup repetido ni el riesgo de inconsistencias.
