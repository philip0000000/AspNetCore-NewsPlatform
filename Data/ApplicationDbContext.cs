using AFHP_NewsSite.Models;
using AFHP_NewsSite.Models.DTOs;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Stripe.Climate;
using System.Reflection.Emit;

namespace AFHP_NewsSite.Data
{
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<Article> Articles => Set<Article>();
        public DbSet<Category> Categories => Set<Category>();
        public DbSet<Subscription> Subscriptions => Set<Subscription>();
        public DbSet<SubscriptionType> SubscriptionTypes => Set<SubscriptionType>();
        public DbSet<ArticleStatus> ArticleStatuses => Set<ArticleStatus>();
        public DbSet<WeatherForecast> WeatherForecasts => Set<WeatherForecast>();
        public DbSet<HistoricalData> HistoricalData => Set<HistoricalData>();

        protected override void OnModelCreating(ModelBuilder b)
        {
            base.OnModelCreating(b);

            // Ensure RegistrationDate defaults to current UTC in the DB
            b.Entity<ApplicationUser>()
             .Property(u => u.RegistrationDate)
             .HasDefaultValueSql("SYSUTCDATETIME()") // or "GETUTCDATE()"
             .ValueGeneratedOnAdd();

            // Unique constraints and relationships
            b.Entity<Article>().HasIndex(x => x.Slug).IsUnique();
            b.Entity<Category>().HasIndex(x => x.Name).IsUnique();

            b.Entity<Article>()
            .HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(a => a.AuthorId)
            .OnDelete(DeleteBehavior.Restrict);

            b.Entity<Article>()
            .HasOne(a => a.Author)
            .WithMany()
            .HasForeignKey(a => a.AuthorId)
            .OnDelete(DeleteBehavior.Restrict);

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

            b.Entity<UserSummaryDto>()
            .ToView((string?)null) // no table/view
            .HasNoKey();
        }
    }
}
