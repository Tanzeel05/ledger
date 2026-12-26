using System.Net.Http.Json;
using System.Text.Json;
using Ledger.Shared;

namespace Ledger.Client.Services;

public class ApiException(string message) : Exception(message);

/// <summary>Typed client over the Ledger API. The Bearer token is injected by AuthHandler.</summary>
public class LedgerApi(HttpClient http)
{
    public HttpClient Http => http;

    // --- auth ---
    public Task<AuthResponse> Signup(SignupRequest req) => Post<AuthResponse>("/api/auth/signup", req);
    public Task<AuthResponse> Login(LoginRequest req) => Post<AuthResponse>("/api/auth/login", req);

    // --- accounts ---
    public Task<List<AccountDto>> GetAccounts(bool includeArchived = false) =>
        Get<List<AccountDto>>($"/api/accounts?includeArchived={includeArchived.ToString().ToLower()}");
    public Task<AccountDto> CreateAccount(CreateAccountRequest req) => Post<AccountDto>("/api/accounts", req);

    // --- entries ---
    public Task<List<JournalEntryDto>> GetEntries(Guid? accountId = null) =>
        Get<List<JournalEntryDto>>(accountId is null ? "/api/entries" : $"/api/entries?accountId={accountId}");
    public Task<JournalEntryDto> CreateEntry(CreateJournalEntryRequest req) => Post<JournalEntryDto>("/api/entries", req);
    public async Task DeleteEntry(Guid id) => await http.DeleteAsync($"/api/entries/{id}");

    // --- reports ---
    public Task<DashboardDto> GetDashboard() => Get<DashboardDto>("/api/reports/dashboard");
    public Task<TrialBalanceDto> GetTrialBalance() => Get<TrialBalanceDto>("/api/reports/trial-balance");
    public Task<IncomeStatementDto> GetIncomeStatement() => Get<IncomeStatementDto>("/api/reports/income-statement");
    public Task<BalanceSheetDto> GetBalanceSheet() => Get<BalanceSheetDto>("/api/reports/balance-sheet");

    // --- helpers ---
    private async Task<T> Get<T>(string url)
    {
        var res = await http.GetAsync(url);
        await EnsureOk(res);
        return (await res.Content.ReadFromJsonAsync<T>())!;
    }

    private async Task<T> Post<T>(string url, object body)
    {
        var res = await http.PostAsJsonAsync(url, body);
        await EnsureOk(res);
        return (await res.Content.ReadFromJsonAsync<T>())!;
    }

    private static async Task EnsureOk(HttpResponseMessage res)
    {
        if (res.IsSuccessStatusCode) return;
        var message = $"Request failed ({(int)res.StatusCode})";
        try
        {
            var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync());
            if (doc.RootElement.TryGetProperty("error", out var e)) message = e.GetString() ?? message;
        }
        catch { /* non-JSON error body */ }
        throw new ApiException(message);
    }
}
