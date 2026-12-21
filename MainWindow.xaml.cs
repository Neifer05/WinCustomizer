using System.ComponentModel;
using System.Windows;


namespace WinCustomizer
{

    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
            StartupCheck.IsChecked = StartupService.IsEnabled();
        }

        private void StartupCheck_Changed(object sender, RoutedEventArgs e)
        {
            if (StartupCheck.IsChecked == true) StartupService.Enable();
            else StartupService.Disable();
        }

        protected override void OnClosing(CancelEventArgs e)
        {
            e.Cancel = true;   // no cerrar
            Hide();            // solo ocultar
        }
    }
}