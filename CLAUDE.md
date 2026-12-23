# CLAUDE.md — Udyat

Reglas de código y estructura: ver `AGENTS.md`. Plan y estado: `docs/PLAN.md`.

## Al empezar y al acabar una sesión
- La memoria de los chats no llega a todos los sitios desde los que se trabaja: lo que cuenta es lo que esté en `docs/PLAN.md` y en la nota «Udyat» del baúl (`003-Proyectos/002-Apps_Windows/Udyat/`). Léelos al empezar y ponlos al día al acabar (skill `actualizar-boveda`).

## Flujo de trabajo
- Claude hace los pasos y Angel decide, revisa y diseña la interfaz. Los pasos marcados `opencode` se delegan (skill `delegar-opencode`) y se validan (skill `validador`).
- Los pasos de cada fase están en la tabla de `docs/PLAN.md` y se detallan al empezarla.
- Claude explica cada paso con código de Udyat y hace dos preguntas al terminarlo, salvo que Angel pida la fase entera; entonces lo explica todo al final.
- Exámenes: al cerrar cada fase, y a mitad de la F5, 6–10 preguntas (aprobado con 80 %). Lo fallado vuelve a salir en el siguiente. Los resultados van a la carpeta `Examenes/` del proyecto en el baúl.
- Angel compila, pasa los tests y ejecuta con los botones de Rider, no por terminal: explícale los pasos en Rider. La terminal solo la usa para git.
- Reparto con otras IAs: **de momento Claude no delega nada**. Cuando Angel avise, Antigravity escribirá código y hará las lecturas, y Claude pensará, organizará y validará. Si Antigravity agota su límite, Claude hace su parte hasta el reinicio.
- Commits: Claude hace un commit por paso (`<ID>: <resumen>`) con Angel como autor. Desde la F2 va como coautor (`Co-authored-by: Claude <noreply@anthropic.com>`). El push lo hace Claude si tiene acceso; si no, Angel.
- `.github/` está protegido para Claude cuando trabaja en remoto: esos archivos los pega Angel.
- Baúl: lo hecho y lo pendiente está en la tarea «Desarrollar Udyat» (`002-Tareas/Desglosadas/`). Para mover o borrar notas se usa Google Drive, nunca el disco del PC.
