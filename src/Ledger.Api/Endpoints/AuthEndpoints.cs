using System.Security.Claims;
using Ledger.Api.Auth;
using Ledger.Api.Data;
using Ledger.Shared;
using Microsoft.EntityFrameworkCore;

namespace Ledger.Api.Endpoints;

public static class AuthEndpoints
{
    public static void MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/auth").WithTags("auth");

        group.MapPost("/signup", async (SignupRequest req, LedgerDbContext db, TokenService tokens) =>
        {
            if (string.IsNullOrWhiteSpace(req.Name)) return Results.BadRequest(new { error = "Name is required" });
            if (string.IsNullOrWhiteSpace(req.Email)) return Results.BadRequest(new { error = "Email is required" });
            if ((req.Password ?? "").Length < 8) return Results.BadRequest(new { error = "Password must be at least 8 characters" });

            var email = req.Email.Trim().ToLowerInvariant();
            if (await db.Users.AnyAsync(u => u.Email == email))
                return Results.Conflict(new { error = "An account with that email already exists" });

            var user = new AppUser { Name = req.Name.Trim(), Email = email, PasswordHash = PasswordHasher.Hash(req.Password!) };
            db.Users.Add(user);
            await db.SaveChangesAsync();
            return Results.Ok(new AuthResponse(tokens.Create(user), new UserDto(user.Id, user.Name, user.Email)));
        });

        group.MapPost("/login", async (LoginRequest req, LedgerDbContext db, TokenService tokens) =>
        {
            var email = (req.Email ?? "").Trim().ToLowerInvariant();
            var user = await db.Users.FirstOrDefaultAsync(u => u.Email == email);
            if (user is null || !PasswordHasher.Verify(req.Password ?? "", user.PasswordHash))
                return Results.Json(new { error = "Invalid email or password" }, statusCode: 401);
            return Results.Ok(new AuthResponse(tokens.Create(user), new UserDto(user.Id, user.Name, user.Email)));
        });

        group.MapGet("/me", async (ClaimsPrincipal principal, LedgerDbContext db) =>
        {
            var id = principal.UserId();
            if (id is null) return Results.Unauthorized();
            var user = await db.Users.FindAsync(id.Value);
            return user is null
                ? Results.Unauthorized()
                : Results.Ok(new UserDto(user.Id, user.Name, user.Email));
        }).RequireAuthorization();
    }
}
