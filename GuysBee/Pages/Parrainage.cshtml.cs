using GuysBee.Data;
using GuysBee.Data.Entities;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace GuysBee.Pages;

public class ParrainageModel : PageModel
{
    private readonly AppDbContext _db;

    public ParrainageModel(AppDbContext db) => _db = db;

    public List<SponsorshipPlan> Plans { get; private set; } = new();

    public async Task OnGetAsync()
    {
        Plans = await _db.SponsorshipPlans.AsNoTracking().Include(p => p.Media)
            .Where(p => p.IsVisible).OrderBy(p => p.SortOrder).ThenBy(p => p.Id).ToListAsync();
    }
}
