using System.IO;

namespace WinCustomizer.Services
{
    public class PinnedItem
    {
        public string Name { get; set; } = "";
        public string LnkPath { get; set; } = "";
        public string TargetPath { get; set; } = "";
        public string IconLocation { get; set; } = "";
    }

    public static class TaskbarItemDetector
    {
        // Carpeta donde Windows guarda los accesos directos anclados a la barra
        private static readonly string PinnedFolder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            @"Microsoft\Internet Explorer\Quick Launch\User Pinned\TaskBar");

        public static List<PinnedItem> GetPinnedItems()
        {
            var items = new List<PinnedItem>();
            if (!Directory.Exists(PinnedFolder)) return items;

            // Objeto COM de Windows para leer accesos directos
            var shellType = Type.GetTypeFromProgID("WScript.Shell")!;
            dynamic shell = Activator.CreateInstance(shellType)!;

            foreach (var lnk in Directory.GetFiles(PinnedFolder, "*.lnk"))
            {
                dynamic shortcut = shell.CreateShortcut(lnk);
                items.Add(new PinnedItem
                {
                    Name = Path.GetFileNameWithoutExtension(lnk),
                    LnkPath = lnk,
                    TargetPath = shortcut.TargetPath,
                    IconLocation = shortcut.IconLocation   // formato "ruta,indice"
                });
            }
            return items;
        }
    }
}