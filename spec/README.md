# Guía de Especificaciones (SPEC)

Este directorio es el **cerebro y la memoria** del proyecto.

## Orden de lectura para el agente
1. `mission.md` — qué se construye, para quién y qué NO es.
2. `roadmap.md` — orden de implementación y estado de cada feature.
3. `stack.md` — entorno técnico, arquitectura de módulos y comandos.
4. `features/feature_00X_*.md` — especificación de la tarea actual.

## Reglas
- Antes de escribir código, el agente DEBE leer estos archivos.
- No inventar planes: usar el "Plan de implementación" de la feature.
- Autoverificar contra los "Criterios de aceptación" antes de entregar.
- Respetar los límites entre módulos definidos en `stack.md`: ningún módulo referencia el proyecto de otro módulo; solo `Shop.Contracts`.
- Si hay ambigüedad, actualizar la SPEC antes de programar.
