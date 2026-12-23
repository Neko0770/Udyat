# PLAN — Udyat

## Objetivo
App de escritorio para Windows 10/11 que detecta sola las IAs instaladas y muestra cuánto uso queda, cuándo se reinicia, a qué ritmo se gasta y qué hace cada sesión, con un widget de Android emparejado por QR. Terminado = versión 0.1.0 publicada en GitHub, con instalador y APK.

## Entorno y restricciones
- Entorno: Windows (Rider). Detecta también herramientas dentro de WSL.
- Stack: C# con .NET 11 · Avalonia 12 con MVVM · xUnit · GitHub Actions. Más adelante, SQLite (F3) y Kotlin (F5).
- Primeras IAs: Claude, Antigravity y OpenCode.
- Restricciones:
  - Solo lectura. Usa los comandos oficiales y los registros locales; nunca credenciales, tokens ni cookies.
  - No ofrece iniciar sesión en ninguna IA: las condiciones de Anthropic lo prohíben y las de Google son un riesgo para la cuenta.
  - Ningún dato inventado: cada cifra es oficial, estimada o antigua, y si un límite no se conoce, se dice.
  - Los títulos y el contenido de las conversaciones no se guardan.
  - La interfaz la diseña Angel.

## Fuera de alcance
- Chatear con las IAs o lanzarles tareas.
- Parar o reanudar sesiones (se decidirá después de la 0.1.0).
- macOS, Linux y iPhone.
- Telemetría.

## Fases

### F0 — Estructura del proyecto (estado: hecha)
| Paso | Título | Ejecutor | Estado | Criterio de aceptación |
|------|--------|----------|--------|------------------------|
| F0-01 | Repo público con GPL-3.0 y `.gitignore` | Angel | hecho | Repo en GitHub y clonado |
| F0-02 | Solución `Udyat.slnx` con Core, Providers, App y Core.Tests, y sus referencias | Claude | hecho | Las dependencias apuntan hacia Core |
| F0-03 | Ajustes comunes y `.validar` (Claude), CI y Dependabot (los pega Angel) | Claude y Angel | hecho | Archivos en el repo |
| F0-04 | README, `AGENTS.md`, `CLAUDE.md` y este plan | Claude | hecho | Archivos en el repo |
| F0-99 | Prueba manual en Rider: compila, pasan los tests y se abre la ventana; push y CI en verde | Angel | hecho | CI en verde en GitHub |
| F0-EX | Examen de la fase 0 | Angel | hecho | Resultado en el baúl; lo fallado vuelve a salir en F1-EX |

### F1 — Detección y uso (estado: en curso)
F1-02 y F1-03 no dependen de la sonda y se hacen antes. Los adaptadores (F1-04 a F1-06) sí la necesitan.

| Paso | Título | Ejecutor | Estado | Criterio de aceptación |
|------|--------|----------|--------|------------------------|
| F1-01 | Ejecutar la sonda en el PC y decidir qué se puede prometer de cada IA | Angel y Claude | pendiente | Tabla de datos reales por IA en este plan |
| F1-02 | Modelos de Core: IA, bolsa de límite (varias IAs pueden compartirla), ventana y calidad del dato | Claude | hecho | Tests pasan |
| F1-03 | Lanzar comandos con tiempo máximo y detectar qué está instalado de verdad (una carpeta sola no cuenta) | Claude | pendiente | Tests con un lanzador falso pasan |
| F1-04 | Adaptador de Antigravity | Claude | pendiente | Tests con respuestas inventadas; coincide con `agy usage` |
| F1-05 | Adaptador de Claude. Usa su barra de estado: hay que decidir cómo convivir con una que ya exista | Claude | pendiente | Coincide con `/usage` |
| F1-06 | Adaptador de OpenCode | Claude | pendiente | Tokens y sesiones; límite «desconocido» si no lo da |
| F1-07 | Idiomas (es, en, ca) y ventana provisional con una tarjeta por bolsa | Claude | pendiente | Se ven las tres IAs |
| F1-99 | Prueba manual | Angel | pendiente | Las cifras coinciden con las de cada IA |
| F1-EX | Examen de la fase 1 | Angel | pendiente | Resultado en el baúl |

### Fases siguientes (los pasos se detallan al empezarlas)
- **F2 — En vivo y sesiones:** refresco automático, sesiones con su estado y modelo, actualizaciones pendientes, WSL y agentes locales añadidos a mano. Examen a mitad y final.
- **F3 — Ritmo y estadísticas:** historial, predicción de cuándo se acaba, «¿Con cuál sigo?» y avisos.
- **F4 — Interfaz:** diseño de Angel, widget de la barra de tareas y panel rápido.
- **F5 — Móvil:** app en Kotlin, emparejado por QR y widget en la red de casa. Examen a mitad y final.
- **F6 — Publicación:** instalador, APK y 0.1.0. Acceso fuera de casa con datos cifrados, si da tiempo.

Con la F2 terminada, la app ya se puede usar a diario.

## Registro
- 2026-12-23: F0 cerrada (CI en verde y examen). F1-02: una bolsa sin ventanas es un límite desconocido, y la calidad del dato (oficial, estimado, antiguo, desconocido) se calcula al enseñarlo. F1-03: una IA está instalada si su comando contesta a `--version`; una carpeta sola no cuenta.
- 2026-12-23: idea, nombre (Udyat, el Ojo de Horus) y plan por fases. Estructura de la F0 con las mismas versiones que Drydock. `Udyat.Data` y `android/` se crearán cuando hagan falta.
