using System.Windows.Media;
using WinCustomizer.Services;

namespace WinCustomizer.Models
{
    // Clase auxiliar para mostrar un acceso directo anclado en la interfaz.
    // Junta los datos que vienen de Windows (PinnedItem) con la imagen
    // de vista previa que se enseña en la lista.
    public class TaskbarIconEntry
    {
        public PinnedItem Item { get; set; } = new PinnedItem();
        public ImageSource? Preview { get; set; }
    }
}
