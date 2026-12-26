namespace Ledger.Shared;

// Wire contracts shared by the API and the Blazor WASM client. Account types
// travel as strings so the client has no dependency on the domain assembly.

public static class AccountTypes
{
    public static readonly string[] All = { "Asset", "Liability", "Equity", "Income", "Expense" };
}

// --- auth ------------------------------------------------------------------
public record SignupRequest(string Name, string Email, string Password);
public record LoginRequest(string Email, string Password);
public record UserDto(Guid Id, string Name, string Email);
public record AuthResponse(string Token, UserDto User);

// --- accounts --------------------------------------------------------------
public record AccountDto(Guid Id, string Name, string Code, string Type, string Currency, bool Archived);
public record CreateAccountRequest(string Name, string Type, string Code = "", string Currency = "USD");

// --- journal entries -------------------------------------------------------
public record PostingLine(Guid AccountId, decimal Debit, decimal Credit);
public record PostingDto(Guid AccountId, string AccountName, string AccountType, decimal Debit, decimal Credit);
public record JournalEntryDto(Guid Id, DateOnly Date, string Description, decimal Total, List<PostingDto> Postings);
public record CreateJournalEntryRequest(DateOnly Date, string Description, List<PostingLine> Lines);

// --- reports ---------------------------------------------------------------
public record AccountBalanceDto(Guid AccountId, string Name, string Type, string Code, decimal Balance);
public record TrialBalanceRowDto(Guid AccountId, string Name, string Type, decimal Debit, decimal Credit);
public record TrialBalanceDto(List<TrialBalanceRowDto> Rows, decimal TotalDebit, decimal TotalCredit, bool IsBalanced);
public record ReportLineDto(Guid AccountId, string Name, decimal Amount);
public record IncomeStatementDto(
    List<ReportLineDto> Income, List<ReportLineDto> Expenses,
    decimal TotalIncome, decimal TotalExpenses, decimal NetIncome,
    DateOnly From, DateOnly To);
public record BalanceSheetDto(
    List<AccountBalanceDto> Assets, List<AccountBalanceDto> Liabilities, List<AccountBalanceDto> Equity,
    decimal RetainedEarnings, decimal TotalAssets, decimal TotalLiabilities, decimal TotalEquity,
    bool IsBalanced, DateOnly AsOf);

public record DashboardDto(
    decimal NetWorth, decimal TotalAssets, decimal TotalLiabilities,
    decimal IncomeThisMonth, decimal ExpensesThisMonth, decimal NetIncomeThisMonth,
    int AccountCount, int EntryCount, List<AccountBalanceDto> TopAccounts);
