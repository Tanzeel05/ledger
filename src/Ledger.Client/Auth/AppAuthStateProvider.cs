using System.Security.Claims;
using System.Text.Json;
using Blazored.LocalStorage;
using Microsoft.AspNetCore.Components.Authorization;

namespace Ledger.Client.Auth;

/// <summary>
/// Authentication state backed by the JWT in local storage. Claims are read
/// straight from the token payload (the server is the authority — this is only
/// for UI gating), so the app knows who is logged in without an extra round-trip.
/// </summary>
public class AppAuthStateProvider(ILocalStorageService storage) : AuthenticationStateProvider
{
    private static readonly AuthenticationState Anonymous = new(new ClaimsPrincipal(new ClaimsIdentity()));

    public override async Task<AuthenticationState> GetAuthenticationStateAsync()
    {
        var token = await storage.GetItemAsStringAsync(AuthHandler.TokenKey);
        if (string.IsNullOrWhiteSpace(token)) return Anonymous;

        var claims = ParseClaims(token.Trim('"'));
        if (claims is null) return Anonymous;

        var identity = new ClaimsIdentity(claims, "jwt", "name", ClaimTypes.Role);
        return new AuthenticationState(new ClaimsPrincipal(identity));
    }

    public void NotifyChanged() => NotifyAuthenticationStateChanged(GetAuthenticationStateAsync());

    private static List<Claim>? ParseClaims(string token)
    {
        try
        {
            var parts = token.Split('.');
            if (parts.Length != 3) return null;
            var json = Base64UrlDecode(parts[1]);
            var map = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(json);
            if (map is null) return null;
            // token expiry check
            if (map.TryGetValue("exp", out var exp) && exp.TryGetInt64(out var expSeconds)
                && DateTimeOffset.FromUnixTimeSeconds(expSeconds) < DateTimeOffset.UtcNow)
                return null;
            return map.Select(kv => new Claim(kv.Key, kv.Value.ToString())).ToList();
        }
        catch
        {
            return null;
        }
    }

    private static string Base64UrlDecode(string input)
    {
        var s = input.Replace('-', '+').Replace('_', '/');
        switch (s.Length % 4) { case 2: s += "=="; break; case 3: s += "="; break; }
        return System.Text.Encoding.UTF8.GetString(Convert.FromBase64String(s));
    }
}
