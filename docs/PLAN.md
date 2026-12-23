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

### F1 — Detección y uso (estado: hecha)
Datos reales de cada IA (sonda del 2026-12-23):

| IA | Límite | Reinicio | De dónde sale | Avisos |
|----|--------|----------|---------------|--------|
| Antigravity 1.6.3 | Oficial: lo que queda, semanal y de 5 h, por grupo de modelos | Sí, cuando se empieza a gastar (antes no la da o da «ahora + 5 h») | `agy usage --json` | El JSON no está documentado y puede cambiar |
| Claude Code 2.1.353 | Oficial: lo gastado, semanal y de 5 h | Sí | `claude -p "/usage" --output-format json` | No gasta. Es texto pensado para personas: puede cambiar |
| OpenCode 2.6 | No lo da | — | `opencode stats --json` | Solo tokens y sesiones |

También están instalados Copilot CLI y Ollama; quedan para más adelante. WSL: la distribución por defecto puede ser `docker-desktop`, que no tiene bash; en la F2 hay que preguntar a cada distribución por su nombre.

| Paso | Título | Ejecutor | Estado | Criterio de aceptación |
|------|--------|----------|--------|------------------------|
| F1-01 | Ejecutar la sonda en el PC y decidir qué se puede prometer de cada IA | Angel y Claude | hecho | Tabla de datos reales por IA en este plan |
| F1-02 | Modelos de Core: IA, bolsa de límite (varias IAs pueden compartirla), ventana y calidad del dato | Claude | hecho | Tests pasan |
| F1-03 | Lanzar comandos con tiempo máximo y detectar qué está instalado de verdad (una carpeta sola no cuenta) | Claude | hecho | Tests con un lanzador falso pasan |
| F1-04 | Adaptador de Antigravity | Claude | hecho | Tests con respuestas inventadas; coincide con `agy usage` |
| F1-05 | Adaptador de Claude con `/usage`, sin tocar la configuración del usuario | Claude | hecho | Coincide con `/usage` |
| F1-06 | Adaptador de OpenCode 2 | Claude | hecho | Tokens y número de sesiones de 7 días; límite «desconocido» |
| F1-07 | Idiomas (es, en, ca, según el de Windows) y ventana provisional con una tarjeta por bolsa | Claude | hecho | Se ven las tres IAs |
| F1-99 | Prueba manual | Angel | hecho | Las cifras coinciden con las de cada IA |
| F1-EX | Examen de la fase 1 | Angel | hecho | Resultado en el baúl; repaso práctico en Rider hecho antes de la F2 |

### F2 — En vivo y sesiones (estado: en curso)
Se hace paso a paso: Claude explica la idea, programa el paso y espera a que Angel lo vea claro antes de seguir.

| Paso | Título | Ejecutor | Estado | Criterio de aceptación |
|------|--------|----------|--------|------------------------|
| F2-01 | Refresco automático cada 5 minutos. Si una consulta falla, se queda la última lectura buena con su hora | Claude | hecho | Tests pasan; la hora de las tarjetas avanza sola |
| F2-02 | Modelo de sesión en Core: IA, estado (trabajando, esperando, inactiva, fallida, terminada), modelo, proyecto y desde cuándo | Claude | pendiente | Tests pasan |
| F2-03 | Sesiones de Claude Code (`claude agents --json`). No da el modelo: hay que ver de dónde sacarlo | Claude | pendiente | Coincide con las sesiones abiertas |
| F2-04 | Sesiones de OpenCode (`opencode api session.list`, que las da de todos los proyectos) | Claude | pendiente | Coincide con las sesiones guardadas |
| F2-05 | Sesiones de Antigravity (`agy conversations list`). Primero, ver qué da | Claude | pendiente | Lo que dé, o «no disponible» |
| F2-06 | Lista de sesiones en la ventana, con las que te necesitan arriba | Claude | pendiente | Se ven las sesiones de prueba |
| F2-EXa | Examen a mitad de fase | Angel | pendiente | Resultado en el baúl |
| F2-07 | Actualizaciones pendientes de cada IA | Claude | pendiente | Avisa si hay una versión nueva |
| F2-08 | IAs instaladas dentro de WSL, distribución a distribución y sin contar la de Docker | Claude | pendiente | Aparecen las de Ubuntu |
| F2-09 | Agentes locales añadidos a mano: nombre y comando o proceso | Claude | pendiente | Se guardan y se ve si están en marcha |
| F2-99 | Prueba manual | Angel | pendiente | Todo lo anterior funciona en el PC |
| F2-EX | Examen de la fase 2 | Angel | pendiente | Resultado en el baúl |

### Fases siguientes (los pasos se detallan al empezarlas)
- **F3 — Ritmo y estadísticas:** historial, predicción de cuándo se acaba, «¿Con cuál sigo?» y avisos.
- **F4 — Interfaz:** diseño de Angel, widget de la barra de tareas, panel rápido, elegir idioma y elegir entre ver lo gastado o lo que queda.
- **F5 — Móvil:** app en Kotlin, emparejado por QR y widget en la red de casa. Examen a mitad y final.
- **F6 — Publicación:** instalador, APK y 0.1.0. Acceso fuera de casa con datos cifrados, si da tiempo.

Con la F2 terminada, la app ya se puede usar a diario.

## Registro
- 2026-12-23: repaso práctico hecho. Empieza la F2. F2-01: cinco minutos entre consultas, porque las IAs también limitan cuántas veces se les pregunta por el uso.
- 2026-12-23: F1-99 superada. La prueba enseñó que el reinicio de Antigravity con el límite entero no es real: se deja vacío.
- 2026-12-23: F1-05: `/usage` funciona sin abrir Claude Code y no gasta, así que no hace falta la barra de estado. Se llama con `--safe-mode` (sin hooks ni conectores) y `--no-session-persistence` (sin dejar sesiones en el historial). F1-07: ventana provisional; se actualiza al abrir y con el botón.
- 2026-12-23: sonda ejecutada. F1-04: el reinicio de una ventana puede faltar. F1-06: OpenCode no da límite, así que la bolsa lleva lo gastado; la lista de sesiones pasa a la F2, porque OpenCode solo la da por proyecto.
- 2026-12-23: F0 cerrada (CI en verde y examen). F1-02: una bolsa sin ventanas es un límite desconocido, y la calidad del dato (oficial, estimado, antiguo, desconocido) se calcula al enseñarlo. F1-03: una IA está instalada si su comando contesta a `--version`; una carpeta sola no cuenta.
- 2026-12-23: idea, nombre (Udyat, el Ojo de Horus) y plan por fases. Estructura de la F0 con las mismas versiones que Drydock. `Udyat.Data` y `android/` se crearán cuando hagan falta.
