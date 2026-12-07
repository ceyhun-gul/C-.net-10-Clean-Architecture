using CommerceAPI.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace CommerceAPI.Infrastructure.Persistence;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    public DbSet<Product> Products { get; set; }
    public DbSet<Category> Categories { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)

    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Product>()
            .HasOne(p => p.Category)
            .WithMany(c => c.Products)
            .HasForeignKey(p => p.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Category>().HasData(
            new Category { Id = 1, Name = "Elektronik" },
            new Category { Id = 2, Name = "Giyim" },
            new Category { Id = 3, Name = "Ev ve Yaşam" },
            new Category { Id = 4, Name = "Spor" },
            new Category { Id = 5, Name = "Kozmetik" },
            new Category { Id = 6, Name = "Kitap" },
            new Category { Id = 7, Name = "Mobilya" },
            new Category { Id = 8, Name = "Oyuncak" },
            new Category { Id = 9, Name = "Otomotiv" },
            new Category { Id = 10, Name = "Aksesuar" },
            new Category { Id = 11, Name = "Araba" }
        );
    }
}