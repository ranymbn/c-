using BibliothequeITBS.Data;
using BibliothequeITBS.Views;
using System.Globalization;

namespace BibliothequeITBS;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        // Dates en français sur tous les écrans, quelle que soit la langue de Windows
        CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = CultureInfo.DefaultThreadCurrentCulture = new CultureInfo("fr-FR");
        Db.Initialize();
        while (true)
        {
            using var login = new LoginView();
            if (login.ShowDialog() != DialogResult.OK || login.AuthenticatedUser is null) break;

            using var main = new MainView(login.AuthenticatedUser);
            Application.Run(main);
            if (!main.LoggedOut) break;     // la croix de la fenêtre quitte ; « Déconnexion » revient au login
        }
    }
}