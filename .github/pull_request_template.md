## Qué cambia

<!-- Resume el cambio en pocas líneas. -->

## Por qué

<!-- Problema o necesidad que resuelve. Enlaza el requerimiento o ADR si aplica (RF-xx, ADR-00xx). -->

## Cómo revisarlo y cómo se probó

<!-- Qué archivos mirar primero, qué comandos ejecutaste y qué pruebas cubren el cambio. -->

## Definition of Done

- [ ] Cumple los criterios de aceptación del issue
- [ ] Las reglas de negocio afectadas están cubiertas por pruebas
- [ ] Se verificó la autorización y el tenant scope (o no aplica)
- [ ] Los errores se manejan de forma consistente (`ProblemDetails`)
- [ ] No se filtran datos sensibles en logs ni en respuestas
- [ ] El contrato de la API está documentado si cambió (OpenAPI)
- [ ] La compilación, las pruebas y el análisis pasan
- [ ] Hay migración reversible o plan de compatibilidad si cambió el esquema (o no aplica)
- [ ] Sin secretos, contraseñas ni claves en el diff
- [ ] Documentación y ADR actualizados si cambió una decisión (o no aplica)

## Antes del merge

- [ ] Título en formato Conventional Commits
- [ ] Milestone y labels asignados
- [ ] Revisado el diff completo en "Files changed"
- [ ] El mensaje final del squash no contiene referencias a issues incorrectas

Closes #
