using System.Security.Claims;
using Ledger.Api.Auth;
using Ledger.Api.Data;
using Ledger.Domain;
using Ledger.Shared;
using Microsoft.EntityFrameworkCore;

namespace Ledger.Api.Endpoints;

public static class EntryEndpoints
{
    public static void MapEntryEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/entries").WithTags("entries").RequireAuthorization();

        group.MapGet("", async (ClaimsPrincipal user, LedgerDbContext db, Guid? accountId = null, int limit = 100) =>
        {
            var uid = user.RequireUserId();
            var accounts = await db.Accounts.Where(a => a.UserId == uid).ToDictionaryAsync(a => a.Id);

            var query = db.Entries.Include(e => e.Postings).Where(e => e.UserId == uid);
            if (accountId is not null)
                query = query.Where(e => e.Postings.Any(p => p.AccountId == accountId.Value));

            var entries = await query
                .OrderByDescending(e => e.Date).ThenByDescending(e => e.CreatedAt)
                .Take(Math.Clamp(limit, 1, 500))
                .ToListAsync();

            return Results.Ok(entries.Select(e => e.ToDto(accounts)));
        });

        group.MapPost("", async (CreateJournalEntryRequest req, ClaimsPrincipal user, LedgerDbContext db) =>
        {
            var uid = user.RequireUserId();
            var owned = (await db.Accounts.Where(a => a.UserId == uid).Select(a => a.Id).ToListAsync()).ToHashSet();

            try
            {
                var postings = (req.Lines ?? new List<PostingLine>())
                    .Select(l =>
                    {
                        if (!owned.Contains(l.AccountId))
                            throw new DoubleEntryException("A posting references an account you don't own.");
                        return new Posting(l.AccountId, l.Debit, l.Credit);
                    })
                    .ToList();

                var entry = new JournalEntry(uid, req.Date, req.Description ?? "", postings);
                db.Entries.Add(entry);
                await db.SaveChangesAsync();

                var accounts = await db.Accounts.Where(a => a.UserId == uid).ToDictionaryAsync(a => a.Id);
                return Results.Ok(entry.ToDto(accounts));
            }
            catch (DoubleEntryException ex)
            {
                return Results.BadRequest(new { error = ex.Message });
            }
        });

        group.MapDelete("/{id:guid}", async (Guid id, ClaimsPrincipal user, LedgerDbContext db) =>
        {
            var uid = user.RequireUserId();
            var entry = await db.Entries.FirstOrDefaultAsync(e => e.Id == id && e.UserId == uid);
            if (entry is null) return Results.NotFound();
            db.Entries.Remove(entry);
            await db.SaveChangesAsync();
            return Results.NoContent();
        });
    }
}
