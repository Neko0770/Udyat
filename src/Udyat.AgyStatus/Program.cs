using Udyat.Providers.Antigravity;

// Lo lanza Antigravity cada vez que una conversación cambia de estado, y le pasa los datos por la entrada.
// Aquí solo se apunta lo que Udyat enseña. No escribe nada: lo que escribiera saldría en la barra de agy.
AntigravityStatusFolder.ForCurrentUser.Save(Console.OpenStandardInput());
