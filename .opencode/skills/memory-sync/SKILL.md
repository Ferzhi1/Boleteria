---
name: Memory Sync
description: Protocolo para leer y actualizar memory.md (estado, ADRs e historial) al inicio y fin de cada tarea aprobada. Usar al comenzar una tarea y tras completar cambios.
---

# Skill: Sincronización de memory.md

## Cuándo usarla
- Al INICIO de cualquier tarea: leer `memory.md` completo.
- Al FINAL de cada cambio aprobado y verificado: actualizarlo.

## Al iniciar
1. Lee `memory.md` y respeta la Regla de Oro (preguntar siempre antes de cambiar).
2. Revisa la tabla de estado (sección 3) para no rehacer trabajo completado.
3. Revisa los ADRs y detalles de capas (secciones 4-6) para respetar decisiones previas.

## Al terminar (solo tras cambios aprobados y verificados con build/test)
1. **Historial (sección 5):** agrega una línea con formato:
   `- **[AAAA-MM-DD] Título corto:** qué se hizo, archivos/capas afectadas, resultado de build/tests.`
2. **Tabla de estado (sección 3):** actualiza la columna Estado de las filas afectadas.
3. **ADRs:** si se tomó una decisión arquitectónica nueva (paquete, patrón, estructura), regístrala como decisión numerada con justificación breve.
4. **Detalles de capa:** si se creó una capa nueva, agrega su sección de detalle siguiendo el formato existente.
5. Sé conciso: memory.md es un resumen operativo, no un log verboso. No dupliques información.

## Prohibido
- Actualizar memory.md con trabajo NO aprobado o NO verificado.
- Borrar historial previo (es append-only).
- Cambiar la Regla de Oro de la sección 1.
