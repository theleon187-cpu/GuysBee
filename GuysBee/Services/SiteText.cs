using System.Globalization;

namespace GuysBee.Services;

public static class SiteText
{
    public static bool IsEnglish => CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "en";

    public static string Pick(string? french, string? english) =>
        IsEnglish && !string.IsNullOrWhiteSpace(english) ? english : french ?? string.Empty;

    public static string T(string key) => IsEnglish
        ? English.GetValueOrDefault(key, French.GetValueOrDefault(key, key))
        : French.GetValueOrDefault(key, key);

    private static readonly Dictionary<string, string> French = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Menu"] = "Menu",
        ["Language"] = "Langue",
        ["SkipContent"] = "Aller au contenu",
        ["Home"] = "Accueil",
        ["Cart"] = "Panier",
        ["Account"] = "Mon compte",
        ["SignIn"] = "Connexion",
        ["FooterLegal"] = "Informations légales",
        ["FollowHive"] = "Suivez la ruche",
        ["HomeReturn"] = "GUY's Bee, retour à l'accueil"
    };

    private static readonly Dictionary<string, string> English = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Menu"] = "Menu",
        ["Language"] = "Language",
        ["SkipContent"] = "Skip to content",
        ["Home"] = "Home",
        ["Cart"] = "Basket",
        ["Account"] = "My account",
        ["SignIn"] = "Sign in",
        ["FooterLegal"] = "Legal information",
        ["FollowHive"] = "Follow the hive",
        ["HomeReturn"] = "GUY's Bee, back to the home page"
    };
}
