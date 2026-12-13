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
    public DbSet<User> Users { get; set; }
    public DbSet<RefreshToken> RefreshTokens { get; set; }

    public DbSet<Cart> Carts { get; set; }

    public DbSet<CartItem> CartItems { get; set; }

    public DbSet<Order> Orders { get; set; }

    public DbSet<OrderItem> OrderItems { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)

    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.Entity<RefreshToken>(entity =>

        {
            entity.Property(x => x.TokenHash)
                .IsRequired()
                .HasMaxLength(64);

            entity.HasIndex(x => x.TokenHash)
                .IsUnique();

            entity.HasIndex(x => x.UserId);

            entity.HasOne(x => x.User)
                .WithMany(x => x.RefreshTokens)
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.Ignore(x => x.IsExpired);

            entity.Ignore(x => x.IsRevoked);

            entity.Ignore(x => x.IsActive);
        });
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
        modelBuilder.Entity<User>(entity =>

        {
            entity.Property(u => u.FirstName)
                .IsRequired()
                .HasMaxLength(100);

            entity.Property(u => u.LastName)
                .IsRequired()
                .HasMaxLength(100);

            entity.Property(u => u.Email)
                .IsRequired()
                .HasMaxLength(256);

            entity.HasIndex(u => u.Email)
                .IsUnique();

            entity.Property(u => u.PasswordHash)
                .IsRequired();

            entity.Property(u => u.Role)
                .IsRequired()
                .HasMaxLength(50);
        });

        modelBuilder.Entity<Cart>(entity =>

        {
            entity.HasOne(x => x.User)
                .WithOne(x => x.Cart)
                .HasForeignKey<Cart>(x => x.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(x => x.UserId)
                .IsUnique();
        });
        modelBuilder.Entity<CartItem>(entity =>

        {
            entity.HasOne(x => x.Cart)
                .WithMany(x => x.CartItems)
                .HasForeignKey(x => x.CartId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(x => x.Product)
                .WithMany(x => x.CartItems)
                .HasForeignKey(x => x.ProductId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(x => new

            {
                x.CartId,

                x.ProductId
            }).IsUnique();

            entity.ToTable(table =>
                table.HasCheckConstraint(
                    "CK_CartItems_Quantity",
                    "\"Quantity\" > 0"));
        });
        modelBuilder.Entity<Order>(entity =>

        {
            entity.Property(x => x.OrderNumber)
                .IsRequired()
                .HasMaxLength(50);

            entity.HasIndex(x => x.OrderNumber)
                .IsUnique();

            entity.Property(x => x.TotalAmount)
                .HasPrecision(18, 2);

            entity.Property(x => x.Status)
                .HasConversion<string>()
                .HasMaxLength(30)
                .IsRequired();

            entity.HasOne(x => x.User)
                .WithMany(x => x.Orders)
                .HasForeignKey(x => x.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(x => new

            {
                x.UserId,

                x.CreatedAt
            });

            entity.HasIndex(x => x.Status);

            entity.ToTable(table =>
                table.HasCheckConstraint(
                    "CK_Orders_TotalAmount",
                    "\"TotalAmount\" >= 0"));
        });
        modelBuilder.Entity<OrderItem>(entity =>

        {
            entity.Property(x => x.ProductName)
                .IsRequired()
                .HasMaxLength(250);

            entity.Property(x => x.UnitPrice)
                .HasPrecision(18, 2);

            entity.Ignore(x => x.TotalPrice);

            entity.HasOne(x => x.Order)
                .WithMany(x => x.OrderItems)
                .HasForeignKey(x => x.OrderId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(x => x.Product)
                .WithMany(x => x.OrderItems)
                .HasForeignKey(x => x.ProductId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.ToTable(table =>

            {
                table.HasCheckConstraint(
                    "CK_OrderItems_Quantity",
                    "\"Quantity\" > 0");

                table.HasCheckConstraint(
                    "CK_OrderItems_UnitPrice",
                    "\"UnitPrice\" >= 0");
            });
        });
    }
}