# Entorno local: PostgreSQL con Docker Compose

Requisitos: Docker Desktop en marcha (`docker info` debe responder).

## Primera vez

1. Copia la plantilla de variables y cambia la contraseña:

   ```bash
   cp .env.example .env
   ```

   `.env` está en `.gitignore`. **Nunca lo subas al repositorio** ni pongas contraseñas reales en `.env.example`.

2. Levanta la base de datos:

   ```bash
   docker compose up -d
   ```

3. Comprueba que está lista (debe indicar `healthy`):

   ```bash
   docker compose ps
   ```

## Uso diario

| Acción | Comando |
|---|---|
| Levantar | `docker compose up -d` |
| Ver estado y salud | `docker compose ps` |
| Ver logs | `docker compose logs -f postgres` |
| Parar (conserva los datos) | `docker compose down` |
| Abrir una consola SQL | `docker compose exec postgres sh -c 'psql -U "$POSTGRES_USER" -d "$POSTGRES_DB"'` |
| **Borrar todos los datos** y empezar de cero | `docker compose down -v` |

## Conexión desde la aplicación

- Host: `localhost`, puerto: `5434` (configurable con `POSTGRES_PORT`).
- Usuario, contraseña y base de datos: los valores de tu `.env`.
- El puerto se publica solo en `127.0.0.1`: no es accesible desde la red.

Se usa el puerto **5434** para no chocar con instalaciones locales de PostgreSQL en los puertos 5432 y 5433. Si también lo tienes ocupado, cambia `POSTGRES_PORT` en tu `.env`.

## Notas

- La imagen está fijada a `postgres:18.7-alpine` (ADR-0002). Para actualizarla, cambia la versión en `docker-compose.yml` en su propio PR.
- PostgreSQL 18 guarda los datos bajo `/var/lib/postgresql`; por eso el volumen se monta ahí y no en `/var/lib/postgresql/data` como en versiones anteriores.
- Los datos viven en el volumen `stockly_postgres-data` y sobreviven a `docker compose down`.
- Esta configuración es **solo para desarrollo**. En producción los secretos vienen de un gestor de secretos (ver el roadmap, sección 12).
