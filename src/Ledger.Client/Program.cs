using Blazored.LocalStorage;
using Ledger.Client;
using Ledger.Client.Auth;
using Ledger.Client.Services;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

var apiBase = builder.Configuration["ApiBase"] ?? builder.HostEnvironment.BaseAddress;

builder.Services.AddBlazoredLocalStorage();
builder.Services.AddAuthorizationCore();
builder.Services.AddScoped<AppAuthStateProvider>();
builder.Services.AddScoped<AuthenticationStateProvider>(sp => sp.GetRequiredService<AppAuthStateProvider>());
builder.Services.AddScoped<AuthHandler>();

builder.Services
    .AddHttpClient<LedgerApi>(client => client.BaseAddress = new Uri(apiBase))
    .AddHttpMessageHandler<AuthHandler>();

builder.Services.AddScoped<AuthService>();

await builder.Build().RunAsync();
