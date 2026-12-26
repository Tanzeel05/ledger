using System.Net.Http.Headers;
using Blazored.LocalStorage;

namespace Ledger.Client.Auth;

/// <summary>Attaches the stored JWT as a Bearer token to every outgoing API call.</summary>
public class AuthHandler(ILocalStorageService storage) : DelegatingHandler
{
    public const string TokenKey = "ledger-token";

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request, CancellationToken ct)
    {
        var token = await storage.GetItemAsStringAsync(TokenKey, ct);
        if (!string.IsNullOrWhiteSpace(token))
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token.Trim('"'));
        return await base.SendAsync(request, ct);
    }
}
