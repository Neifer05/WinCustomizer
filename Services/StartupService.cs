using Microsoft.Win32;

public class StartupService
{
    // Ruta del registro donde Windows guarda los programas que arrancan al iniciar sesión
    private const string RunKey = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Run";

    private const string AppName = "WinCustomizer";

    // Añade la app al arranque de Windows
    public static void Enable()
    {
        // Abre la clave con permiso de escritura
        // añadido "!" para indicar que no será null
        using var key = Registry.CurrentUser.OpenSubKey(RunKey, writable: true)!;

        // Guarda la ruta del .exe entre comillas + el argumento --silent
        key.SetValue(AppName, $"\"{Environment.ProcessPath}\" --silent");
    }

    // Quita la app del arranque de Windows
    public static void Disable()
    {
        using var key = Registry.CurrentUser.OpenSubKey(RunKey, writable: true)!;

        // Borra la entrada; si no existe, no da error
        key.DeleteValue(AppName, throwOnMissingValue: false);
    }

    // Comprueba si la app ya está en el arranque de Windows
    public static bool IsEnabled()
    {
        using var key = Registry.CurrentUser.OpenSubKey(RunKey);

        // Si la clave existe y tiene nuestro valor, devuelve true
        return key?.GetValue(AppName) != null;
    }
}