# WinCustomizer

Aplicación de escritorio para Windows (WPF / .NET) que permite:

- **Iniciar con Windows**: añade o quita la aplicación del arranque automático
  (`HKCU\Software\Microsoft\Windows\CurrentVersion\Run`).
- **Iconos de la barra de tareas**: detecta los accesos directos **anclados**
  (`%AppData%\Microsoft\Internet Explorer\Quick Launch\User Pinned\TaskBar`),
  cambia su icono con una imagen PNG (uno a uno o todos a la vez) y guarda una
  copia de los originales para poder restaurarlos.
- **Bandeja del sistema**: al cerrar con la X se oculta la ventana; el icono de
  la bandeja permite volver a abrirla o salir. También admite `--silent` e
  instancia única.

## Sobre el botón Inicio (icono de Windows)

El botón Inicio, la Búsqueda y la Vista de tareas **no** son accesos directos
`.lnk`: los dibuja `explorer.exe` y Windows no ofrece ninguna API pública ni
valor de registro para cambiar su icono o color.

Por eso WinCustomizer no modifica el botón Inicio. Para cambiarlo haría falta
una herramienta externa que se inyecta en el Explorador, como
[Windhawk](https://windhawk.net) con los mods *Start button colorizer* (color)
o *Start Button Replacer* (icono). Eso implica instalar software adicional,
permisos de administrador y que puede dejar de funcionar tras actualizaciones
de Windows.

## Compilar y ejecutar

```powershell
dotnet build WinCustomizer.csproj
dotnet run --project WinCustomizer.csproj
```
