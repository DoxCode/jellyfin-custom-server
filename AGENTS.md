# Jellyfin Custom · Server

Backend de `DoxCode/jellyfin-custom-server` basado en `jellyfin/jellyfin` (`v12.4`, ensamblados `12.4.0`). Ejecuta los comandos desde la raíz de este repositorio.

## Antes de editar

- Comprueba `git rev-parse --show-toplevel`, `git status -sb`, `git branch -vv` y `git remote -v`. Conserva los cambios existentes. `origin` es el fork y el remoto `upstream` es el oficial.
- Desarrolla en `custom` o en una rama de trabajo acordada. Reserva `master` para versiones aprobadas y la rama local `upstream` para tags oficiales exactos. Requiere autorización expresa para commits, pushes, eliminación de ramas, operaciones destructivas, publicaciones y despliegues.
- Verifica la rama predeterminada del fork antes de depender de ella. En la revisión inicial, la referencia local `origin/HEAD` apuntaba a `origin/fork-original-master`. Esto no confirma la configuración actual de GitHub.
- Si está disponible, consulta [la guía general](../AGENTS.md). Lee la guía del otro repositorio antes de intervenir en él. La interfaz pertenece a Web y Docker a Packaging. Nunca edites la copia `packaging/jellyfin-server`.

## Arquitectura y convenciones

- Abre `Jellyfin.sln`. Usa el SDK .NET 10 según `global.json` (`10.0.0`, `latestMinor`). `Jellyfin.Server` apunta a `net10.0`. Revisa `Program.cs`, `CoreAppHost.cs` y `Startup.cs` para arranque, registro de servicios, middleware y rutas de ASP.NET Core.
- Busca contratos en `MediaBrowser.Controller` y modelos o DTO en `MediaBrowser.Model`. Reutiliza inyección de dependencias y servicios existentes. `Emby.Server.Implementations` gestiona bibliotecas, sesiones y tareas programadas. `Jellyfin.Server.Implementations` incluye usuarios, dispositivos y seguridad. Consulta `MediaBrowser.Providers` para metadatos.
- Respeta `.editorconfig`, `stylecop.json`, `BannedSymbols.txt` y los analizadores de `Directory.Build.props`. Usa cuatro espacios y LF en C#, nulabilidad explícita, campos privados `_camelCase` y cancelación en operaciones asíncronas cuando corresponda. Trata las advertencias como errores salvo las excepciones configuradas.
- Centraliza versiones NuGet en `Directory.Packages.props`. Mantén cambios acotados, licencias y compatibilidad con plugins. Evita modificar artefactos de `bin/`, `obj/` o especificaciones generadas.

## API y multimedia

- Sigue los patrones de `Jellyfin.Api/Controllers/` y `BaseJellyfinApiController`. Comprueba rutas, verbos, autorización, acceso del usuario al recurso, validación, respuestas HTTP y documentación de los endpoints. Delega la lógica de negocio en servicios.
- Conserva nombres, tipos, nulabilidad, valores de enumeraciones y formatos JSON admitidos. Contrasta `/api-docs/openapi.json` con el SDK y los hooks de Web. Coordina cambios incompatibles antes de promover ambos proyectos a `master`.
- Para reproducción, sigue la decisión de `MediaBrowser.Model/Dlna/StreamBuilder.cs` y las rutas de `VideosController`, `DynamicHlsController` y `SubtitleController`. Revisa `EncodingHelper` en `MediaBrowser.Controller`, `MediaEncoder` y `TranscodeManager` en `MediaBrowser.MediaEncoding` y el soporte HLS en `src/Jellyfin.MediaEncoding.Hls`.
- Reutiliza la configuración de FFmpeg. Prueba según el cambio reproducción directa, remultiplexado, transcodificación por software y hardware, selección de pistas, búsqueda y subtítulos. Indica qué dispositivos o códecs no se pudieron verificar.

## Persistencia y migraciones

- La base 12.4 usa EF Core 10.0.14 y SQLite. Localiza `JellyfinDbContext` en `src/Jellyfin.Database/Jellyfin.Database.Implementations/`. Las migraciones de esquema pertenecen a `Jellyfin.Database.Providers.Sqlite/Migrations/` bajo el mismo árbol.
- Para cambios de esquema, consulta `src/Jellyfin.Database/readme.md` y `.config/dotnet-tools.json`. Usa `dotnet tool restore` para disponer de `dotnet-ef`. Genera la migración con el proveedor `Jellyfin-SQLite` y revisa las operaciones y el snapshot. Conserva el historial de migraciones publicadas.
- Distingue las migraciones de EF de las rutinas por etapas de `Jellyfin.Server/Migrations/`, coordinadas por `JellyfinMigrationService`. Valida tanto una instalación limpia como la actualización de una copia de datos anteriores. Mantén las pruebas aisladas de producción y respalda `/config` antes de migrar una instancia desplegada.

## Desarrollo y validación

| Tarea | Comando |
|---|---|
| Restaurar y compilar | `dotnet restore` y `dotnet build` |
| Ejecutar con Web aparte | `dotnet run --project Jellyfin.Server --nowebclient` |
| Servir la compilación de Web | `dotnet run --project Jellyfin.Server --webdir "<ruta-absoluta-a-dist>"` |
| Ejecutar pruebas xUnit | `dotnet test` |
| Probar la solución en Release | `dotnet test Jellyfin.sln --configuration Release` |
| Comprobar formato sin reescribir | `dotnet format --verify-no-changes --verbosity minimal` |

Sustituye el marcador de `--webdir` por la ruta real a `dist`. Usa Web integrada para el asistente inicial. Añade pruebas en el proyecto correspondiente de `tests/` y ejecuta las relevantes. Para cambios de API usa además la comprobación de CI y revisa el contrato generado en la salida de pruebas.

```powershell
dotnet test tests/Jellyfin.Server.Integration.Tests/Jellyfin.Server.Integration.Tests.csproj -c Release --filter Jellyfin.Server.Integration.Tests.OpenApiSpecTests
```

La prueba verifica la respuesta y exporta `openapi.json`. Compara el contenido con la versión anterior para detectar incompatibilidades. Comunica resultados y cualquier verificación pendiente.
