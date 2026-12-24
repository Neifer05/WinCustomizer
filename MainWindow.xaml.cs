using Microsoft.Win32;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using WinCustomizer.Models;
using WinCustomizer.Services;

namespace WinCustomizer
{
    public partial class MainWindow : Window
    {
        // Evita escribir en el registro mientras se sincroniza el estado inicial del checkbox
        private bool _initializing;

        // Lista de accesos directos anclados que ha detectado el programa
        private List<PinnedItem> _pinnedItems = new List<PinnedItem>();

        public MainWindow()
        {
            // Construye la interfaz a partir del archivo XAML
            InitializeComponent();

            // Al abrir, el checkbox refleja si el arranque con Windows está activado
            _initializing = true;
            StartupCheck.IsChecked = StartupService.IsEnabled();
            _initializing = false;

            // Carga los accesos directos anclados a la barra de tareas
            LoadPinnedItems();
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

        // ============================================================
        // MÓDULO DE ICONOS DE LA BARRA DE TAREAS
        // ============================================================

        // Lee los accesos anclados con TaskbarItemDetector y rellena la lista
        // de tarjetas de la interfaz.
        private void LoadPinnedItems()
        {
            try
            {
                _pinnedItems = TaskbarItemDetector.GetPinnedItems();

                List<TaskbarIconEntry> entries = new List<TaskbarIconEntry>();
                foreach (PinnedItem item in _pinnedItems)
                {
                    TaskbarIconEntry entry = new TaskbarIconEntry();
                    entry.Item = item;
                    entry.Preview = LoadIconPreview(item);
                    entries.Add(entry);
                }

                PinnedItemsList.ItemsSource = entries;
                ApplyAllIconsButton.IsEnabled = entries.Count > 0;
                RestoreIconsButton.IsEnabled = TaskbarIconService.HasBackup();

                if (entries.Count == 0)
                {
                    TaskbarIconsStatus.Text =
                        "No se han encontrado accesos anclados en la barra de tareas.";
                }
                else
                {
                    TaskbarIconsStatus.Text = entries.Count
                        + " accesos anclados detectados. Se pueden cambiar uno a uno o todos a la vez.";
                }
            }
            catch (Exception ex)
            {
                TaskbarIconsStatus.Text = "No se pudieron leer los iconos: " + ex.Message;
                ApplyAllIconsButton.IsEnabled = false;
                RestoreIconsButton.IsEnabled = false;
            }
        }

        // Obtiene la imagen de vista previa del icono de un acceso directo.
        // Se usa System.Drawing.Icon porque sabe leer iconos de .ico, .exe y .lnk.
        private static ImageSource? LoadIconPreview(PinnedItem item)
        {
            try
            {
                // IconLocation suele tener el formato "ruta,indice".
                // Nos quedamos con la ruta de delante de la coma.
                string iconPath = item.IconLocation;
                int commaIndex = iconPath.LastIndexOf(',');
                if (commaIndex >= 0)
                    iconPath = iconPath.Substring(0, commaIndex);

                iconPath = iconPath.Trim().Trim('"');
                iconPath = Environment.ExpandEnvironmentVariables(iconPath);

                System.Drawing.Icon? icon = null;

                // 1. Intentamos leer el icono indicado en IconLocation.
                if (!string.IsNullOrWhiteSpace(iconPath) && File.Exists(iconPath))
                {
                    try
                    {
                        icon = new System.Drawing.Icon(iconPath, 32, 32);
                    }
                    catch
                    {
                        // Algunos .exe no se pueden abrir con el constructor de Icon;
                        // probamos con el método de respaldo de abajo.
                    }

                    if (icon == null)
                    {
                        try
                        {
                            icon = System.Drawing.Icon.ExtractAssociatedIcon(iconPath);
                        }
                        catch
                        {
                            // Seguimos probando con el destino del acceso directo.
                        }
                    }
                }

                // 2. Si no había icono, lo sacamos del programa destino.
                if (icon == null && !string.IsNullOrWhiteSpace(item.TargetPath) && File.Exists(item.TargetPath))
                {
                    try
                    {
                        icon = System.Drawing.Icon.ExtractAssociatedIcon(item.TargetPath);
                    }
                    catch
                    {
                        // Seguimos probando con el propio .lnk.
                    }
                }

                // 3. Último intento: el icono asociado al archivo .lnk.
                if (icon == null && File.Exists(item.LnkPath))
                {
                    try
                    {
                        icon = System.Drawing.Icon.ExtractAssociatedIcon(item.LnkPath);
                    }
                    catch
                    {
                        // Se quedará sin vista previa.
                    }
                }

                if (icon == null)
                    return null;

                using (icon)
                {
                    ImageSource source = Imaging.CreateBitmapSourceFromHIcon(
                        icon.Handle,
                        Int32Rect.Empty,
                        BitmapSizeOptions.FromEmptyOptions());
                    source.Freeze();
                    return source;
                }
            }
            catch
            {
                // Si un icono no se puede leer, se muestra la tarjeta sin imagen.
                return null;
            }
        }

        // Botón "Cambiar icono..." de una tarjeta concreta.
        private void ChangeItemIcon_Click(object sender, RoutedEventArgs e)
        {
            // El Tag del botón guarda la ruta del acceso directo (.lnk).
            Button button = (Button)sender;
            string lnkPath = (string)button.Tag;

            PinnedItem? selectedItem = null;
            foreach (PinnedItem item in _pinnedItems)
            {
                if (item.LnkPath == lnkPath)
                {
                    selectedItem = item;
                    break;
                }
            }

            if (selectedItem == null)
                return;

            string? pngPath = AskForPng("Elegir icono para " + selectedItem.Name);
            if (pngPath == null)
                return;

            try
            {
                TaskbarIconService.ApplyToItem(selectedItem, pngPath);
                LoadPinnedItems();

                MessageBox.Show(
                    this,
                    "Icono actualizado. Si la barra de tareas no lo muestra al instante, "
                    + "reinicia el Explorador de Windows o cierra sesión.",
                    "WinCustomizer",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    this,
                    "No se pudo cambiar el icono:\n" + ex.Message,
                    "WinCustomizer",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        // Botón "Aplicar una imagen a todos".
        private void ApplyAllIcons_Click(object sender, RoutedEventArgs e)
        {
            string? pngPath = AskForPng("Elegir imagen para todos los iconos anclados");
            if (pngPath == null)
                return;

            try
            {
                int updated = TaskbarIconService.ApplyToAll(_pinnedItems, pngPath);
                LoadPinnedItems();

                MessageBox.Show(
                    this,
                    "Se han actualizado " + updated + " iconos. Si la barra de tareas no los muestra al instante, "
                    + "reinicia el Explorador de Windows o cierra sesión.",
                    "WinCustomizer",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    this,
                    "No se pudo aplicar la imagen:\n" + ex.Message,
                    "WinCustomizer",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        // Botón "Restaurar originales".
        private void RestoreIcons_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                int restored = TaskbarIconService.RestoreAll();
                LoadPinnedItems();

                string message = restored == 0
                    ? "No había iconos personalizados que restaurar."
                    : "Se han restaurado " + restored + " iconos originales.";

                MessageBox.Show(
                    this,
                    message,
                    "WinCustomizer",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    this,
                    "No se pudieron restaurar los iconos:\n" + ex.Message,
                    "WinCustomizer",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        // Abre el diálogo para elegir un archivo PNG.
        // Devuelve null si el usuario cancela.
        private string? AskForPng(string title)
        {
            OpenFileDialog dialog = new OpenFileDialog();
            dialog.Title = title;
            dialog.Filter = "Imágenes PNG (*.png)|*.png";
            dialog.CheckFileExists = true;
            dialog.Multiselect = false;

            bool? result = dialog.ShowDialog(this);
            if (result == true)
                return dialog.FileName;

            return null;
        }
    }
}
