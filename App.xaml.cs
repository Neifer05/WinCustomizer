using Hardcodet.Wpf.TaskbarNotification;
using System.Windows;
using System.Windows.Controls;

namespace WinCustomizer
{
    public partial class App : Application
    {
        private TaskbarIcon? _trayIcon;     // icono de la bandeja del sistema
        private Mutex? _mutex;              // candado para evitar abrir la app dos veces
        private MainWindow? _mainWindow;    // ventana principal

        // Se ejecuta al arrancar la app ("main")
        protected override void OnStartup(StartupEventArgs e)
        {
            // Crea un candado con nombre; si ya existe, es que la app ya está abierta
            _mutex = new Mutex(true, "WinCustomizer", out bool isNew);
            if (!isNew)
            {
                Shutdown();   // cierre de la segunda copia
                return;
            }

            base.OnStartup(e);

            // Creamos la ventana, pero todavía no la mostramos
            _mainWindow = new MainWindow();

            // Cargamos el icono desde los recursos incrustados en el programa
            var iconStream = GetResourceStream(
                new Uri("pack://application:,,,/Resources/app.ico")).Stream;

            // icono de la bandeja
            _trayIcon = new TaskbarIcon
            {
                Icon = new System.Drawing.Icon(iconStream),
                ToolTipText = "WinCustomizer",   // texto al pasar el ratón
                ContextMenu = BuildMenu()        // menú del clic derecho
            };

            // Doble clic en el icono: abrir la ventana
            _trayIcon.TrayMouseDoubleClick += (_, _) => ShowMainWindow();

            // Si Windows arranca con --silent, no muestra la ventana
            bool silent = e.Args.Contains("--silent");
            if (!silent)
                ShowMainWindow();
        }

        // Crea el menú del clic derecho del icono
        private ContextMenu BuildMenu()
        {
            var menu = new ContextMenu();

            var open = new MenuItem { Header = "Abrir" };
            open.Click += (_, _) => ShowMainWindow();

            var exit = new MenuItem { Header = "Salir" };
            exit.Click += (_, _) => ExitApp();

            menu.Items.Add(open);
            menu.Items.Add(new Separator());
            menu.Items.Add(exit);
            return menu;
        }

        // Muestra la ventana y la trae al frente
        private void ShowMainWindow()
        {
            _mainWindow!.Show();                         // mostrarla si estaba oculta
            _mainWindow.WindowState = WindowState.Normal; // restaurarla si estaba minimizada
            _mainWindow.Activate();                      // ponerla delante
        }

        // Cierra la app por completo
        public void ExitApp()
        {
            _trayIcon?.Dispose();       // elimina el icono de la bandeja
            _mutex?.ReleaseMutex();     // libera el candado
            Shutdown();                 // termina el programa
        }
    }
}