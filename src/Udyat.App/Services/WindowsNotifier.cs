using Microsoft.Win32;
using Udyat.Core.Alerts;
using Windows.UI.Notifications;

namespace Udyat.App.Services;

/// <summary>
/// Avisos del centro de notificaciones de Windows. Una app sin paquete MSIX tiene que registrar antes un
/// identificador con su nombre en el registro del usuario.
/// </summary>
public sealed class WindowsNotifier : INotifier
{
    /// <summary>Identificador de Udyat para Windows. El desinstalador (F8) tendrá que borrar su clave.</summary>
    private const string AppId = "Neko0770.Udyat";

    private bool _isRegistered;

    public void Show(string title, string message)
    {
        try
        {
            Register();

            var content = ToastNotificationManager.GetTemplateContent(ToastTemplateType.ToastText02);
            var texts = content.GetElementsByTagName("text");
            texts[0].AppendChild(content.CreateTextNode(title));
            texts[1].AppendChild(content.CreateTextNode(message));

            ToastNotificationManager.CreateToastNotifier(AppId).Show(new ToastNotification(content));
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            // Avisos bloqueados en Windows: no pasa nada, lo mismo se ve en la ventana
        }
    }

    private void Register()
    {
        if (!_isRegistered)
        {
            using var key = Registry.CurrentUser.CreateSubKey($@"Software\Classes\AppUserModelId\{AppId}");
            key.SetValue("DisplayName", "Udyat");
            _isRegistered = true;
        }
    }
}
