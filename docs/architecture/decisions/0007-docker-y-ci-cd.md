# ADR-0007: Docker y CI/CD con GitHub Actions

- **Estado:** Aceptada
- **Fecha:** 2026-12-12

## Contexto

El proyecto debe poder levantarse de forma reproducible en cualquier máquina (importante para quien evalúe el portafolio) y su calidad debe verificarse automáticamente en cada cambio. El código se aloja en GitHub.

## Decisión

- Usar **Docker** y **Docker Compose** para el entorno local (API + PostgreSQL) y para empaquetar la aplicación.
- Usar **GitHub Actions** para el pipeline de CI/CD: restaurar, compilar en Release, ejecutar pruebas, analizar dependencias y secretos, construir la imagen y, más adelante, desplegar a staging.
- Las migraciones se ejecutan en un proceso controlado del pipeline, no al arrancar la aplicación.

## Alternativas consideradas

- **Sin contenedores:** más rápido al inicio, pero entornos no reproducibles.
- **Azure DevOps, GitLab CI u otros:** válidos, pero GitHub Actions está integrado con el repositorio y es gratuito para repositorios públicos.

## Consecuencias positivas

- `docker compose up` levanta el sistema siguiendo el README.
- Cada PR se valida automáticamente.
- El mismo artefacto se prueba y se despliega.

## Consecuencias negativas y riesgos

- Requiere mantener los archivos de Docker y los workflows.
- Los minutos de CI pueden tener límites según el tipo de repositorio.

## Cómo se validará

- El CI pasa en verde en cada PR y será un check obligatorio para hacer merge a `main`.
- Un tercero puede levantar el sistema siguiendo solo el README.
- No debería cambiar; el proveedor de CI o de nube puede variar.
