using GuysBee.Data;
using GuysBee.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace GuysBee.Areas.Admin.Pages.Sauvegarde;

[RequestSizeLimit(1_073_741_824)]
[RequestFormLimits(MultipartBodyLengthLimit = 1_073_741_824)]
public class IndexModel : PageModel
{
    private readonly SiteBackupService _backup;    private readonly AppDbContext _db;

    public IndexModel(SiteBackupService backup, AppDbContext db)
    {
        _backup = backup;
        _db = db;
    }

    public DateTime? LastExport { get; private set; }

    public async Task OnGetAsync()
    {
        var value = (await _db.SiteSettings.AsNoTracking().FirstOrDefaultAsync(s => s.Key == SiteBackupService.LastExportKey))?.Value;
        if (DateTime.TryParse(value, null, System.Globalization.DateTimeStyles.RoundtripKind, out var d))
            LastExport = d.ToLocalTime();
    }

    public async Task<IActionResult> OnPostExportAsync()
    {
        var stream = await _backup.ExportAsync();
        return File(stream, "application/zip", $"sauvegarde-guysbee-{DateTime.Now:yyyy-MM-dd-HHmm}.zip");
    }

    public async Task<IActionResult> OnPostImportAsync(IFormFile? archive, bool confirm)
    {
        if (archive is null || archive.Length == 0)
        {
            TempData["Error"] = SiteText.Pick("Choisissez d'abord un fichier de sauvegarde.", "Choose a backup file first.");
            return RedirectToPage();
        }
        if (!confirm)
        {
            TempData["Error"] = SiteText.Pick("Cochez la case de confirmation pour restaurer la sauvegarde.", "Tick the confirmation box to restore the backup.");
            return RedirectToPage();
        }

        var temp = Path.Combine(Path.GetTempPath(), $"guysbee-import-{Guid.NewGuid():N}.zip");
        try
        {
            await using (var fs = new FileStream(temp, FileMode.Create))
                await archive.CopyToAsync(fs);
            await using var input = new FileStream(temp, FileMode.Open, FileAccess.Read);
            var error = await _backup.ImportAsync(input);
            if (error is not null) TempData["Error"] = RestoreError(error);
            else TempData["Message"] = SiteText.Pick("Sauvegarde restaurée : textes, produits, photos et réglages ont été remplacés.", "Backup restored: site text, products, photos and settings have been replaced.");
        }
        finally
        {
            if (System.IO.File.Exists(temp)) System.IO.File.Delete(temp);
        }
        return RedirectToPage();
    }

    private static string RestoreError(string error) => SiteText.Pick(error, error switch
    {
        "Ce fichier n'est pas une sauvegarde valide." => "This file is not a valid backup.",
        "Ce fichier n'est pas une sauvegarde du site (données introuvables)." => "This file is not a site backup: the data could not be found.",
        "Les données de la sauvegarde sont illisibles." => "The backup data could not be read.",
        "Cette sauvegarde provient d'une version incompatible du site." => "This backup is from an incompatible version of the site.",
        _ when error.StartsWith("La restauration a échoué et aucune donnée n'a été modifiée :", StringComparison.Ordinal)
            => "The restore failed and no data was changed.",
        _ => "Could not restore the backup."
    });
}
