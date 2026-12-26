using Blazored.LocalStorage;
using Ledger.Client.Auth;
using Ledger.Shared;

namespace Ledger.Client.Services;

/// <summary>Orchestrates login/signup/logout: calls the API, persists the token,
/// and notifies the auth state provider so the UI updates.</summary>
public class AuthService(LedgerApi api, ILocalStorageService storage, AppAuthStateProvider authState)
{
    public async Task LoginAsync(string email, string password)
    {
        var res = await api.Login(new LoginRequest(email, password));
        await PersistAsync(res);
    }

    public async Task SignupAsync(string name, string email, string password)
    {
        var res = await api.Signup(new SignupRequest(name, email, password));
        await PersistAsync(res);
    }

    public async Task LogoutAsync()
    {
        await storage.RemoveItemAsync(AuthHandler.TokenKey);
        authState.NotifyChanged();
    }

    private async Task PersistAsync(AuthResponse res)
    {
        await storage.SetItemAsStringAsync(AuthHandler.TokenKey, res.Token);
        authState.NotifyChanged();
    }
}
