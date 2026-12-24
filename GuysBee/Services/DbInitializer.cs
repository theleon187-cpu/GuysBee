using System.Security.Cryptography;
using GuysBee.Data;
using GuysBee.Data.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace GuysBee.Services;

public static class DbInitializer
{
    public const string AdminRole = "Admin";

    public static async Task InitializeAsync(IServiceProvider services)
    {
        var db = services.GetRequiredService<AppDbContext>();
        var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger("DbInitializer");

        // Tant qu'aucune migration n'existe, on crée le schéma directement.
        if (db.Database.GetMigrations().Any())
        {
            await db.Database.MigrateAsync();
        }
        else
        {
            await db.Database.EnsureCreatedAsync();
            await AddColumnIfMissingAsync(db, "MediaAssets", "ShowInHero", "INTEGER NOT NULL DEFAULT 0");
            await AddColumnIfMissingAsync(db, "MenuItems", "ParentId", "INTEGER NULL");
            await AddColumnIfMissingAsync(db, "Categories", "MenuLabel", "TEXT NULL");
            foreach (var col in new[] { "UserId", "BillingName", "BillingAddressLine", "BillingPostalCode", "BillingCity", "RelayPointLabel", "TrackingNumber" })
                await AddColumnIfMissingAsync(db, "Orders", col, "TEXT NULL");
            await db.Database.ExecuteSqlRawAsync("CREATE TABLE IF NOT EXISTS CustomerProfiles (Id INTEGER NOT NULL CONSTRAINT PK_CustomerProfiles PRIMARY KEY AUTOINCREMENT, UserId TEXT NOT NULL, FirstName TEXT NOT NULL, LastName TEXT NOT NULL, Phone TEXT NULL, AddressLine TEXT NULL, PostalCode TEXT NULL, City TEXT NULL, Country TEXT NOT NULL, BillingSameAsDelivery INTEGER NOT NULL, BillingName TEXT NULL, BillingAddressLine TEXT NULL, BillingPostalCode TEXT NULL, BillingCity TEXT NULL, UpdatedUtc TEXT NOT NULL)");
            await db.Database.ExecuteSqlRawAsync("CREATE UNIQUE INDEX IF NOT EXISTS IX_CustomerProfiles_UserId ON CustomerProfiles (UserId)");
            await db.Database.ExecuteSqlRawAsync("CREATE TABLE IF NOT EXISTS MarketEvents (Id INTEGER NOT NULL CONSTRAINT PK_MarketEvents PRIMARY KEY AUTOINCREMENT, Title TEXT NOT NULL, EventDate TEXT NOT NULL, Hours TEXT NULL, Place TEXT NULL, Details TEXT NULL, IsVisible INTEGER NOT NULL)");
            await AddColumnIfMissingAsync(db, "MarketEvents", "WeekDay", "INTEGER NOT NULL DEFAULT 6");
            await AddColumnIfMissingAsync(db, "MarketEvents", "MapUrl", "TEXT NULL");
            await AddColumnIfMissingAsync(db, "MarketEvents", "DaysMask", "INTEGER NOT NULL DEFAULT 0");
            await db.Database.ExecuteSqlRawAsync("UPDATE MarketEvents SET DaysMask = (1 << ((WeekDay + 6) % 7)) WHERE DaysMask = 0");
            await AddColumnIfMissingAsync(db, "SalePoints", "MapUrl", "TEXT NULL");
            await AddColumnIfMissingAsync(db, "MarketEvents", "PhotoBaseName", "TEXT NULL");
            await AddColumnIfMissingAsync(db, "SalePoints", "PhotoBaseName", "TEXT NULL");
            await AddColumnIfMissingAsync(db, "SalePoints", "Details", "TEXT NULL");
            await AddColumnIfMissingAsync(db, "SalePoints", "Latitude", "REAL NULL");
            await AddColumnIfMissingAsync(db, "SalePoints", "Longitude", "REAL NULL");
            await db.Database.ExecuteSqlRawAsync("CREATE TABLE IF NOT EXISTS Prestations (Id INTEGER NOT NULL CONSTRAINT PK_Prestations PRIMARY KEY AUTOINCREMENT, Title TEXT NOT NULL, Description TEXT NOT NULL, PriceInfo TEXT NULL, MediaId INTEGER NULL, IsVisible INTEGER NOT NULL, SortOrder INTEGER NOT NULL)");
            await db.Database.ExecuteSqlRawAsync("CREATE TABLE IF NOT EXISTS SponsorshipPlans (Id INTEGER NOT NULL CONSTRAINT PK_SponsorshipPlans PRIMARY KEY AUTOINCREMENT, Name TEXT NOT NULL, NameEn TEXT NULL, Subtitle TEXT NOT NULL, SubtitleEn TEXT NULL, Description TEXT NOT NULL, DescriptionEn TEXT NULL, MonthlyPrice TEXT NOT NULL, YearlyPrice TEXT NULL, Benefits TEXT NOT NULL, BenefitsEn TEXT NULL, MediaId INTEGER NULL, IsFeatured INTEGER NOT NULL, IsVisible INTEGER NOT NULL, SortOrder INTEGER NOT NULL, CONSTRAINT FK_SponsorshipPlans_MediaAssets_MediaId FOREIGN KEY (MediaId) REFERENCES MediaAssets (Id) ON DELETE SET NULL)");
            await db.Database.ExecuteSqlRawAsync("CREATE TABLE IF NOT EXISTS Workshops (Id INTEGER NOT NULL CONSTRAINT PK_Workshops PRIMARY KEY AUTOINCREMENT, Name TEXT NOT NULL, NameEn TEXT NULL, Description TEXT NOT NULL, DescriptionEn TEXT NULL, Conditions TEXT NOT NULL, ConditionsEn TEXT NULL, RequiresSuit INTEGER NOT NULL, Price TEXT NOT NULL, MediaId INTEGER NULL, IsVisible INTEGER NOT NULL, SortOrder INTEGER NOT NULL, CONSTRAINT FK_Workshops_MediaAssets_MediaId FOREIGN KEY (MediaId) REFERENCES MediaAssets (Id) ON DELETE SET NULL)");
            await db.Database.ExecuteSqlRawAsync("CREATE TABLE IF NOT EXISTS WorkshopSessions (Id INTEGER NOT NULL CONSTRAINT PK_WorkshopSessions PRIMARY KEY AUTOINCREMENT, WorkshopId INTEGER NOT NULL, StartsAt TEXT NOT NULL, DurationMinutes INTEGER NOT NULL, Capacity INTEGER NOT NULL, Location TEXT NULL, SpecificConditions TEXT NULL, IsVisible INTEGER NOT NULL, CONSTRAINT FK_WorkshopSessions_Workshops_WorkshopId FOREIGN KEY (WorkshopId) REFERENCES Workshops (Id) ON DELETE CASCADE)");
            await db.Database.ExecuteSqlRawAsync("CREATE TABLE IF NOT EXISTS WorkshopBookings (Id INTEGER NOT NULL CONSTRAINT PK_WorkshopBookings PRIMARY KEY AUTOINCREMENT, WorkshopSessionId INTEGER NOT NULL, OrderId INTEGER NULL, OrderLineId INTEGER NULL, CustomerName TEXT NOT NULL, CustomerEmail TEXT NOT NULL, CustomerPhone TEXT NULL, Quantity INTEGER NOT NULL, Status INTEGER NOT NULL, CreatedUtc TEXT NOT NULL, CONSTRAINT FK_WorkshopBookings_WorkshopSessions_WorkshopSessionId FOREIGN KEY (WorkshopSessionId) REFERENCES WorkshopSessions (Id) ON DELETE CASCADE, CONSTRAINT FK_WorkshopBookings_Orders_OrderId FOREIGN KEY (OrderId) REFERENCES Orders (Id) ON DELETE SET NULL, CONSTRAINT FK_WorkshopBookings_OrderLines_OrderLineId FOREIGN KEY (OrderLineId) REFERENCES OrderLines (Id) ON DELETE SET NULL)");
            await db.Database.ExecuteSqlRawAsync("CREATE INDEX IF NOT EXISTS IX_WorkshopSessions_StartsAt ON WorkshopSessions (StartsAt)");
            await db.Database.ExecuteSqlRawAsync("CREATE INDEX IF NOT EXISTS IX_WorkshopSessions_WorkshopId_StartsAt ON WorkshopSessions (WorkshopId, StartsAt)");
            await db.Database.ExecuteSqlRawAsync("CREATE INDEX IF NOT EXISTS IX_WorkshopBookings_WorkshopSessionId_Status ON WorkshopBookings (WorkshopSessionId, Status)");
            await db.Database.ExecuteSqlRawAsync("CREATE INDEX IF NOT EXISTS IX_WorkshopBookings_OrderId ON WorkshopBookings (OrderId)");
            await AddColumnIfMissingAsync(db, "OrderLines", "WorkshopSessionId", "INTEGER NULL");
            await AddColumnIfMissingAsync(db, "MarketEvents", "Latitude", "REAL NULL");
            await AddColumnIfMissingAsync(db, "MarketEvents", "Longitude", "REAL NULL");

            var englishColumns = new (string Table, string Column)[]
            {
                ("Categories", "NameEn"), ("Categories", "DescriptionEn"), ("Categories", "MenuLabelEn"),
                ("Products", "NameEn"), ("Products", "ShortDescriptionEn"), ("Products", "LongDescriptionEn"),
                ("Products", "OriginEn"), ("Products", "IngredientsEn"), ("Products", "LabelMentionsEn"), ("Products", "UsageTipsEn"),
                ("ProductVariants", "LabelEn"), ("MediaAssets", "CaptionEn"), ("MediaAssets", "AltTextEn"),
                ("SalePoints", "ScheduleEn"), ("SalePoints", "DetailsEn"),
                ("ContentPages", "TitleEn"), ("ContentPages", "BodyHtmlEn"), ("ContentPages", "MetaTitleEn"), ("ContentPages", "MetaDescriptionEn"),
                ("HomeSections", "TitleEn"), ("HomeSections", "SubtitleEn"), ("HomeSections", "BodyHtmlEn"), ("HomeSections", "ButtonLabelEn"),
                ("Prestations", "TitleEn"), ("Prestations", "DescriptionEn"), ("Prestations", "PriceInfoEn"),
                ("MenuItems", "LabelEn"),
                ("HiveCalendarEntries", "TitleEn"), ("HiveCalendarEntries", "WhatBeesDoEn"), ("HiveCalendarEntries", "WhatBeekeeperDoesEn")
            };
            foreach (var (table, column) in englishColumns)
                await AddColumnIfMissingAsync(db, table, column, "TEXT NULL");
        }

        await DbSeeder.SeedAsync(db);
        var legacyEmail = await db.SiteSettings.FirstOrDefaultAsync(s => s.Key == "business.email" && s.Value == "GUYsBee@hotmail.com");
        if (legacyEmail is not null)
        {
            legacyEmail.Value = "contact@guysbee.com";
            await db.SaveChangesAsync();
        }
        await ContentSeeder.SeedAsync(db);
        await SeedSponsorshipAsync(db);
        await SeedWorkshopsAsync(db);
        await MigrateMenuHierarchyAsync(db);
        await MigratePublicNavigationAsync(db);
        await SeedAdminAsync(services, logger);
    }

    private const string MenuHierarchyKey = "Menu.Hierarchy";

    private static async Task SeedWorkshopsAsync(AppDbContext db)
    {
        if (!await db.Workshops.AnyAsync())
        {
            var suitVisit = new Workshop { Name = "Visite au rucher avec ouverture d’une ruche", Description = "Découvrez le travail des abeilles et approchez-vous d’une colonie avec l’accompagnement de l’apiculteur.", Conditions = "Combinaison intégrale et gants fournis. Activité dépendante de la météo et de l’état des colonies. À partir de 8 ans avec autorisation d’un responsable.", RequiresSuit = true, Price = 18m, IsVisible = true, SortOrder = 1 };
            var groupVisit = new Workshop { Name = "Présentation de l’apiculture en groupe", Description = "Une rencontre autour de l’abeille, du rucher et du miel, sans combinaison nécessaire. Adaptée aux écoles, entreprises et groupes.", Conditions = "Observation de matériel, photos et démonstration extérieure selon la météo. Le nombre maximal de participants est défini pour chaque date.", RequiresSuit = false, Price = 9m, IsVisible = true, SortOrder = 2 };
            db.Workshops.AddRange(suitVisit, groupVisit);
            await db.SaveChangesAsync();

            var nextSaturday = NextWeekDay(DateTime.Today, DayOfWeek.Saturday);
            db.WorkshopSessions.AddRange(
                new WorkshopSession { WorkshopId = suitVisit.Id, StartsAt = nextSaturday.AddHours(14), DurationMinutes = 90, Capacity = 6, Location = "Rucher GUY's Bee", SpecificConditions = "Combinaison fournie", IsVisible = true },
                new WorkshopSession { WorkshopId = groupVisit.Id, StartsAt = nextSaturday.AddHours(10), DurationMinutes = 60, Capacity = 20, Location = "Rucher GUY's Bee", SpecificConditions = "Aucune combinaison nécessaire", IsVisible = true },
                new WorkshopSession { WorkshopId = groupVisit.Id, StartsAt = nextSaturday.AddDays(7).AddHours(10), DurationMinutes = 60, Capacity = 20, Location = "Rucher GUY's Bee", SpecificConditions = "Aucune combinaison nécessaire", IsVisible = true });
        }

        if (!await db.MenuItems.AnyAsync(m => m.Url == "/Animations"))
        {
            var order = (await db.MenuItems.Where(m => !m.IsFooter && m.ParentId == null).MaxAsync(m => (int?)m.SortOrder) ?? 0) + 1;
            db.MenuItems.Add(new MenuItem { Label = "Animations", LabelEn = "Activities", Url = "/Animations", IsVisible = true, SortOrder = order });
        }
        await db.SaveChangesAsync();
    }

    private static DateTime NextWeekDay(DateTime from, DayOfWeek day)
    {
        var delta = ((int)day - (int)from.DayOfWeek + 7) % 7;
        if (delta == 0) delta = 7;
        return from.AddDays(delta).Date;
    }

    private static async Task SeedSponsorshipAsync(AppDbContext db)
    {
        if (await db.SponsorshipPlans.AnyAsync()) return;

        db.SponsorshipPlans.AddRange(
            new SponsorshipPlan
            {
                Name = "La butineuse", Subtitle = "Un premier pas aux côtés de la colonie",
                Description = "Suivez simplement une ruche au fil de la saison.", MonthlyPrice = 12m, YearlyPrice = 140m,
                Benefits = "Votre nom inscrit sur la ruche\nDes nouvelles de la colonie par e-mail\nDes photos au fil de la saison",
                IsVisible = true, SortOrder = 1
            },
            new SponsorshipPlan
            {
                Name = "La travailleuse", Subtitle = "Une découverte partagée du rucher",
                Description = "Entretenez un lien plus proche avec la ruche et son apiculteur.", MonthlyPrice = 22m, YearlyPrice = 250m,
                Benefits = "Votre nom inscrit sur la ruche\nDes nouvelles régulières avec photos\nUne visite guidée en petit groupe\n2 pots de miel de la ruche selon la récolte",
                IsFeatured = true, IsVisible = true, SortOrder = 2
            },
            new SponsorshipPlan
            {
                Name = "La gardienne", Subtitle = "Une expérience privilégiée au cœur du rucher",
                Description = "Partagez une saison complète avec une contrepartie plus personnelle.", MonthlyPrice = 38m, YearlyPrice = 430m,
                Benefits = "Votre nom ou celui d'un proche sur la ruche\nDes nouvelles régulières avec photos\nUne visite privée avec combinaison fournie\n4 pots de miel de la ruche selon la récolte",
                IsVisible = true, SortOrder = 3
            });

        if (!await db.MenuItems.AnyAsync(m => m.Url == "/Parrainage"))
        {
            var order = (await db.MenuItems.Where(m => !m.IsFooter && m.ParentId == null).MaxAsync(m => (int?)m.SortOrder) ?? 0) + 1;
            db.MenuItems.Add(new MenuItem { Label = "Parrainer une ruche", LabelEn = "Sponsor a hive", Url = "/Parrainage", IsVisible = true, SortOrder = order });
        }

        await db.SaveChangesAsync();
    }

    private static async Task MigratePublicNavigationAsync(AppDbContext db)
    {
        var menu = await db.MenuItems.ToListAsync();
        foreach (var home in menu.Where(Components.MenuViewComponent.IsHomeLink))
            home.IsVisible = false;

        var contact = menu.FirstOrDefault(Components.MenuViewComponent.HasContactLabel);
        if (contact is not null)
        {
            contact.ParentId = null;
            contact.IsFooter = true;
            contact.IsVisible = true;
            var lastFooterOrder = menu.Where(m => m.IsFooter && m.Id != contact.Id)
                .Select(m => (int?)m.SortOrder).Max() ?? 0;
            contact.SortOrder = lastFooterOrder + 1;
        }

        await db.SaveChangesAsync();
    }

    /// <summary>
    /// Ancien menu : le groupe « Découvrir » était déduit automatiquement. On le transforme une fois
    /// en vrai titre principal avec ses sous-liens, et on fige l'ordre d'affichage historique.
    /// </summary>
    private static async Task MigrateMenuHierarchyAsync(AppDbContext db)
    {
        if (await db.SiteSettings.AnyAsync(s => s.Key == MenuHierarchyKey)) return;

        var all = await db.MenuItems.Where(m => !m.IsFooter).OrderBy(m => m.SortOrder).ThenBy(m => m.Id).ToListAsync();
        var visible = all.Where(m => m.IsVisible).ToList();
        var products = Components.MenuViewComponent.FindProductsRoot(visible.Where(m => m.ParentId is null));
        var pool = visible.Where(i => !Components.MenuViewComponent.IsRangeLink(i) || i.Id == products?.Id).ToList();

        MenuItem? Take(Func<MenuItem, bool> predicate)
        {
            var found = pool.FirstOrDefault(predicate);
            if (found is not null) pool.Remove(found);
            return found;
        }

        var ordered = new List<MenuItem>();
        void Add(MenuItem? m) { if (m is not null) ordered.Add(m); }
        Add(Take(Components.MenuViewComponent.IsHomeLink));
        if (products is not null) { pool.RemoveAll(x => x.Id == products.Id); ordered.Add(products); }
        Add(Take(Components.MenuViewComponent.HasExploitationLabel));
        Add(Take(Components.MenuViewComponent.HasPrestationsLabel));
        Add(Take(Components.MenuViewComponent.HasFindUsLabel));
        Add(Take(Components.MenuViewComponent.HasContactLabel));

        if (pool.Count > 0)
        {
            var label = await db.SiteSettings.Where(s => s.Key == "Menu.DiscoverLabel").Select(s => s.Value).FirstOrDefaultAsync();
            var group = new MenuItem
            {
                Label = string.IsNullOrWhiteSpace(label) ? "Découvrir" : label.Trim(),
                LabelEn = string.IsNullOrWhiteSpace(label) || label.Trim() == "Découvrir" ? "Discover" : null,
                Url = pool[0].Url,
                IsVisible = true
            };
            db.MenuItems.Add(group);
            await db.SaveChangesAsync();
            var order = 1;
            foreach (var child in pool) { child.ParentId = group.Id; child.SortOrder = order++; }
            ordered.Add(group);
        }

        var rank = 1;
        foreach (var m in ordered) m.SortOrder = rank++;
        foreach (var m in all.Where(m => !ordered.Contains(m) && m.ParentId is null && !pool.Contains(m))) m.SortOrder = rank++;

        db.SiteSettings.Add(new Data.Entities.SiteSetting { Key = MenuHierarchyKey, Value = "1" });
        await db.SaveChangesAsync();
    }

    private static async Task AddColumnIfMissingAsync(AppDbContext db, string table, string column, string definition)
    {
        var exists = await db.Database
            .SqlQuery<int>($"SELECT COUNT(*) AS Value FROM pragma_table_info({table}) WHERE name = {column}")
            .SingleAsync() > 0;
        if (!exists)
        {
            // Des noms de table et de colonne ne peuvent pas être passés en paramètres ; ils viennent uniquement du code.
#pragma warning disable EF1002
            await db.Database.ExecuteSqlRawAsync($"ALTER TABLE {table} ADD COLUMN {column} {definition}");
#pragma warning restore EF1002
        }
    }

    private static async Task SeedAdminAsync(IServiceProvider services, ILogger logger)
    {
        var roles = services.GetRequiredService<RoleManager<IdentityRole>>();
        var users = services.GetRequiredService<UserManager<IdentityUser>>();
        var config = services.GetRequiredService<IConfiguration>();

        if (!await roles.RoleExistsAsync(AdminRole))
            await roles.CreateAsync(new IdentityRole(AdminRole));

        if ((await users.GetUsersInRoleAsync(AdminRole)).Count > 0) return;

        var email = config["Admin:Email"] ?? "admin@guysbee.local";
        var password = config["Admin:Password"];
        var generated = false;
        if (string.IsNullOrWhiteSpace(password))
        {
            password = "Gb-" + Convert.ToBase64String(RandomNumberGenerator.GetBytes(9))
                .Replace('+', 'a').Replace('/', 'b') + "9!";
            generated = true;
        }

        var user = new IdentityUser { UserName = email, Email = email, EmailConfirmed = true };
        var result = await users.CreateAsync(user, password);
        if (!result.Succeeded)
        {
            logger.LogError("Création de l'administrateur impossible : {Errors}",
                string.Join(" ; ", result.Errors.Select(e => e.Description)));
            return;
        }
        await users.AddToRoleAsync(user, AdminRole);

        if (generated)
            logger.LogWarning("Compte administrateur créé. Identifiant : {Email} | Mot de passe temporaire : {Password} (à changer dès la première connexion).", email, password);
        else
            logger.LogInformation("Compte administrateur créé pour {Email}.", email);
    }
}
