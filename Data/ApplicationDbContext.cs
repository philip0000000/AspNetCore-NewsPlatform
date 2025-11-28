using AFHP_NewsSite.Models;
using AFHP_NewsSite.Models.DTOs;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using System.Reflection.Emit;

namespace AFHP_NewsSite.Data
{
    public class ApplicationDbContext
        : IdentityDbContext<ApplicationUser, ApplicationRole, string>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<Article> Articles => Set<Article>();
        public DbSet<ArticleLike> ArticleLikes => Set<ArticleLike>();
        public DbSet<Category> Categories => Set<Category>();
        public DbSet<Subscription> Subscriptions => Set<Subscription>();
        public DbSet<SubscriptionType> SubscriptionTypes => Set<SubscriptionType>();
        public DbSet<ArticleStatus> ArticleStatuses => Set<ArticleStatus>();
        public DbSet<WeatherForecast> WeatherForecasts => Set<WeatherForecast>();
        public DbSet<HistoricalData> HistoricalData => Set<HistoricalData>();
        public DbSet<ClaimMaster> ClaimMasters => Set<ClaimMaster>();

        protected override void OnModelCreating(ModelBuilder b)
        {
            base.OnModelCreating(b);
          
            // map to existing table name
            b.Entity<ClaimMaster>().ToTable("ClaimMaster");

            // One like per user per article
            b.Entity<ArticleLike>()
                .HasIndex(x => new { x.ArticleId, x.UserId })
                .IsUnique();

            // Link Subscription to ClaimMaster safely; prevent accidental cascade deletes
            b.Entity<Subscription>()
             .HasOne(s => s.ClaimMaster)
             .WithMany()
             .HasForeignKey(s => s.ClaimMasterId)
             .OnDelete(DeleteBehavior.Restrict);

            // Ensure RegistrationDate defaults to current UTC in the DB
            b.Entity<ApplicationUser>()
             .Property(u => u.RegistrationDate)
             .HasDefaultValueSql("SYSUTCDATETIME()") // or "GETUTCDATE()"
             .ValueGeneratedOnAdd();

            // Unique constraints and relationships
            b.Entity<Article>().HasIndex(x => x.Slug).IsUnique();
            b.Entity<Category>().HasIndex(x => x.Name).IsUnique();

            // Each article is written by one user. One user can have many articles.
            // Do not delete articles when a user is removed.
            b.Entity<Article>()
            .HasOne(a => a.Author)
            .WithMany()
            .HasForeignKey(a => a.AuthorId)
            .OnDelete(DeleteBehavior.Restrict);

            // UserSummaryDto is used only for read operations (projection).
            // It does not have its own table in the database.
            b.Entity<UserSummaryDto>()
            .ToView((string?)null) // no table/view
            .HasNoKey();

            // WeatherForecast values
            b.Entity<WeatherForecast>().Property(p => p.Humidity).HasPrecision(5, 2);
            b.Entity<WeatherForecast>().Property(p => p.TemperatureC).HasPrecision(6, 2);
            b.Entity<WeatherForecast>().Property(p => p.TemperatureF).HasPrecision(6, 2);
            b.Entity<WeatherForecast>().Property(p => p.WindSpeed).HasPrecision(6, 2);

            // HistoricalData values
            b.Entity<HistoricalData>().Property(p => p.Humidity).HasPrecision(5, 2);
            b.Entity<HistoricalData>().Property(p => p.Temperature).HasPrecision(8, 3);

            // Seed ArticleStatus values
            b.Entity<ArticleStatus>().HasData(
                new ArticleStatus { Id = 1, StatusName = "Draft" },
                new ArticleStatus { Id = 2, StatusName = "Review" },
                new ArticleStatus { Id = 3, StatusName = "Approved" },
                new ArticleStatus { Id = 4, StatusName = "Published" },
                new ArticleStatus { Id = 5, StatusName = "Archived" },
                new ArticleStatus { Id = 6, StatusName = "Rejected" }
            );

            b.Entity<Payment>()
            .Property(p => p.PaymentProcessor)
            .HasConversion<string>();
        }
    }
}
