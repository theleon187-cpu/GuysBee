using GuysBee.Data.Entities;
using GuysBee.Services;

namespace GuysBee.Areas.Admin.Pages.Photos;

public static class PhotoUi
{
    public static string Theme(string value) => SiteText.Pick(value, value switch
    {
        "Ruches" => "Hives",
        "Abeilles" => "Bees",
        "Récolte" => "Harvest",
        "Pots de miel" => "Honey jars",
        "Paysage et fleurs" => "Landscape and flowers",
        "Matériel" => "Equipment",
        "Apiculteur" => "Beekeeper",
        "Marché et événements" => "Markets and events",
        "Autre" => "Other",
        _ => null
    });

    public static string Season(string value) => SiteText.Pick(value, value switch
    {
        "Printemps" => "Spring",
        "Été" => "Summer",
        "Automne" => "Autumn",
        "Hiver" => "Winter",
        _ => null
    });

    public static string Status(MediaStatus status) => status switch
    {
        MediaStatus.Published => SiteText.Pick("Publiée", "Published"),
        MediaStatus.Hidden => SiteText.Pick("Masquée", "Hidden"),
        _ => SiteText.Pick("Brouillon", "Draft")
    };

    public static string Caption(MediaAsset photo) => SiteText.Pick(photo.Caption, photo.CaptionEn);

    public static string Alt(MediaAsset photo)
    {
        var text = SiteText.Pick(photo.AltText, photo.AltTextEn);
        if (!string.IsNullOrWhiteSpace(text)) return text;
        var caption = Caption(photo);
        return !string.IsNullOrWhiteSpace(caption) ? caption : SiteText.Pick("Photo de GUY's Bee", "GUY's Bee photo");
    }

    public static string UploadError(string message) => SiteText.Pick(message, message switch
    {
        "Format non accepté (WebP, JPG ou PNG)." => "File format not supported (use WebP, JPG or PNG).",
        "Fichier trop volumineux (15 Mo maximum)." => "File is too large (15 MB maximum).",
        _ => "Could not upload this photo."
    });

    public static string UnreadableImage => SiteText.Pick("Ce fichier n'est pas une image lisible.", "This file is not a readable image.");
}
