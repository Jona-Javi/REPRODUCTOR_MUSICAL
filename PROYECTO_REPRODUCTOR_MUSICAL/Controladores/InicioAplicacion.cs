using System;
using System.Windows.Forms;
using PROYECTO_REPRODUCTOR_MUSICAL.Vistas;

namespace PROYECTO_REPRODUCTOR_MUSICAL
{
    internal static class InicioAplicacion
    {
        /// <summary>
        /// Punto de entrada principal para la aplicación.
        /// </summary>
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new VistaReproductor());
        }
    }
}
