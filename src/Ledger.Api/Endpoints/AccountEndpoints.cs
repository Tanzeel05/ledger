using System.Security.Claims;
using Ledger.Api.Auth;
using Ledger.Api.Data;
using Ledger.Domain;
using Ledger.Shared;
using Microsoft.EntityFrameworkCore;

namespace Ledger.Api.Endpoints;

public static class AccountEndpoints
{
    public static void MapAccountEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/accounts").WithTags("accounts").RequireAuthorization();

        group.MapGet("", async (ClaimsPrincipal user, LedgerDbContext db, bool includeArchived = false) =>
        {
            var uid = user.RequireUserId();
            var q = db.Accounts.Where(a => a.UserId == uid);
            if (!includeArchived) q = q.Where(a => !a.Archived);
            var accounts = await q.OrderBy(a => a.Type).ThenBy(a => a.Name).ToListAsync();
            return Results.Ok(accounts.Select(a => a.ToDto()));
        });

        group.MapPost("", async (CreateAccountRequest req, ClaimsPrincipal user, LedgerDbContext db) =>
        {
            var uid = user.RequireUserId();
            if (!Enum.TryParse<AccountType>(req.Type, out var type))
                return Results.BadRequest(new { error = $"Unknown account type '{req.Type}'" });
            try
            {
                var account = new Account(uid, req.Name, type, req.Code, req.Currency);
                db.Accounts.Add(account);
                await db.SaveChangesAsync();
                return Results.Ok(account.ToDto());
            }
            catch (DoubleEntryException ex)
            {
                return Results.BadRequest(new { error = ex.Message });
            }
        });

        group.MapPut("/{id:guid}", async (Guid id, UpdateAccountBody body, ClaimsPrincipal user, LedgerDbContext db) =>
        {
            var uid = user.RequireUserId();
            var account = await db.Accounts.FirstOrDefaultAsync(a => a.Id == id && a.UserId == uid);
            if (account is null) return Results.NotFound();
            try
            {
                if (!string.IsNullOrWhiteSpace(body.Name)) account.Rename(body.Name);
                if (body.Archived.HasValue) account.SetArchived(body.Archived.Value);
                await db.SaveChangesAsync();
                return Results.Ok(account.ToDto());
            }
            catch (DoubleEntryException ex)
            {
                return Results.BadRequest(new { error = ex.Message });
            }
        });
    }

    public record UpdateAccountBody(string? Name, bool? Archived);
}
