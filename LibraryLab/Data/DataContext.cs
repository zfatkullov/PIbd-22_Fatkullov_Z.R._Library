using LibraryLab.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace LibraryLab.Data;

public sealed class DataContext : DbContext
{
    public DbSet<Reader> Readers => Set<Reader>();
    public DbSet<Librarian> Librarians => Set<Librarian>();
    public DbSet<Publication> Publications => Set<Publication>();
    public DbSet<Loan> Loans => Set<Loan>();
    public DbSet<LoanItem> LoanItems => Set<LoanItem>();
    public DbSet<ReturnRecord> ReturnRecords => Set<ReturnRecord>();

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        if (optionsBuilder.IsConfigured) return;
        var configuration = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.json", optional: false).Build();
        optionsBuilder.UseNpgsql(configuration.GetConnectionString("Library"));
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Reader>().HasIndex(x => x.CardNumber).IsUnique();
        modelBuilder.Entity<Publication>().HasIndex(x => x.InventoryNumber).IsUnique();
        modelBuilder.Entity<Reader>().Property(x => x.CardExpiresOn).HasColumnType("date");
        modelBuilder.Entity<Loan>().Property(x => x.IssuedOn).HasColumnType("date");
        modelBuilder.Entity<Loan>().Property(x => x.DueOn).HasColumnType("date");
        modelBuilder.Entity<ReturnRecord>().Property(x => x.ReturnedOn).HasColumnType("date");
        modelBuilder.Entity<Loan>().HasOne<Reader>().WithMany()
            .HasForeignKey(x => x.ReaderId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<Loan>().HasOne<Librarian>().WithMany()
            .HasForeignKey(x => x.LibrarianId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<LoanItem>().HasOne<Loan>().WithMany()
            .HasForeignKey(x => x.LoanId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<LoanItem>().HasOne<Publication>().WithMany()
            .HasForeignKey(x => x.PublicationId).OnDelete(DeleteBehavior.Restrict);
        modelBuilder.Entity<LoanItem>().HasIndex(x => new { x.LoanId, x.PublicationId }).IsUnique();
        modelBuilder.Entity<ReturnRecord>().HasOne<LoanItem>().WithOne()
            .HasForeignKey<ReturnRecord>(x => x.LoanItemId).OnDelete(DeleteBehavior.Restrict);
    }
}
