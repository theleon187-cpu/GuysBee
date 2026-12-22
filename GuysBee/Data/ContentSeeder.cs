using GuysBee.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace GuysBee.Data;

/// <summary>
/// Contenu initial éditable : pages, calendrier, FAQ, menu. Tout est modifiable ensuite dans l'admin.
/// Les textes sont des bases à relire et valider par l'apiculteur.
/// </summary>
public static class ContentSeeder
{
    public static async Task SeedAsync(AppDbContext db)
    {
        if (!await db.MenuItems.AnyAsync())
        {
            db.MenuItems.AddRange(
                new MenuItem { Label = "Accueil", Url = "/", SortOrder = 1 },
                new MenuItem { Label = "Nos produits", Url = "/Produits", SortOrder = 2 },
                new MenuItem { Label = "La ruche au fil des saisons", Url = "/Calendrier", SortOrder = 3 },
                new MenuItem { Label = "Galerie", Url = "/Galerie", SortOrder = 4 },
                new MenuItem { Label = "L'exploitation", Url = "/p/histoire", SortOrder = 5 },
                new MenuItem { Label = "Où nous trouver", Url = "/OuNousTrouver", SortOrder = 6 },
                new MenuItem { Label = "Contact", Url = "/Contact", SortOrder = 7 },
                new MenuItem { Label = "Conditions de vente", Url = "/p/cgv", IsFooter = true, SortOrder = 1 },
                new MenuItem { Label = "Mentions légales", Url = "/p/mentions-legales", IsFooter = true, SortOrder = 2 },
                new MenuItem { Label = "Confidentialité", Url = "/p/confidentialite", IsFooter = true, SortOrder = 3 });
        }

        if (!await db.ContentPages.AnyAsync())
        {
            db.ContentPages.AddRange(
                new ContentPage
                {
                    Key = "histoire", Slug = "histoire", Title = "L'exploitation", SortOrder = 1,
                    MetaDescription = "L'histoire de GUY's Bee, apiculteur à Saint-Julien-sur-Bibost.",
                    BodyHtml = "<p>Ici, l'apiculteur racontera son histoire : comment il a commencé, ses ruches, ses lieux de butinage et sa façon de travailler.</p><p><em>Texte à rédiger dans l'administration, rubrique « Pages ».</em></p>"
                },
                new ContentPage
                {
                    Key = "cgv", Slug = "cgv", Title = "Conditions générales de vente", SortOrder = 2,
                    BodyHtml = "<p><strong>Modèle à faire valider avant la mise en ligne.</strong></p><h2>Vendeur</h2><p>GUY's Bee, 69690 Saint-Julien-sur-Bibost. Téléphone : 06 50 51 12 36. E-mail : GUYsBee@hotmail.com.</p><h2>Produits et prix</h2><p>Les prix sont indiqués en euros, toutes taxes comprises. Ils peuvent évoluer ; le prix applicable est celui affiché au moment de la commande.</p><h2>Paiement</h2><p>Le paiement s'effectue en ligne via PayPal.</p><h2>Livraison</h2><p>Les modes, délais et frais de livraison sont indiqués avant la validation de la commande.</p><h2>Droit de rétractation</h2><p>À compléter selon la réglementation en vigueur.</p>"
                },
                new ContentPage
                {
                    Key = "mentions-legales", Slug = "mentions-legales", Title = "Mentions légales", SortOrder = 3,
                    BodyHtml = "<p><strong>Modèle à compléter.</strong></p><h2>Éditeur du site</h2><p>GUY's Bee, 69690 Saint-Julien-sur-Bibost. Téléphone : 06 50 51 12 36. E-mail : GUYsBee@hotmail.com.</p><p>SIRET : à compléter. Numéro d'apiculteur (NAPI) : à compléter.</p><h2>Hébergeur</h2><p>À compléter.</p>"
                },
                new ContentPage
                {
                    Key = "confidentialite", Slug = "confidentialite", Title = "Politique de confidentialité", SortOrder = 4,
                    BodyHtml = "<p><strong>Modèle à faire valider.</strong></p><p>Les données saisies (commande, formulaire de contact) servent uniquement à traiter votre demande. Elles ne sont ni revendues ni cédées. Pour exercer vos droits, écrivez à GUYsBee@hotmail.com.</p>"
                });
        }

        {
            (int M, string T, string Bees, string Keeper)[] months =
            [
                (1, "Janvier : le repos", "Les abeilles forment une grappe pour se réchauffer autour de la reine.", "L'apiculteur laisse les colonies au calme et surveille les ruches de loin."),
                (2, "Février : le réveil discret", "La reine recommence à pondre, la colonie consomme ses réserves.", "Vérification des réserves de nourriture, sans ouvrir les ruches."),
                (3, "Mars : premières sorties", "Les premiers pollens arrivent, les abeilles sortent par beau temps.", "Premières visites, contrôle de l'état des colonies."),
                (4, "Avril : l'essor du printemps", "La colonie grandit vite, les floraisons se multiplient.", "Pose des hausses pour laisser de la place à la future récolte."),
                (5, "Mai : la grande miellée", "Les butineuses rapportent du nectar en abondance.", "Surveillance de l'essaimage, première récolte possible selon les floraisons."),
                (6, "Juin : récolte de printemps", "Les abeilles continuent leur travail de butinage.", "Récolte et mise en pots des miels de printemps."),
                (7, "Juillet : l'été en altitude", "Les colonies profitent des floraisons de l'été.", "Selon les années, récolte de miels d'été ou de montagne."),
                (8, "Août : la fin des récoltes", "La ponte ralentit, les abeilles préparent l'automne.", "Dernières récoltes, bilan des ruches."),
                (9, "Septembre : préparer l'hiver", "Les abeilles d'hiver naissent, plus robustes.", "Soins et nourrissement si nécessaire."),
                (10, "Octobre : les ruches se resserrent", "La colonie se réduit et se regroupe.", "Protection des ruches contre le froid et les visiteurs."),
                (11, "Novembre : le calme", "Les sorties se font rares.", "Entretien du matériel, étiquetage et préparation des commandes."),
                (12, "Décembre : l'hiver", "La grappe d'hiver se resserre.", "L'apiculteur laisse faire la nature.")
            ];
            (string Title, string Bees, string Keeper)[] english =
            [
                ("January: resting", "The bees cluster around the queen to keep warm.", "The beekeeper leaves the colonies undisturbed and checks the hives from a distance."),
                ("February: a quiet awakening", "The queen starts laying again, and the colony feeds on its stores.", "The beekeeper checks the food reserves without opening the hives."),
                ("March: first flights", "Pollen becomes available, and the bees fly out in fine weather.", "The beekeeper makes the first visits and checks the colonies' condition."),
                ("April: spring growth", "The colony grows quickly as more flowers come into bloom.", "The beekeeper adds supers to make room for the honey harvest."),
                ("May: the main nectar flow", "Foraging bees bring back plenty of nectar.", "The beekeeper watches for swarming. A first harvest may be possible, depending on the blooms."),
                ("June: the spring harvest", "The bees are still busy foraging.", "The beekeeper harvests and jars the spring honeys."),
                ("July: summer in the hills", "The colonies make the most of the summer blooms.", "Depending on the year, the beekeeper harvests summer or mountain honey."),
                ("August: the last harvests", "The queen lays fewer eggs as the bees prepare for autumn.", "The beekeeper brings in the last harvests and checks the condition of the hives."),
                ("September: preparing for winter", "A new generation of hardier winter bees emerges.", "The beekeeper tends the colonies and feeds them if needed."),
                ("October: drawing together", "The colony shrinks and draws together.", "The beekeeper protects the hives from the cold and unwelcome visitors."),
                ("November: quiet days", "The bees rarely fly out.", "The beekeeper maintains the equipment, labels jars and prepares orders."),
                ("December: winter", "The winter cluster tightens.", "The beekeeper lets nature take its course.")
            ];
            var calendar = await db.HiveCalendarEntries.ToDictionaryAsync(e => e.Month);
            foreach (var m in months)
            {
                var (title, bees, keeper) = english[m.M - 1];
                if (calendar.Count == 0)
                {
                    db.HiveCalendarEntries.Add(new HiveCalendarEntry
                    {
                        Month = m.M, Title = m.T, TitleEn = title, WhatBeesDo = m.Bees, WhatBeesDoEn = bees,
                        WhatBeekeeperDoes = m.Keeper, WhatBeekeeperDoesEn = keeper
                    });
                    continue;
                }
                if (!calendar.TryGetValue(m.M, out var entry)) continue;
                if (entry.Title == m.T && string.IsNullOrWhiteSpace(entry.TitleEn)) entry.TitleEn = title;
                if ((entry.WhatBeesDo == m.Bees || entry.WhatBeesDo == $"<p>{m.Bees}</p>") && string.IsNullOrWhiteSpace(entry.WhatBeesDoEn))
                    entry.WhatBeesDoEn = bees;
                if ((entry.WhatBeekeeperDoes == m.Keeper || entry.WhatBeekeeperDoes == $"<p>{m.Keeper}</p>") && string.IsNullOrWhiteSpace(entry.WhatBeekeeperDoesEn))
                    entry.WhatBeekeeperDoesEn = keeper;
            }
        }

        if (!await db.FaqItems.AnyAsync())
        {
            db.FaqItems.AddRange(
                new FaqItem { Question = "Mon miel est devenu dur, est-il abîmé ?", AnswerHtml = "<p>Non. La cristallisation est un phénomène naturel. Pour le rendre liquide, placez le pot dans un bain-marie tiède (moins de 40 °C).</p>", SortOrder = 1 },
                new FaqItem { Question = "Comment conserver le miel ?", AnswerHtml = "<p>À l'abri de la lumière et de la chaleur, pot fermé, à température ambiante.</p>", SortOrder = 2 },
                new FaqItem { Question = "Pouvez-vous m'expédier ma commande ?", AnswerHtml = "<p>Les modes de livraison disponibles sont affichés lors de la commande.</p>", SortOrder = 3 });
        }

        if (!await db.HomeSections.AnyAsync())
        {
            db.HomeSections.AddRange(
                new HomeSection { Kind = "Hero", Title = "Du miel récolté avec soin", TitleEn = "Honey harvested with care", Subtitle = "Une apiculture respectueuse des abeilles, au cœur des monts du Lyonnais.", SubtitleEn = "Beekeeping with care for the bees, in the heart of the Monts du Lyonnais.", ButtonLabel = "Découvrir nos miels", ButtonLabelEn = "Discover our honey", ButtonUrl = "/Produits", SortOrder = 1 },
                new HomeSection { Kind = "ProduitsDeSaison", Title = "Nos produits phares", TitleEn = "Our featured products", SortOrder = 2 },
                new HomeSection { Kind = "Calendrier", Title = "La ruche ce mois-ci", TitleEn = "This month in the hive", SortOrder = 4 });
        }

        // Renommages demandés par l'apiculteur, appliqués seulement aux libellés d'origine non modifiés.
        foreach (var m in await db.MenuItems.Where(m => m.Label == "Nos miels" || m.Label == "Notre histoire").ToListAsync())
            m.Label = m.Label == "Nos miels" ? "Nos produits" : "L'exploitation";
        foreach (var p in await db.ContentPages.Where(p => p.Key == "histoire" && p.Title == "Notre histoire").ToListAsync())
            p.Title = "L'exploitation";
        foreach (var h in await db.HomeSections.Where(h => h.Kind == "ProduitsDeSaison" && h.Title == "Nos miels").ToListAsync())
            h.Title = "Nos produits";

        foreach (var h in await db.HomeSections.Where(h => h.Kind != "Etapes").ToListAsync())
        {
            if (string.IsNullOrWhiteSpace(h.TitleEn))
                h.TitleEn = (h.Kind, h.Title) switch
                {
                    ("Hero", "Du miel récolté avec soin") => "Honey harvested with care",
                    ("Calendrier", "La ruche ce mois-ci") => "This month in the hive",
                    ("ProduitsDeSaison", "Nos produits") => "Our products",
                    ("ProduitsDeSaison", "Nos produits phares") => "Our featured products",
                    _ => h.TitleEn
                };
            if (h.Kind == "Hero")
            {
                if (h.Subtitle == "Une apiculture locale et respectueuse des abeilles, au cœur des paysages du Beaujolais.")
                    h.Subtitle = "Une apiculture respectueuse des abeilles, au cœur des monts du Lyonnais.";
                if (h.SubtitleEn == "Local beekeeping that cares for bees, in the heart of Beaujolais."
                    || (string.IsNullOrWhiteSpace(h.SubtitleEn) && h.Subtitle == "Une apiculture respectueuse des abeilles, au cœur des monts du Lyonnais."))
                    h.SubtitleEn = "Beekeeping with care for the bees, in the heart of the Monts du Lyonnais.";
                if (string.IsNullOrWhiteSpace(h.SubtitleEn) && h.Subtitle == "À Saint-Julien-sur-Bibost, GUY's Bee veille sur ses abeilles de la fleur au pot.")
                    h.SubtitleEn = "In Saint-Julien-sur-Bibost, GUY's Bee cares for its bees, from flower to jar.";
            }
            if (string.IsNullOrWhiteSpace(h.ButtonLabelEn))
                h.ButtonLabelEn = h.ButtonLabel switch
                {
                    "Découvrir nos miels" => "Discover our honey",
                    "Voir tous les produits" => "Browse all products",
                    _ => h.ButtonLabelEn
                };
        }

        if (!await db.ContentPages.AnyAsync(p => p.Key == "prestations"))
        {
            db.ContentPages.Add(new ContentPage
            {
                Key = "prestations", Slug = "prestations", Title = "Prestations personnalisées", SortOrder = 5,
                MetaDescription = "Animations autour de l'abeille, événements et petits pots de miel pour mariages et baptêmes.",
                BodyHtml = "<p>Envie de partager un moment autour des abeilles ou d'offrir un souvenir gourmand à vos invités ? GUY's Bee vous accompagne.</p>"
                    + "<h2>Animations</h2><p>Découverte de la ruche et du métier d'apiculteur pour les écoles, associations et fêtes de village.</p>"
                    + "<h2>Événements</h2><p>Stand de miel et dégustation lors de vos manifestations.</p>"
                    + "<h2>Mariages, baptêmes et fêtes</h2><p>Petits pots de miel personnalisés à offrir à vos invités.</p>"
                    + "<p>Chaque demande est unique : <a href=\"/Contact\">écrivez-nous</a> pour en parler.</p>"
            });
        }
        foreach (var m in await db.MenuItems.Where(m => m.Url == "/p/prestations").ToListAsync())
            m.Url = "/Prestations";
        if (!await db.MenuItems.AnyAsync(m => m.Url == "/Prestations"))
        {
            db.MenuItems.Add(new MenuItem { Label = "Prestations", Url = "/Prestations", SortOrder = 6 });
        }

        await db.SaveChangesAsync();

        foreach (var item in await db.MenuItems.Where(m => m.LabelEn == null || m.LabelEn == "").ToListAsync())
            item.LabelEn = item.Label switch
            {
                "Nos produits" => "Our products",
                "La ruche au fil des saisons" => "The hive through the seasons",
                "Galerie" => "Gallery",
                "L'exploitation" => "Our farm",
                "Où nous trouver" => "Find us",
                "Découvrir" => "Discover",
                "Conditions de vente" => "Terms of sale",
                "Mentions légales" => "Legal notice",
                "Confidentialité" => "Privacy",
                _ => null
            };
        await db.SaveChangesAsync();

        if (!await db.Prestations.AnyAsync())
        {
            var page = await db.ContentPages.FirstOrDefaultAsync(p => p.Key == "prestations");
            var body = page?.BodyHtml ?? string.Empty;
            var sections = System.Text.RegularExpressions.Regex.Matches(body,
                @"<h2[^>]*>(.*?)</h2>(.*?)(?=<h2[ >]|$)", System.Text.RegularExpressions.RegexOptions.Singleline | System.Text.RegularExpressions.RegexOptions.IgnoreCase);
            var order = 1;
            foreach (System.Text.RegularExpressions.Match m in sections)
            {
                var text = System.Text.RegularExpressions.Regex.Replace(m.Groups[2].Value, @"</p>\s*", "\n\n");
                text = System.Net.WebUtility.HtmlDecode(System.Text.RegularExpressions.Regex.Replace(text, "<[^>]+>", ""));
                var cut = text.IndexOf("Chaque demande est unique", StringComparison.Ordinal);
                if (cut >= 0) text = text[..cut];
                db.Prestations.Add(new Prestation
                {
                    Title = System.Net.WebUtility.HtmlDecode(System.Text.RegularExpressions.Regex.Replace(m.Groups[1].Value, "<[^>]+>", "")).Trim(),
                    Description = text.Trim(),
                    PriceInfo = "Sur devis",
                    SortOrder = order++
                });
            }
            if (page is not null && sections.Count > 0) page.BodyHtml = body[..sections[0].Index];
            await db.SaveChangesAsync();
        }
    }
}
