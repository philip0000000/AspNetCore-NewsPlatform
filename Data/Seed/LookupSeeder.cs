using AFHP_NewsSite.Models;
using Microsoft.EntityFrameworkCore;

namespace AFHP_NewsSite.Data.Seed
{
    public static class LookupSeeder
    {
        public static async Task SeedAsync(ApplicationDbContext context)
        {
            await SeedCategoriesAsync(context);
            await SeedArticleStatusesAsync(context);
        }

        private static async Task SeedCategoriesAsync(ApplicationDbContext context)
        {
            // Check if there are no categories in the database
            if (await context.Categories.AnyAsync())
                return;

            // If no categories exist yet, add default categories for the news site
            await context.Categories.AddRangeAsync(
                new Category { Name = "Local" },
                new Category { Name = "Sweden" },
                new Category { Name = "World" },
                new Category { Name = "Economy" },
                new Category { Name = "Sport" },
                new Category { Name = "Weather" }
            );

            await context.SaveChangesAsync(); // Save to database
        }

        private static async Task SeedArticleStatusesAsync(ApplicationDbContext context)
        {
            // Check if there are no article statuses in the database
            if (!await context.ArticleStatuses.AnyAsync())
            {
                // If no article statuses exist yet, add default statuses for the news site
                await context.ArticleStatuses.AddRangeAsync(
                    new ArticleStatus { StatusName = ArticleStatusIds.Draft },
                    new ArticleStatus { StatusName = ArticleStatusIds.Review },
                    new ArticleStatus { StatusName = ArticleStatusIds.Published },
                    new ArticleStatus { StatusName = ArticleStatusIds.Archived },
                    new ArticleStatus { StatusName = ArticleStatusIds.Approved },
                    new ArticleStatus { StatusName = ArticleStatusIds.Rejected }
                );
                await context.SaveChangesAsync(); // Save to database
            }

            // Makes sure the “Review” status exists even if the database already had other statuses.
            // (Can prevents crashes when Editor dashboard loads.)
            if (!await context.ArticleStatuses.AnyAsync(s => s.StatusName == ArticleStatusIds.Review))
            {
                context.ArticleStatuses.Add(new ArticleStatus { StatusName = ArticleStatusIds.Review });
                await context.SaveChangesAsync();
            }

            if (!await context.ArticleStatuses.AnyAsync(s => s.StatusName == ArticleStatusIds.Rejected))
            {
                context.ArticleStatuses.Add(new ArticleStatus { StatusName = ArticleStatusIds.Rejected });
                await context.SaveChangesAsync();
            }
        }
    }
}
