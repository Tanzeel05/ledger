using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using FluentAssertions;
using Ledger.Shared;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Ledger.Tests;

/// <summary>
/// Integration tests that boot the real API (minimal API + EF Core) against a
/// throwaway SQLite file and drive it over HTTP — proving auth, persistence and
/// the report endpoints wire together, and that the double-entry invariant is
/// enforced all the way out at the HTTP boundary.
/// </summary>
public class ApiTests : IClassFixture<ApiTests.Factory>, IDisposable
{
    public class Factory : WebApplicationFactory<Program>
    {
        public readonly string DbPath = Path.Combine(Path.GetTempPath(), $"ledger_test_{Guid.NewGuid():N}.db");

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseSetting("ConnectionStrings:Default", $"Data Source={DbPath}");
            builder.UseEnvironment("Development");
        }
    }

    private readonly Factory _factory;
    private readonly HttpClient _client;

    public ApiTests(Factory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    private async Task<HttpClient> SignedInClientAsync()
    {
        var email = $"user_{Guid.NewGuid():N}@test.dev";
        var res = await _client.PostAsJsonAsync("/api/auth/signup",
            new SignupRequest("Test User", email, "password123"));
        res.IsSuccessStatusCode.Should().BeTrue(because: await res.Content.ReadAsStringAsync());
        var auth = await res.Content.ReadFromJsonAsync<AuthResponse>();
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth!.Token);
        return _client;
    }

    [Fact]
    public async Task Health_is_ok()
    {
        var res = await _client.GetAsync("/api/health");
        res.EnsureSuccessStatusCode();
    }

    [Fact]
    public async Task Protected_endpoint_requires_auth()
    {
        var fresh = _factory.CreateClient();
        var res = await fresh.GetAsync("/api/accounts");
        res.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Full_double_entry_round_trip()
    {
        var c = await SignedInClientAsync();

        var cash = await (await c.PostAsJsonAsync("/api/accounts", new CreateAccountRequest("Cash", "Asset", "1000")))
            .Content.ReadFromJsonAsync<AccountDto>();
        var sales = await (await c.PostAsJsonAsync("/api/accounts", new CreateAccountRequest("Sales", "Income", "4000")))
            .Content.ReadFromJsonAsync<AccountDto>();

        var entry = new CreateJournalEntryRequest(
            new DateOnly(2026, 6, 1), "Sale",
            new List<PostingLine>
            {
                new(cash!.Id, 100, 0),
                new(sales!.Id, 0, 100),
            });
        var post = await c.PostAsJsonAsync("/api/entries", entry);
        post.EnsureSuccessStatusCode();

        var tb = await c.GetFromJsonAsync<TrialBalanceDto>("/api/reports/trial-balance");
        tb!.IsBalanced.Should().BeTrue();
        tb.TotalDebit.Should().Be(100);

        var pnl = await c.GetFromJsonAsync<IncomeStatementDto>("/api/reports/income-statement");
        pnl!.NetIncome.Should().Be(100);

        var bs = await c.GetFromJsonAsync<BalanceSheetDto>("/api/reports/balance-sheet");
        bs!.IsBalanced.Should().BeTrue();
    }

    [Fact]
    public async Task Unbalanced_entry_is_rejected_at_the_http_boundary()
    {
        var c = await SignedInClientAsync();
        var a = await (await c.PostAsJsonAsync("/api/accounts", new CreateAccountRequest("A", "Asset")))
            .Content.ReadFromJsonAsync<AccountDto>();
        var b = await (await c.PostAsJsonAsync("/api/accounts", new CreateAccountRequest("B", "Income")))
            .Content.ReadFromJsonAsync<AccountDto>();

        var bad = new CreateJournalEntryRequest(new DateOnly(2026, 6, 1), "bad",
            new List<PostingLine> { new(a!.Id, 100, 0), new(b!.Id, 0, 90) });
        var res = await c.PostAsJsonAsync("/api/entries", bad);
        res.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    public void Dispose()
    {
        _client.Dispose();
        try { if (File.Exists(_factory.DbPath)) File.Delete(_factory.DbPath); } catch { /* best effort */ }
    }
}
