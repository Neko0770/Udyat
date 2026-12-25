# AGENTS.md — Udyat

App de escritorio para Windows 10/11 (C# + Avalonia) que muestra cuánto uso queda en cada IA, cuándo se reinicia y qué hacen sus agentes. Más adelante, widget de Android emparejado por QR. Solo lee: no es un chat.

## Stack
- C# con .NET 11, Avalonia 12 con MVVM (CommunityToolkit.Mvvm).
- Tests: xUnit (`[Fact]`, `[Theory]`; `using Xunit` ya es global en el proyecto de tests).
- Entorno Windows. Comandos: `dotnet build`, `dotnet test`, `dotnet run --project src/Udyat.App`.
- Las versiones de los paquetes van solo en `Directory.Packages.props`; en los `.csproj`, `PackageReference` sin `Version`.
- Los ajustes comunes (Nullable, ImplicitUsings, avisos como errores) están en `Directory.Build.props`: no los repitas en los `.csproj`.

## Estructura
- `src/Udyat.Core/` — modelos, interfaces y lógica pura (`net11.0`). No lanza procesos, no lee el disco y no referencia a otros proyectos.
- `src/Udyat.Providers/` — un adaptador por IA: ejecuta sus comandos oficiales o lee sus registros y lo traduce a los modelos de Core (`net11.0`). Solo referencia a Core.
- Los adaptadores reciben con qué preguntar (`ICommandRunner` o `CommandHost`): el mismo código sirve para Windows y para WSL.
- `src/Udyat.Data/` — historial de los límites y ajustes en SQLite. Implementa interfaces de Core.
- `src/Udyat.AgyStatus/` — programa mínimo que lanza Antigravity para contar en qué está cada conversación. Tiene que arrancar rápido: solo llama a Providers.
- `src/Udyat.App/` — interfaz Avalonia: vistas (`.axaml`) y ViewModels. La lógica no va aquí: va en Core.
- `tests/Udyat.Core.Tests/` — tests de Core con datos inventados y un `ICommandRunner` falso.
- `tests/Udyat.Providers.Tests/` — tests de los adaptadores y de lanzar procesos.
- Las dependencias apuntan siempre hacia Core. Nadie referencia a `Udyat.App`.
- Los demás proyectos (`android/`…) se crean en la fase que los necesite, no antes.

## Estilo
- Las vistas las diseña Angel: no cambies el diseño de una vista si la tarea no lo pide.
- Un botón que no se puede usar no se enseña desactivado: se oculta hasta que se pueda, o se usa un interruptor.
- Desde la F1, los textos visibles van en los recursos de idioma (es, en, ca), nunca en el código ni en el XAML.

## Reglas
1. Haz **solo** lo que pide la tarea y toca **solo** los archivos de «Archivos a modificar». Si necesitas tocar otro, para y devuelve `ESTADO: bloqueado` explicando por qué.
2. **No instales ni quites paquetes NuGet** salvo que la tarea lo diga.
3. Código y nombres en inglés; comentarios en español.
4. Los avisos son errores: arréglalos, no los ocultes. Nada de `#pragma warning disable`, `!` para callar un nulo sin motivo, tests desactivados (`Skip`) ni código muerto.
5. **Nunca abras archivos de credenciales** de las IAs (`auth.json`, `.credentials.json`, `oauth_creds.json`…), ni uses sus tokens o cookies, ni pidas iniciar sesión en ellas.
   No cambies la configuración de una IA salvo la conexión con Antigravity, y solo si el usuario la activa.
6. **Nunca inventes un dato.** Cada cifra lleva su origen (oficial, estimada o antigua). Si un límite no se conoce, se dice.
7. Los títulos y el contenido de las conversaciones no se guardan ni se escriben en logs. El título de una sesión solo se enseña, y de los registros de Claude solo se saca el nombre del modelo.
8. Las respuestas de los comandos pueden cambiar de formato: si falta un campo, el adaptador lo trata como desconocido y la app sigue funcionando.
9. Antes de terminar, ejecuta `dotnet build` y `dotnet test` una sola vez; si fallan, corrige y repite.
10. No hagas commits ni peticiones a internet.
11. Nada sensible en el repo: rutas locales, nombres de máquina o de usuario del sistema, credenciales ni informes reales. Los datos de los tests son inventados.

## Respuesta final
Termina SIEMPRE con este bloque exacto:

```
ESTADO: hecho | bloqueado
ARCHIVOS: <lista de archivos creados/modificados>
TESTS: <resultado de dotnet build y dotnet test>
NOTAS: <dudas, decisiones tomadas o motivo del bloqueo; "ninguna" si no hay>
```
