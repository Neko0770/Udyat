# PLAN — Udyat

## Objetivo
App de escritorio para Windows 10/11 que detecta sola las IAs instaladas y muestra cuánto uso queda, cuándo se reinicia, a qué ritmo se gasta y qué hace cada sesión, con un widget de Android emparejado por QR. Terminado = versión 0.1.0 publicada en GitHub, con instalador y APK.

## Entorno y restricciones
- Entorno: Windows (Rider). Detecta también herramientas dentro de WSL.
- Stack: C# con .NET 11 · Avalonia 12 con MVVM · xUnit · GitHub Actions. Más adelante, SQLite (F3) y Kotlin (F5).
- Primeras IAs: Claude, Antigravity y OpenCode.
- Restricciones:
  - Solo lectura, con una excepción: si el usuario activa el interruptor, Udyat añade su barra de estado a la configuración de agy, y la quita al desconectar. Usa los comandos oficiales y los registros locales; nunca credenciales, tokens ni cookies.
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

### F2 — En vivo y sesiones (estado: hecha)
Datos de sesiones de cada IA:

| IA | De dónde salen | Qué da | Qué no da |
|----|----------------|--------|-----------|
| Claude Code | `claude agents --json --all`; el modelo, del registro local de la sesión | Estado, si te necesita, título, proyecto y modelo | El modelo de las de WSL |
| OpenCode 2 | `opencode api session.list --standalone` | Estado, título, proyecto y modelo, de todos los proyectos | Si espera un permiso: sale como «trabajando» |
| Antigravity | `agy conversations list` (texto) y, si el usuario la conecta, su barra de estado | Cuáles están abiertas y su título. Conectada: también estado, si te necesita, proyecto y modelo | Sin conectar, todo lo demás. Las de WSL no se conectan |

| Paso | Título | Ejecutor | Estado | Criterio de aceptación |
|------|--------|----------|--------|------------------------|
| F2-01 | Refresco automático: límites cada 5 minutos y sesiones cada minuto. Si falla un límite, se queda la última lectura buena con su hora | Claude | hecho | Tests pasan; la hora de las tarjetas avanza sola |
| F2-02 | Modelo de sesión en Core y lector que pone primero las que te necesitan | Claude | hecho | Tests pasan |
| F2-03 | Sesiones de Claude Code con su modelo | Claude | hecho | Coincide con las sesiones abiertas |
| F2-04 | Sesiones de OpenCode de todos los proyectos | Claude | hecho | Coincide con las sesiones guardadas |
| F2-05 | Conversaciones abiertas de Antigravity | Claude | hecho | Salen las que estén abiertas |
| F2-06 | Pestañas en la ventana provisional: límites, sesiones y agentes locales | Claude | hecho | Se ven las sesiones de prueba |
| F2-07 | Aviso de versiones nuevas (npm y GitHub, cada 6 horas) | Claude | hecho | Avisa si hay una versión nueva |
| F2-08 | IAs instaladas dentro de WSL, solo en las distribuciones en marcha y sin las de Docker | Claude | hecho | Con Ubuntu abierta, aparecen las suyas |
| F2-09 | Agentes locales añadidos a mano: nombre y proceso o puerto | Claude | hecho | Se guardan y se ve si están en marcha |
| F2-99 | Prueba manual | Angel | hecho | Todo lo anterior funciona en el PC |
| F2-10 | Interruptor para conectar la barra de estado de Antigravity, con su explicación | Claude | hecho | Se ven estado, proyecto y modelo; al desconectar, la configuración de agy queda como estaba |
| F2-11 | Más rápido: se pregunta a todas las IAs a la vez y cada una se enseña en cuanto contesta | Claude | hecho | Las rápidas no esperan a la más lenta |
| F2-12 | Prueba manual de F2-10 y F2-11 | Angel | hecho | Funcionan en el PC |
| F2-EX | Examen de la fase 2 (incluye el de mitad de fase): 6/8, repaso práctico en Rider antes de la F3 | Angel | hecho | Resultado en el baúl |

### F3 — Ritmo y estadísticas (estado: falta la prueba manual y el examen)

| Paso | Título | Ejecutor | Estado | Criterio de aceptación |
|------|--------|----------|--------|------------------------|
| F3-01 | Historial de los límites en SQLite (`Udyat.Data`), medio año como mucho. Al abrir se enseña la última lectura | Claude | hecho | Al abrir hay datos antes de que contesten las IAs |
| F3-02 | Ritmo de cada ventana: cuándo se acaba o cuánto sobra, con la media desde que empezó | Claude | hecho | Tests pasan |
| F3-03 | Estadísticas: gastado cada día de la última semana y lo que se pierde sin usar en cada reinicio | Claude | hecho | Tests pasan |
| F3-04 | «¿Con cuál sigo?»: la bolsa a la que más le sobra para el tiempo que le falta | Claude | hecho | Tests pasan |
| F3-05 | Avisos de Windows con interruptor: sesión que te necesita, límite al 20 % y límite que vuelve | Claude | hecho | Salen en el centro de notificaciones |
| F3-06 | Lo anterior en la ventana provisional | Claude | hecho | Se ve en los tres idiomas |
| F3-07 | Las correcciones pequeñas de una IA no cuentan como reinicio, ni en las estadísticas ni en los avisos | Claude | hecho | Tests pasan |
| F3-99 | Prueba manual | Angel | pendiente | Todo lo anterior funciona en el PC |
| F3-EX | Examen de la fase 3 | Angel | pendiente | Resultado en el baúl |

### Fases siguientes (los pasos se detallan al empezarlas)
- **F4 — Interfaz:** diseño de Angel, widget de la barra de tareas, panel rápido, elegir idioma y elegir entre ver lo gastado o lo que queda.
  - **Árbol de agentes por proyecto** (idea de Angel): las sesiones agrupadas por proyecto, y dentro de cada una sus subagentes, con lo que hace cada uno: orquestar, leer, escribir, ejecutar, esperar a otro o esperar un permiso. Primero los datos y después la vista.
  - De dónde saldría (por comprobar con datos reales): Claude guarda un registro por subagente dentro de la carpeta de su sesión; OpenCode dice de qué sesión cuelga cada una (`parentID`); Antigravity manda sus subagentes a la barra de estado.
  - Lo que hace se deduce de la última herramienta usada (leer, editar, ejecutar…). «Depurando» o «corrigiendo» no lo dice ninguna IA: si se enseña, tiene que salir como estimado.
  - Si una IA lanza a otra (Claude a OpenCode, por ejemplo), nadie dice quién manda: como mínimo salen juntas en el mismo proyecto.
- **F5 — Móvil:** app en Kotlin, emparejado por QR y widget en la red de casa. Examen a mitad y final.
- **F6 — Pulir la interfaz:** que PC y móvil se vean bonitos y como una sola app: animaciones, iconos, tema claro y oscuro, estados vacíos y accesibilidad. La F4 deja las pantallas hechas y funcionando; aquí se rematan.
- **F7 — Optimizar:** medir antes y después el arranque, la memoria, el gasto en reposo y la batería del móvil, y mejorar lo que más pese.
- **F8 — Publicación:** instalador, APK y 0.1.0. Acceso fuera de casa con datos cifrados, si da tiempo.

Con la F2 terminada, la app ya se puede usar a diario.

## Registro
- 2026-12-25: F3-07, visto en la prueba de Angel: el porcentaje de Antigravity puede bajar unas décimas sin reiniciarse, y Udyat lo contaba como gasto nuevo. Claude solo da porcentajes enteros: se explica en la pestaña.
- 2026-12-25: F3 entera a petición de Angel. El examen de la F2 fue 6/8; el repaso en Rider queda pendiente. Decisiones:
  - El ritmo es la media desde que empezó la ventana. No sale hasta que ha pasado un 5 %: antes, un solo mensaje daría un disparate.
  - Se recomienda la bolsa a la que más le sobra para el tiempo que le falta, no la que más tiene: lo que no se gasta antes del reinicio se pierde.
  - Lo que sobró en un reinicio solo cuenta si hay una lectura en el último 10 % de la ventana.
  - En el historial solo hay porcentajes y horas, nada de sesiones. Los avisos dicen la IA y el proyecto, no el título de la sesión, porque Windows los guarda.
- 2026-12-25: F2-12 superada: Antigravity ya enseña su información. Angel añade dos fases antes de publicar, F6 (pulir la interfaz) y F7 (optimizar); la publicación pasa a ser la F8.
- 2026-12-25: F2-99 superada. Angel ve poca información de Antigravity y algo de lentitud.
  - F2-10: la barra de estado es la única vía oficial para saber qué hace una conversación. La recibe un programa aparte (`Udyat.AgyStatus`), que solo guarda estado, modelo y nombre del proyecto. Si ya hay otra barra, no se toca. Descartado: leer las bases de datos internas de agy (sin documentar).
  - F2-10: agy lanza el programa con `cmd /c` y falla si la ruta lleva comillas, así que no puede tener espacios. **Para la F8:** el instalador tiene que resolverlo para usuarios con espacios en el nombre.
  - F2-11: las consultas a `claude` salen en su propia lista de sesiones. Se lanzan desde una carpeta propia (`udyat-queries`) para reconocerlas y descartarlas.
  - F2-11: para que se vea algo nada más abrir, en la F3 se enseñará la última lectura guardada en el historial.
- 2026-12-23: Angel pide la F2 entera de una vez, así que los dos exámenes se juntan en uno. Decisiones:
  - Los adaptadores reciben **dónde** preguntar (Windows o una distribución de WSL) en cada lectura. El límite es de la cuenta: si una IA está en los dos sitios, se lee solo en Windows.
  - En WSL solo se mira en las distribuciones en marcha: preguntar en una parada la arrancaría.
  - Si falla la lectura de las sesiones, no se enseña la anterior: un «trabajando» viejo engaña.
  - Las sesiones cerradas desaparecen a las 24 horas.
  - Los agentes locales se comprueban por proceso o puerto, no con un comando: no hay que ejecutar nada cada minuto. Límite: con el proceso `python` no se distingue un agente de otro; ahí se usa el puerto.
- 2026-12-23: repaso práctico hecho. Empieza la F2. F2-01: cinco minutos entre consultas, porque las IAs también limitan cuántas veces se les pregunta por el uso.
- 2026-12-23: F1-99 superada. La prueba enseñó que el reinicio de Antigravity con el límite entero no es real: se deja vacío.
- 2026-12-23: F1-05: `/usage` funciona sin abrir Claude Code y no gasta, así que no hace falta la barra de estado. Se llama con `--safe-mode` (sin hooks ni conectores) y `--no-session-persistence` (sin dejar sesiones en el historial). F1-07: ventana provisional; se actualiza al abrir y con el botón.
- 2026-12-23: sonda ejecutada. F1-04: el reinicio de una ventana puede faltar. F1-06: OpenCode no da límite, así que la bolsa lleva lo gastado; la lista de sesiones pasa a la F2, porque OpenCode solo la da por proyecto.
- 2026-12-23: F0 cerrada (CI en verde y examen). F1-02: una bolsa sin ventanas es un límite desconocido, y la calidad del dato (oficial, estimado, antiguo, desconocido) se calcula al enseñarlo. F1-03: una IA está instalada si su comando contesta a `--version`; una carpeta sola no cuenta.
- 2026-12-23: idea, nombre (Udyat, el Ojo de Horus) y plan por fases. Estructura de la F0 con las mismas versiones que Drydock. `Udyat.Data` y `android/` se crearán cuando hagan falta.
