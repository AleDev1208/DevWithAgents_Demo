# Gestión de dependencias y configuración de compilación

## Dónde está cada cosa

| Archivo | Qué controla |
|---|---|
| `global.json` | Versión del SDK de .NET (`10.0.405`, solo parches posteriores) y ejecutor de pruebas (Microsoft.Testing.Platform). |
| `Directory.Build.props` | Propiedades comunes: `net10.0`, `Nullable`, `ImplicitUsings`, advertencias como errores, analizadores en modo `Recommended` y auditoría de paquetes vulnerables. |
| `Directory.Packages.props` | **Única** fuente de versiones de paquetes NuGet (gestión central de versiones). |
| `tests/Directory.Build.props` | Configuración común de los proyectos de prueba (xUnit v3 y sus paquetes). |

## Cómo añadir un paquete nuevo

1. Comprobar que el paquete tiene **licencia compatible con uso comercial** y está mantenido (ver la lista de librerías a evitar en el roadmap, sección 5).
2. Comprobar que su versión es compatible con .NET 10.
3. Añadir `<PackageVersion Include="Nombre" Version="x.y.z" />` en `Directory.Packages.props`.
4. En el `.csproj` que lo necesite, añadir `<PackageReference Include="Nombre" />` **sin versión**.
5. Ejecutar `dotnet build -c Release`. La compilación debe terminar sin advertencias.

## Reglas

- Ningún `.csproj` declara versiones de paquetes.
- Las advertencias son errores. Si una regla de un analizador estorba, se desactiva de forma puntual en `.editorconfig` con un comentario que explique por qué.
- Un aviso de vulnerabilidad de NuGet (`NU1901` a `NU1904`) rompe la compilación a propósito: se actualiza el paquete o se documenta la excepción en el PR.
- No se actualizan dependencias de forma masiva dentro de una entrega; cada actualización va en su propio PR.

## Ejecutar las pruebas

```bash
dotnet test --solution Stockly.slnx -c Release
```

Con xUnit v3 sobre el SDK de .NET 10 se usa el ejecutor Microsoft.Testing.Platform (configurado en `global.json`). Si un proyecto de prueba no contiene ninguna prueba, la ejecución termina con código de salida `8` (ninguna prueba ejecutada); es intencionado, para que el CI no dé por buena una suite vacía.
