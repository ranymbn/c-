using BibliothequeITBS.Data;
using BibliothequeITBS.Models;

namespace BibliothequeITBS.Controllers;

/// <summary>QR Codes affichés à l'entrée et à la sortie de la bibliothèque.</summary>
public sealed class AccessController
{
    private readonly AccessCodeRepository codes = new();

    public AccessCode? GetCode(string type) => codes.GetByType(type);

    /// <summary>Crée un nouveau code et l'enregistre : l'ancien code du même type n'est plus accepté.</summary>
    public AccessCode Generate(AppUser user, string type)
    {
        user.RequireLibrarian();
        var code = AccessCode.Create(type);
        codes.Save(code);
        return code;
    }
}
