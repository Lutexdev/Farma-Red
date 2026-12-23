using FarmaRedApp.Datos;
using FarmaRedApp.Formularios;

namespace FarmaRedApp;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.ThreadException += (_, e) => Ui.Error(null, e.Exception);

        // Ciclo: ingreso -> ventana principal -> (cerrar sesión) -> ingreso ...
        while (true)
        {
            using var login = new LoginForm();
            if (login.ShowDialog() != DialogResult.OK) return;

            using var principal = new MainForm();
            Application.Run(principal);
            if (!principal.CerroSesion) return;
            Sesion.Limpiar();
        }
    }
}
