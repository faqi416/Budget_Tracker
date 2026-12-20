using BudgetTracker.Web.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace BudgetTracker.Web.Data;

public class ApplicationDbContext : IdentityDbContext<IdentityUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<Transaction> Transactions => Set<Transaction>();
    public DbSet<Category> Categories => Set<Category>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Transaction>()
            .Property(t => t.Amount)
            .HasColumnType("decimal(18,2)");

        modelBuilder.Entity<Transaction>()
            .Property(t => t.Description)
            .HasMaxLength(100);

        modelBuilder.Entity<Transaction>()
            .Property(t => t.Notes)
            .HasMaxLength(500);

        modelBuilder.Entity<Category>()
            .HasMany(c => c.Transactions)
            .WithOne(t => t.Category)
            .HasForeignKey(t => t.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Category>()
            .HasIndex(c => c.Name)
            .IsUnique();

        modelBuilder.Entity<Transaction>()
            .HasOne(t => t.User)
            .WithMany()
            .HasForeignKey(t => t.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Transaction>()
            .HasIndex(t => t.UserId);

        modelBuilder.Entity<Category>().HasData(
            new Category { Id = 1, Name = "Salary" },
            new Category { Id = 2, Name = "Groceries" },
            new Category { Id = 3, Name = "Rent" },
            new Category { Id = 4, Name = "Utilities" },
            new Category { Id = 5, Name = "Transportation" },
            new Category { Id = 6, Name = "Dining Out" },
            new Category { Id = 7, Name = "Entertainment" },
            new Category { Id = 8, Name = "Health" },
            new Category { Id = 9, Name = "Other" });
    }
}