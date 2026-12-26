using Ledger.Domain;
using Microsoft.EntityFrameworkCore;

namespace Ledger.Api.Data;

public class LedgerDbContext(DbContextOptions<LedgerDbContext> options) : DbContext(options)
{
    public DbSet<AppUser> Users => Set<AppUser>();
    public DbSet<Account> Accounts => Set<Account>();
    public DbSet<JournalEntry> Entries => Set<JournalEntry>();
    public DbSet<Posting> Postings => Set<Posting>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<AppUser>(e =>
        {
            e.ToTable("users");
            e.HasKey(u => u.Id);
            e.HasIndex(u => u.Email).IsUnique();
            e.Property(u => u.Name).HasMaxLength(80);
            e.Property(u => u.Email).HasMaxLength(255);
        });

        b.Entity<Account>(e =>
        {
            e.ToTable("accounts");
            e.HasKey(a => a.Id);
            e.HasIndex(a => a.UserId);
            e.Property(a => a.Name).HasMaxLength(120);
            e.Property(a => a.Code).HasMaxLength(40);
            e.Property(a => a.Currency).HasMaxLength(3);
            e.Property(a => a.Type).HasConversion<string>().HasMaxLength(20);
        });

        b.Entity<JournalEntry>(e =>
        {
            e.ToTable("journal_entries");
            e.HasKey(j => j.Id);
            e.HasIndex(j => new { j.UserId, j.Date });
            e.Property(j => j.Description).HasMaxLength(400);
            // Map the read-only Postings navigation through its backing field.
            var nav = e.Metadata.FindNavigation(nameof(JournalEntry.Postings))!;
            nav.SetPropertyAccessMode(PropertyAccessMode.Field);
            e.HasMany(j => j.Postings)
                .WithOne()
                .HasForeignKey(p => p.JournalEntryId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<Posting>(e =>
        {
            e.ToTable("postings");
            e.HasKey(p => p.Id);
            e.HasIndex(p => p.AccountId);
            e.Property(p => p.Debit).HasColumnType("decimal(18,2)");
            e.Property(p => p.Credit).HasColumnType("decimal(18,2)");
        });
    }
}
