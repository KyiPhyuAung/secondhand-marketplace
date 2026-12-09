using Microsoft.EntityFrameworkCore;
namespace Marketplace.Web.Data;
public static class SafetyExtensions
{
    public static Task<bool> IsBlocked(this ApplicationDbContext db, string a, string b) =>
        db.NexoraBlocks.AnyAsync(x => (x.BlockerId == a && x.BlockedId == b) || (x.BlockerId == b && x.BlockedId == a));
}
