using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using PeregriNation.Entities;

namespace PeregriNation.DataAccess;

// Entity Framework and DB 
public class ApplicationDbContext : IdentityDbContext<IdentityUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
    {
    }

    // Entities
    public DbSet<Country> Countries { get; set; } = null!;
    public DbSet<City> Cities { get; set; } = null!;
    //public DbSet<Currency> Currencys { get; set; }
    //public DbSet<Language> Languages { get; set; }
    //public DbSet<Flag> Flags { get; set; }
    public DbSet<Attraction> Attractions { get; set; } = null!;
    public DbSet<Hotel> Hotels { get; set; } = null!;
    public DbSet<BlogPost> BlogPosts { get; set; } = null!;
    public DbSet<BlogComment> BlogComments { get; set; } = null!;
    public DbSet<ContactMessage> ContactMessages { get; set; } = null!;
    public DbSet<UserMessage> UserMessages { get; set; } = null!;
    public DbSet<Favorite> Favorites { get; set; } = null!;
    public DbSet<Review> Reviews { get; set; } = null!;
    public DbSet<RefreshToken> RefreshTokens { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Country configuration
        modelBuilder.Entity<Country>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Name).IsRequired().HasMaxLength(100);
            entity.Property(e => e.Alpha2Code).IsRequired().HasMaxLength(2);
            entity.Property(e => e.Capital).HasMaxLength(100);
            entity.Property(e => e.Region).HasMaxLength(100);
            entity.HasMany(e => e.Cities).WithOne(c => c.Country).HasForeignKey(c => c.CountryId).OnDelete(DeleteBehavior.Cascade);
        });

        // Currency config
       /* modelBuilder.Entity<Currency>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Name).IsRequired().HasMaxLength(50);
            entity.Property(e => e.Code).IsRequired().HasMaxLength(5);
            entity.Property(e => e.Symbol).HasMaxLength(3);
            entity.HasOne(e => e.Country).WithMany(c => c.Currencies).HasForeignKey(e => e.CountryId).OnDelete(DeleteBehavior.Cascade);
        });

        // Language config
        modelBuilder.Entity<Language>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Name).IsRequired().HasMaxLength(50);
            entity.Property(e => e.Iso639_1).HasMaxLength(5);
            entity.Property(e => e.Iso639_2).HasMaxLength(5);
            entity.Property(e => e.NativeName).HasMaxLength(50);
            entity.HasOne(e => e.Country).WithMany(c => c.Languages).HasForeignKey(e => e.CountryId).OnDelete(DeleteBehavior.Cascade);
        });

        // Flag config
        modelBuilder.Entity<Flag>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasOne(e => e.Country).WithMany(c => c.Flags).HasForeignKey(e => e.CountryId).OnDelete(DeleteBehavior.Cascade);
        });*/

        // City configuration
        modelBuilder.Entity<City>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Name).IsRequired().HasMaxLength(100);
            entity.Property(e => e.CountryAlpha2Code).HasMaxLength(5);
            entity.Property(e => e.Description).HasMaxLength(2000);
            entity.HasOne(e => e.Country).WithMany(c => c.Cities).HasForeignKey(e => e.CountryId).OnDelete(DeleteBehavior.Cascade);
            entity.HasMany(e => e.Attractions).WithOne(a => a.City).HasForeignKey(a => a.CityId).OnDelete(DeleteBehavior.Cascade); 
            entity.HasMany(e => e.Hotels).WithOne(h => h.City).HasForeignKey(h => h.CityId).OnDelete(DeleteBehavior.Cascade);
        });

        // Attraction configuration
        modelBuilder.Entity<Attraction>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Name).IsRequired().HasMaxLength(150);
            entity.Property(e => e.Description).HasMaxLength(2000);
            entity.HasMany(e => e.Reviews).WithOne(r => r.Attraction).HasForeignKey(r => r.AttractionId).OnDelete(DeleteBehavior.Cascade);
            entity.HasMany(e => e.Favorites).WithOne(f => f.Attraction).HasForeignKey(f => f.AttractionId).OnDelete(DeleteBehavior.Cascade);
        });

        // Hotel configuration
        modelBuilder.Entity<Hotel>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Name).IsRequired().HasMaxLength(150);
            entity.Property(e => e.Address).IsRequired().HasMaxLength(250);
            entity.HasMany(e => e.Reviews).WithOne(r => r.Hotel).HasForeignKey(r => r.HotelId).OnDelete(DeleteBehavior.Cascade);
        });

        // BlogPost configuration
        modelBuilder.Entity<BlogPost>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Title).IsRequired().HasMaxLength(250);
            entity.Property(e => e.Content).IsRequired();
            entity.HasMany(e => e.Comments).WithOne(c => c.BlogPost).HasForeignKey(c => c.BlogPostId).OnDelete(DeleteBehavior.Cascade);
        });

        // BlogComment configuration
        modelBuilder.Entity<BlogComment>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Content).IsRequired().HasMaxLength(1000);
        });

        // ContactMessage configuration
        modelBuilder.Entity<ContactMessage>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Name).IsRequired().HasMaxLength(150);
            entity.Property(e => e.Email).IsRequired().HasMaxLength(256);
            entity.Property(e => e.Subject).IsRequired().HasMaxLength(250);
            entity.Property(e => e.Message).IsRequired();
        });

        // Favorite configuration
        modelBuilder.Entity<Favorite>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasOne(e => e.Attraction).WithMany(a => a.Favorites).HasForeignKey(e => e.AttractionId).OnDelete(DeleteBehavior.Cascade);
            entity.HasIndex(e => new { e.UserId, e.AttractionId }).IsUnique();
        });

        // Review configuration
        modelBuilder.Entity<Review>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Comment).HasMaxLength(1000);
            entity.Property(e => e.Rating).IsRequired();
        });

        // RefreshToken configuration
        modelBuilder.Entity<RefreshToken>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Token).IsRequired();
            entity.Property(e => e.UserId).IsRequired();
            entity.HasOne(e => e.User)
                  .WithMany()
                  .HasForeignKey(e => e.UserId)
                  .OnDelete(DeleteBehavior.Cascade);
            entity.HasIndex(e => e.Token).IsUnique();
        });

        // UserMessage configuration
        modelBuilder.Entity<UserMessage>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Subject).IsRequired().HasMaxLength(200);
            entity.Property(e => e.Content).IsRequired();
            entity.Property(e => e.SenderId).IsRequired();
            entity.Property(e => e.ReceiverId).IsRequired();

            entity.HasOne(e => e.Sender)
                  .WithMany()
                  .HasForeignKey(e => e.SenderId)
                  .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(e => e.Receiver)
                  .WithMany()
                  .HasForeignKey(e => e.ReceiverId)
                  .OnDelete(DeleteBehavior.Cascade);
        });
    }
}
