# CLAUDE.md — Udyat

Reglas de código y estructura: ver `AGENTS.md`. Plan y estado: `docs/PLAN.md`.

## Flujo de trabajo
- Claude hace los pasos y Angel decide, revisa y diseña la interfaz. Los pasos marcados `opencode` se delegan (skill `delegar-opencode`) y se validan (skill `validador`).
- Los pasos de cada fase están en la tabla de `docs/PLAN.md` y se detallan al empezarla.
- Antes de cada paso, Claude explica la idea con código de Udyat; al terminarlo, hace dos preguntas tipo test.
- Exámenes: al cerrar cada fase, y a mitad de la F2 y la F5, 6–10 preguntas (aprobado con 80 %). Lo fallado vuelve a salir en el siguiente. Los resultados van a la carpeta `Examenes/` del proyecto en el baúl.
- Angel compila, pasa los tests y ejecuta con los botones de Rider, no por terminal: explícale los pasos en Rider. La terminal solo la usa para git.
- Commits: Claude hace un commit por paso (`<ID>: <resumen>`) con Angel como autor y sin coautoría hasta la F2. El push lo hace Claude si tiene acceso; si no, Angel.
- `.github/` está protegido para Claude cuando trabaja en remoto: esos archivos los pega Angel.
- Baúl: lo hecho y lo pendiente está en la tarea «Desarrollar Udyat» (`002-Tareas/Desglosadas/`). Para mover o borrar notas se usa Google Drive, nunca el disco del PC.
