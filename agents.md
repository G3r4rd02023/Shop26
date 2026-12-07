# Agents

Este archivo actúa como **system prompt persistente** del repositorio.

## Instrucción principal
Antes de programar, SIEMPRE consulta la carpeta `/spec` en este orden:
1. `/spec/README.md`
2. `/spec/mission.md`
3. `/spec/roadmap.md`
4. `/spec/stack.md`
5. La feature específica en `/spec/features/`

## Reglas de trabajo
- No escribir código sin haber leído la SPEC correspondiente.
- Seguir el "Plan de implementación" de la feature; no improvisar.
- Verificar el resultado contra los "Criterios de aceptación".
- **Monolito modular:** mantener los límites de módulo (Catálogo, Carrito, Checkout, Pagos, Pedidos). Cada módulo vive en su proyecto, usa su esquema de BD y solo se comunica vía `Shop.Contracts`. Nunca referenciar `Shop.Modules.X` desde `Shop.Modules.Y`.
- El proyecto Blazor (`Shop.Web`) es el único que registra y compone todos los módulos.
- Mantener `/spec` sincronizado: al completar una feature, actualizar el estado en `roadmap.md`.
- Si una decisión técnica no está en la SPEC, proponerla y documentarla antes de implementar.
- Todo el código, comentarios y UI en español.
