using System.ComponentModel;
using System.Windows;

namespace WinCustomizer
{
    public partial class MainWindow : Window
    {
        // Evita escribir en el registro mientras se sincroniza el estado inicial del checkbox
        private bool _initializing;

        public MainWindow()
        {
            // Construye la interfaz a partir del archivo XAML
            InitializeComponent();

            // Al abrir, el checkbox refleja si el arranque con Windows está activado
            _initializing = true;
            StartupCheck.IsChecked = StartupService.IsEnabled();
            _initializing = false;
        }

        // Se ejecuta cuando el usuario marca o desmarca el checkbox
        private void StartupCheck_Changed(object sender, RoutedEventArgs e)
        {
            if (_initializing)
                return;

            if (StartupCheck.IsChecked == true)
                StartupService.Enable();    // marcado: añadir al arranque
            else
                StartupService.Disable();   // desmarcado: quitar del arranque
        }

        // Se ejecuta cuando el usuario pulsa la X de la ventana
        protected override void OnClosing(CancelEventArgs e)
        {
            e.Cancel = true;   // cancela el cierre
            Hide();            // solo oculta la ventana
        }
    }
}