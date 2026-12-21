using Hardcodet.Wpf.TaskbarNotification;
using System.Windows;
using System.Windows.Controls;

namespace WinCustomizer
{
    public partial class App : Application
    {
        private TaskbarIcon? _trayIcon;
        private Mutex? _mutex;
        private MainWindow? _mainWindow;

        protected override void OnStartup(StartupEventArgs e)
        {
            // Evitar diplucados
            _mutex = new Mutex(true, "WinCustomizer", out bool isNew);
            if (!isNew)
            {
                Shutdown();
                return;
            }

            base.OnStartup(e);

            _mainWindow = new MainWindow();

            // icono bandeja
            var iconStream = GetResourceStream(
                new Uri("pack://application:,,,/Resources/app.ico")).Stream;

            _trayIcon = new TaskbarIcon
            {
                Icon = new System.Drawing.Icon(iconStream),
                ToolTipText = "WinCustomizer",
                ContextMenu = BuildMenu()
            };
            _trayIcon.TrayMouseDoubleClick += (_, _) => ShowMainWindow();

            // Si arranca con windows (--silent), no se muestra la ventana
            bool silent = e.Args.Contains("--silent");
            if (!silent)
                ShowMainWindow();

        }

        private ContextMenu BuildMenu()
        {
            var menu = new ContextMenu();
            var open = new MenuItem { Header = "Abrir" };
            open.Click += (_, _) => ShowMainWindow();

            var exit = new MenuItem { Header = "Salir" };
            exit.Click += (_, _) => Shutdown();

            menu.Items.Add(open);
            menu.Items.Add(new Separator());
            menu.Items.Add(exit);
            return menu;
        }

        private void ShowMainWindow()
        {
            _mainWindow!.Show();
            _mainWindow.WindowState = WindowState.Normal;
            _mainWindow.Activate();
        }

        public void ExitApp()
        {
            _trayIcon?.Dispose();
            _mutex?.ReleaseMutex();
            Shutdown();
        }
    }
}
