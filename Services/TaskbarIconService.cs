using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace WinCustomizer.Services
{
    // Servicio que aplica y restaura iconos personalizados en los accesos
    // directos anclados a la barra de tareas.
    //
    // Un acceso directo (.lnk) de Windows no puede apuntar
    // directamente a un .png. IconLocation tiene que apuntar
    // a un .ico. Por eso se convierte el PNG
    // elegido a un archivo .ico antes de modificar el acceso directo.
    public static class TaskbarIconService
    {
        private const uint SHCNE_ASSOCCHANGED = 0x08000000;
        private const uint SHCNF_IDLIST = 0x0000;

        [DllImport("shell32.dll")]
        private static extern void SHChangeNotify(uint wEventId, uint uFlags, IntPtr dwItem1, IntPtr dwItem2);

        // Carpeta donde guarda los .ico creados a partir de los PNG
        private static readonly string IconsFolder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            @"WinCustomizer\Icons\Taskbar");

        // Archivo JSON donde guarda el IconLocation original de cada acceso
        // directo modificado, para poder restaurarlo más tarde.
        private static readonly string BackupFilePath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            @"WinCustomizer\taskbar-icons-backup.json");

        // Comprueba si hay algún icono modificado guardado para restaurar.
        public static bool HasBackup()
        {
            return File.Exists(BackupFilePath);
        }

        // Cambia el icono de un solo acceso directo anclado.
        public static void ApplyToItem(PinnedItem item, string pngPath)
        {
            byte[] icoBytes = ConvertPngToIco(pngPath);
            Dictionary<string, string> backup = LoadBackup();
            ApplyIcoBytesToItem(item, icoBytes, backup);
            RefreshShellIcons();
        }

        // Aplica la misma imagen PNG a todos los accesos directos anclados.
        // Devuelve cuántos se han modificado.
        public static int ApplyToAll(List<PinnedItem> items, string pngPath)
        {
            // Convierte la imagen una sola vez y la reutiliza para todos.
            byte[] icoBytes = ConvertPngToIco(pngPath);
            Dictionary<string, string> backup = LoadBackup();
            int applied = 0;

            foreach (PinnedItem item in items)
            {
                if (!File.Exists(item.LnkPath))
                    continue;

                ApplyIcoBytesToItem(item, icoBytes, backup);
                applied++;
            }

            RefreshShellIcons();
            return applied;
        }

        // Restaura el icono original de todos los accesos directos modificados.
        // Devuelve cuántos se han restaurado.
        public static int RestoreAll()
        {
            Dictionary<string, string> backup = LoadBackup();
            int restored = 0;

            foreach (KeyValuePair<string, string> entry in backup)
            {
                if (!File.Exists(entry.Key))
                    continue;

                SetShortcutIcon(entry.Key, entry.Value);
                restored++;
            }

            if (File.Exists(BackupFilePath))
                File.Delete(BackupFilePath);

            // Borra los .ico personalizados que habíamos generado.
            try
            {
                if (Directory.Exists(IconsFolder))
                    Directory.Delete(IconsFolder, recursive: true);
            }
            catch (IOException)
            {
                // Si Windows tiene algún archivo en uso, no pasa nada:
                // los iconos originales ya están restaurados.
            }

            RefreshShellIcons();
            return restored;
        }

        // Aplica unos bytes de .ico a un acceso directo concreto.
        private static void ApplyIcoBytesToItem(
            PinnedItem item,
            byte[] icoBytes,
            Dictionary<string, string> backup)
        {
            // 1. Guarda el IconLocation original la primera vez que toca
            //    este acceso directo. Si ya estaba guardado, no lo pisa
            if (!backup.ContainsKey(item.LnkPath))
            {
                backup[item.LnkPath] = item.IconLocation;
                SaveBackup(backup);
            }

            // 2. Creamos la carpeta de iconos y escribimos el .ico con un nombre
            //    basado en el nombre del acceso directo (ej.: Brave_custom.ico).
            Directory.CreateDirectory(IconsFolder);

            string safeName = MakeSafeFileName(item.Name);
            string icoPath = Path.Combine(IconsFolder, safeName + "_custom.ico");
            File.WriteAllBytes(icoPath, icoBytes);

            // 3. Apunta el acceso directo al nuevo .ico (índice 0).
            SetShortcutIcon(item.LnkPath, icoPath + ",0");

            // 4. Actualiza también el objeto en memoria para que la interfaz
            //    pueda recargar la vista previa.
            item.IconLocation = icoPath + ",0";
        }

        // Modifica la propiedad IconLocation de un archivo .lnk usando el
        // mismo objeto COM WScript.Shell que usa TaskbarItemDetector.
        private static void SetShortcutIcon(string lnkPath, string iconLocation)
        {
            Type? shellType = Type.GetTypeFromProgID("WScript.Shell");
            if (shellType == null)
                throw new InvalidOperationException("No se encontró el objeto WScript.Shell de Windows.");

            dynamic shell = Activator.CreateInstance(shellType)!;
            dynamic shortcut = shell.CreateShortcut(lnkPath);
            shortcut.IconLocation = iconLocation;
            shortcut.Save();
        }

        // Avisa al Explorador de Windows de que los iconos han cambiado.
        // Si la barra de tareas tarda en actualizarse, hay que reiniciar
        // el Explorador o cerrar sesión.
        private static void RefreshShellIcons()
        {
            SHChangeNotify(SHCNE_ASSOCCHANGED, SHCNF_IDLIST, IntPtr.Zero, IntPtr.Zero);
        }

        private static Dictionary<string, string> LoadBackup()
        {
            if (!File.Exists(BackupFilePath))
                return new Dictionary<string, string>();

            try
            {
                string json = File.ReadAllText(BackupFilePath);
                Dictionary<string, string>? backup =
                    JsonSerializer.Deserialize<Dictionary<string, string>>(json);
                return backup ?? new Dictionary<string, string>();
            }
            catch (JsonException)
            {
                // Si el archivo se corrompió, empezamos de cero.
                return new Dictionary<string, string>();
            }
        }

        private static void SaveBackup(Dictionary<string, string> backup)
        {
            string? folder = Path.GetDirectoryName(BackupFilePath);
            if (!string.IsNullOrEmpty(folder))
                Directory.CreateDirectory(folder);

            string json = JsonSerializer.Serialize(
                backup,
                new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(BackupFilePath, json);
        }

        private static string MakeSafeFileName(string name)
        {
            string safe = name;
            foreach (char invalidChar in Path.GetInvalidFileNameChars())
                safe = safe.Replace(invalidChar, '_');

            return string.IsNullOrWhiteSpace(safe) ? "icono" : safe;
        }

        // Convierte un PNG a un .ico con varios tamaños.
        // Windows elige el tamaño que necesita según el sitio donde dibuja el icono.
        private static byte[] ConvertPngToIco(string pngPath)
        {
            BitmapDecoder decoder = BitmapDecoder.Create(
                new Uri(pngPath, UriKind.Absolute),
                BitmapCreateOptions.PreservePixelFormat,
                BitmapCacheOption.OnLoad);

            BitmapSource source = decoder.Frames[0];

            // Tamaños habituales de icono en Windows (incluida la barra de tareas)
            int[] sizes = { 256, 64, 48, 32, 16 };
            List<byte[]> pngImages = new List<byte[]>();

            foreach (int size in sizes)
                pngImages.Add(RenderPngAtSize(source, size));

            using MemoryStream stream = new MemoryStream();
            using (BinaryWriter writer = new BinaryWriter(stream, Encoding.UTF8, leaveOpen: true))
            {
                // Cabecera del archivo .ico
                writer.Write((ushort)0);              // reservado
                writer.Write((ushort)1);              // tipo 1 = icono
                writer.Write((ushort)sizes.Length);   // número de imágenes

                // Directorio de imágenes: una entrada de 16 bytes por tamaño
                int offset = 6 + (16 * sizes.Length);
                for (int i = 0; i < sizes.Length; i++)
                {
                    byte sizeByte = sizes[i] >= 256 ? (byte)0 : (byte)sizes[i];

                    writer.Write(sizeByte);          // ancho (0 significa 256)
                    writer.Write(sizeByte);          // alto
                    writer.Write((byte)0);           // colores de paleta (0 = no aplica)
                    writer.Write((byte)0);           // reservado
                    writer.Write((ushort)1);         // planos
                    writer.Write((ushort)32);        // bits por píxel
                    writer.Write((uint)pngImages[i].Length);
                    writer.Write((uint)offset);

                    offset += pngImages[i].Length;
                }

                // Datos de cada imagen PNG
                foreach (byte[] png in pngImages)
                    writer.Write(png);
            }

            return stream.ToArray();
        }

        // Dibuja la imagen centrada y sin deformar dentro de un cuadrado
        // del tamaño indicadoy la devuelve como PNG
        private static byte[] RenderPngAtSize(BitmapSource source, int size)
        {
            DrawingVisual visual = new DrawingVisual();

            using (DrawingContext context = visual.RenderOpen())
            {
                double scale = Math.Min(
                    (double)size / source.PixelWidth,
                    (double)size / source.PixelHeight);

                double width = source.PixelWidth * scale;
                double height = source.PixelHeight * scale;
                double x = (size - width) / 2.0;
                double y = (size - height) / 2.0;

                context.DrawImage(source, new Rect(x, y, width, height));
            }

            RenderTargetBitmap bitmap = new RenderTargetBitmap(
                size, size, 96, 96, PixelFormats.Pbgra32);
            bitmap.Render(visual);

            PngBitmapEncoder encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(bitmap));

            using MemoryStream stream = new MemoryStream();
            encoder.Save(stream);
            return stream.ToArray();
        }
    }
}
