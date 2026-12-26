using System.IdentityModel.Tokens.Jwt;
using System.Text;
using Ledger.Api;
using Ledger.Api.Auth;
using Ledger.Api.Data;
using Ledger.Api.Endpoints;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

// Fixed dev URL so the Blazor client has a predictable API to call.
builder.WebHost.UseUrls(Environment.GetEnvironmentVariable("ASPNETCORE_URLS") ?? "http://localhost:5280");

// --- configuration ---------------------------------------------------------
var jwt = new JwtOptions();
builder.Configuration.GetSection("Jwt").Bind(jwt);
if (Environment.GetEnvironmentVariable("JWT_SECRET") is { Length: > 0 } s) jwt.Secret = s;
builder.Services.AddSingleton(jwt);
builder.Services.AddSingleton<TokenService>();

var connection = builder.Configuration.GetConnectionString("Default")
                 ?? "Data Source=ledger.db";
builder.Services.AddDbContext<LedgerDbContext>(o => o.UseSqlite(connection));

// --- auth ------------------------------------------------------------------
// Keep the raw "sub" claim instead of ASP.NET's legacy remapping.
JwtSecurityTokenHandler.DefaultInboundClaimTypeMap.Clear();
builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwt.Issuer,
            ValidateAudience = true,
            ValidAudience = jwt.Issuer,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Secret)),
            ValidateLifetime = true,
        };
    });
builder.Services.AddAuthorization();

// CORS: Bearer auth (no cookies), so any origin is safe for this demo API.
builder.Services.AddCors(o => o.AddDefaultPolicy(p =>
    p.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod()));

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

// --- schema + seed ---------------------------------------------------------
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<LedgerDbContext>();
    db.Database.EnsureCreated();
    await Seed.RunAsync(db);
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors();
app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/api/health", () => Results.Ok(new { status = "ok", service = "ledger-api" }));
app.MapAuthEndpoints();
app.MapAccountEndpoints();
app.MapEntryEndpoints();
app.MapReportEndpoints();

app.Run();

// Exposed for integration tests (WebApplicationFactory<Program>).
public partial class Program;
