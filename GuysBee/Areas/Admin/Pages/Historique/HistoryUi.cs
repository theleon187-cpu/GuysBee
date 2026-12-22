using GuysBee.Data.Entities;
using GuysBee.Services;

namespace GuysBee.Areas.Admin.Pages.Historique;

public static class HistoryUi
{
    public static string Category(string value) => SiteText.Pick(value, value switch
    {
        ChangeLog.Public => "Public site",
        ChangeLog.Admin => "Admin",
        ChangeLog.Shop => "Shop",
        ChangeLog.Tech => "Technical",
        _ => null
    });

    public static string Action(string value) => SiteText.Pick(value, value switch
    {
        "Création" => "Created",
        "Modification" => "Edited",
        "Suppression" => "Deleted",
        _ => null
    });

    public static string Entity(string value) => value switch
    {
        nameof(GuysBee.Data.Entities.Category) => SiteText.Pick("Catégorie", "Category"),
        nameof(Product) => SiteText.Pick("Produit", "Product"),
        nameof(ProductVariant) => SiteText.Pick("Variante de produit", "Product variant"),
        nameof(MediaAsset) => SiteText.Pick("Photo", "Photo"),
        nameof(Post) => SiteText.Pick("Actualité", "News post"),
        nameof(SalePoint) => SiteText.Pick("Point de vente", "Stockist"),
        nameof(MarketEvent) => SiteText.Pick("Marché", "Market"),
        nameof(SiteSetting) => SiteText.Pick("Réglage du site", "Site setting"),
        nameof(Order) => SiteText.Pick("Commande", "Order"),
        nameof(OrderLine) => SiteText.Pick("Ligne de commande", "Order line"),
        nameof(ShippingMethod) => SiteText.Pick("Mode de livraison", "Delivery method"),
        nameof(ShippingZone) => SiteText.Pick("Zone de livraison", "Delivery zone"),
        nameof(ShippingRate) => SiteText.Pick("Tarif de livraison", "Delivery rate"),
        nameof(ContentPage) => SiteText.Pick("Page de contenu", "Content page"),
        nameof(HomeSection) => SiteText.Pick("Rubrique d'accueil", "Homepage section"),
        nameof(MenuItem) => SiteText.Pick("Lien de menu", "Menu link"),
        nameof(Prestation) => SiteText.Pick("Prestation", "Service"),
        nameof(SponsorshipPlan) => SiteText.Pick("Offre de parrainage", "Sponsorship plan"),
        nameof(Workshop) => SiteText.Pick("Atelier", "Workshop"),
        nameof(WorkshopSession) => SiteText.Pick("Séance d'atelier", "Workshop session"),
        nameof(WorkshopBooking) => SiteText.Pick("Réservation d'atelier", "Workshop booking"),
        nameof(HiveCalendarEntry) => SiteText.Pick("Mois du calendrier de la ruche", "Hive calendar month"),
        nameof(GlossaryTerm) => SiteText.Pick("Terme du glossaire", "Glossary term"),
        nameof(FaqItem) => SiteText.Pick("Question fréquente", "Frequently asked question"),
        nameof(ContactMessage) => SiteText.Pick("Message de contact", "Contact message"),
        nameof(EmailTemplate) => SiteText.Pick("Modèle d'e-mail", "Email template"),
        nameof(CustomerProfile) => SiteText.Pick("Profil client", "Customer profile"),
        _ => value
    };

    public static string ReleaseText(string value) => SiteText.Pick(value, EnglishReleases.GetValueOrDefault(value));

    // The shared release notes remain the source of the French text. New notes fall back to French until translated here.
    private static readonly Dictionary<string, string> EnglishReleases = new(StringComparer.Ordinal)
    {
        ["Historique et dernières retouches"] = "History and finishing touches",
        ["Suivi des modifications faites en administration, photos du calendrier et filtre rapide sur « Où nous trouver »."] =
            "Track changes made in the admin area, see calendar photos and quickly filter ‘Where to find us’.",
        ["Nouvelle rubrique « Historique » : chaque création, modification ou suppression est conservée avec la date et l'auteur."] =
            "New History section: each addition, edit and deletion is logged with its date and author.",
        ["Calendrier de la ruche : la photo du mois s'affiche aussi sur la page d'accueil."] =
            "Hive calendar: the photo of the month also appears on the homepage.",
        ["Où nous trouver : filtre rapide des marchés et des commerces, carte plus lisible."] =
            "Where to find us: quick filters for markets and shops, and a clearer map.",
        ["Journal automatique branché sur la base de données (AuditInterceptor), champs sensibles exclus."] =
            "Changes are logged automatically, with sensitive fields excluded.",

        ["Photos, recadrage et éditeur de texte"] = "Photos, cropping and text editing",
        ["Les photos se recadrent directement depuis l'administration et les textes s'écrivent avec un éditeur plus complet."] =
            "Crop photos directly in the admin area and write content with a fuller text editor.",
        ["Recadrage des photos avant l'envoi (outil de recadrage intégré)."] =
            "Crop photos with the built-in tool before uploading.",
        ["Éditeur de texte enrichi avec bouton image, aperçu avant publication."] =
            "Rich text editor with an image button and a preview before publishing.",
        ["Textes du site, page d'accueil, calendrier, gammes et prestations retouchés pour être plus simples à modifier."] =
            "Site text, the homepage, calendar, product ranges and services are easier to edit.",
        ["Mise en page des textes enrichis harmonisée sur les pages du site."] =
            "Rich text is laid out consistently across the site.",
        ["Nettoyage automatique du contenu saisi (HtmlCleaner, RichText) et import des photos en WebP."] =
            "Entered content is cleaned up automatically and photos are imported as WebP.",

        ["Annonce, prestations et menu à plusieurs niveaux"] = "Announcement, services and multi-level menu",
        ["Nouveaux outils pour mettre en avant une information et organiser le site."] =
            "New tools for highlighting information and organising the site.",
        ["Annonce du site : titre, message, bouton, dates de début et de fin, présentation, fermeture mémorisée chez le visiteur."] =
            "Site announcement: set a title, message, button, start and end dates, and appearance. The site remembers when a visitor dismisses it.",
        ["Prestations : création, ordre d'affichage, photo et tarif indicatif."] =
            "Services: add and reorder services, with a photo and guide price.",
        ["Menu du site : titres principaux et sous-liens, réorganisables."] =
            "Site menu: rearrange main headings and their links.",
        ["Page « Prestations personnalisées » et bandeau d'annonce."] =
            "‘Tailored services’ page and announcement banner.",
        ["Boutique : fiches produits et panier retouchés."] =
            "Shop: updated product pages and basket.",
        ["Migration automatique de l'ancien menu vers la nouvelle structure."] =
            "The old menu moves automatically to the new structure.",

        ["Mot de passe, galerie et textes"] = "Password, gallery and site text",
        ["Sécurité du compte et retouches des pages publiques."] =
            "Account security and updates to public pages.",
        ["Menu « Mot de passe » pour changer son mot de passe."] =
            "Use the Password menu to change your password.",
        ["Page d'accueil : étapes « De la fleur au pot » modifiables."] =
            "Homepage: edit the steps in ‘From flower to jar’.",
        ["Agenda des marchés et lieux de revente : placement automatique sur la carte."] =
            "Markets and stockists are placed on the map automatically.",
        ["« Nos miels » devient « Nos produits », « Notre histoire » devient « L'exploitation »."] =
            "‘Our honeys’ becomes ‘Our products’, and ‘Our story’ becomes ‘The farm’.",
        ["Galerie en mosaïque avec visionneuse (flèches, clavier, glissé du doigt)."] =
            "Mosaic gallery with a photo viewer you can navigate with arrows, a keyboard or a swipe.",
        ["Où nous trouver : une seule carte pour tous les marchés et commerces."] =
            "Where to find us: one map for all markets and shops.",
        ["Contact : téléphone retiré, pied de page avec lien Facebook."] =
            "Contact: removed the phone number and added a Facebook link to the footer.",

        ["Agenda par jours, photos et cartes"] = "Weekly schedule, photos and maps",
        ["Les rendez-vous deviennent récurrents et les lieux s'illustrent de photos et de cartes."] =
            "Events can recur, and photos and maps help visitors find each location.",
        ["Agenda des marchés par jours de la semaine, avec raccourcis Semaine, Week-end, Tous les jours."] =
            "Set market days by day of the week, with shortcuts for Weekdays, Weekend and Every day.",
        ["Photo, lien Google Maps et précisions pour les marchés et les lieux de revente."] =
            "Add a photo, Google Maps link and notes for markets and stockists.",
        ["Choix et import de polices, texte du logo modifiable."] =
            "Choose and import fonts, and edit the logo text.",
        ["Où nous trouver : jours, photo, précisions et lien d'itinéraire."] =
            "Where to find us: days, photos, notes and directions.",
        ["Services MapLinks, WeekDays et GeoLocator ; nouvelles colonnes créées au démarrage."] =
            "Added tools for map links, days of the week and location lookup. The site prepares new data fields at startup.",

        ["Paiement, facturation et livraison"] = "Payment, invoicing and delivery",
        ["La boutique peut encaisser et expédier."] = "The shop can take payments and dispatch orders.",
        ["Paiement PayPal configurable depuis l'administration."] = "Set up PayPal payments in the admin area.",
        ["Facturation et livraison Colissimo (points relais, numéro de suivi)."] =
            "Invoicing and Colissimo delivery, with collection points and tracking numbers.",
        ["Tableau de bord enrichi."] = "More information on the dashboard.",

        ["Lancement du site"] = "Site launch",
        ["Première version complète du site GUY's Bee."] = "First complete version of the GUY's Bee website.",
        ["Pages publiques : accueil, produits, galerie, calendrier de la ruche, où nous trouver, contact."] =
            "Public pages: homepage, products, gallery, hive calendar, where to find us and contact.",
        ["Thème miel : alvéoles et dégradés dorés."] = "Honey-inspired styling with honeycomb patterns and golden gradients.",
        ["Gammes de produits, panier, commande, espace client."] = "Product ranges, basket, ordering and customer accounts.",
        ["Administration protégée : textes, photos, produits, commandes, messages, réglages."] =
            "Protected admin area for site text, photos, products, orders, messages and settings.",
        ["Contrôle des liens, limite du carrousel, gestion des erreurs d'import."] =
            "Link checks, a limit on carousel photos and handling for import errors."
    };
}
