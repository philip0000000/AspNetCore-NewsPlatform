using AFHP_NewsSite.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace AFHP_NewsSite.Data.Seed
{
    /// <summary>
    /// Seeds realistic ArticleLikes based on engagement tiers.
    /// Supports any number of likeable article statuses.
    /// Tiers:
    ///   * 35% low    (1–3 likes)
    ///   * 20% medium (4–10 likes)
    ///   * 10% high   (10–40 likes)
    ///   * Remaining 0 likes
    ///
    /// After seeding, Article.Likes counters are rebuilt.
    /// </summary>
    public static class LikeSeeder
    {
        private static readonly Random _rand = new();

        private static readonly string[] LikeableStatuses =
{
            ArticleStatusIds.Published,
            ArticleStatusIds.Archived
            // Add more if needed later
        };

        /// <summary>
        /// Main entry point called by SeedData.InitializeAsync().
        /// Seeds likes for all configured likeable article categories.
        /// IMPORTANT: Publishes first articles, then Archived articles are seeded with likes.
        /// </summary>
        public static async Task SeedLikesAsync(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            // Ensure all articles start with 0 likes before applying distribution
            foreach (var a in context.Articles)
                a.Likes = 0;
            await context.SaveChangesAsync();

            // Remove previous likes (idempotent)
            if (await context.ArticleLikes.AnyAsync())
            {
                context.ArticleLikes.RemoveRange(context.ArticleLikes);
                await context.SaveChangesAsync();
            }

            // Load users
            var users = await userManager.Users
                .Where(u => u.IsActive)
                .AsNoTracking()
                .ToListAsync();

            if (!users.Any())
                return;

            // STATUS ORDER: Published first, then Archived
            var likeableStatusIds = await context.ArticleStatuses
                .Where(s => LikeableStatuses.Contains(s.StatusName))
                .OrderBy(s => s.StatusName == ArticleStatusIds.Published ? 0 :
                              s.StatusName == ArticleStatusIds.Archived ? 1 : 2)
                .Select(s => s.Id)
                .ToListAsync();

            var allLikes = new List<ArticleLike>();

            foreach (var statusId in likeableStatusIds)
            {
                // Load articles by status
                var articles = await context.Articles
                    .Where(a => a.ArticleStatusId == statusId)
                    .AsNoTracking()
                    .ToListAsync();

                if (!articles.Any())
                    continue;

                // Pick random 65%
                var picked = PickPercentage(articles, 65);

                // Add likes
                AddTieredLikes(picked, users, allLikes);
            }

            // Save likes to DB
            if (allLikes.Any())
            {
                await context.ArticleLikes.AddRangeAsync(allLikes);
                await context.SaveChangesAsync();
            }

            // Recalculate cached counters
            await RebuildLikeCountersAsync(context);
        }

        // Helper: pick X% of articles at random
        private static List<Article> PickPercentage(List<Article> source, int percent)
        {
            if (source.Count == 0)
                return new List<Article>();

            int take = (int)Math.Ceiling(source.Count * (percent / 100.0));

            return source
                .OrderBy(_ => _rand.Next())
                .Take(take)
                .ToList();
        }

        // Helper: create likes in tiers, a article can not have more likes then views
        private static void AddTieredLikes(
    List<Article> articles,
    List<ApplicationUser> users,
    List<ArticleLike> output)
        {
            if (!articles.Any() || !users.Any())
                return;

            int total = articles.Count;

            int lowCount = (int)(total * 0.35);
            int medCount = (int)(total * 0.20);
            int highCount = (int)(total * 0.10);

            var shuffled = articles.OrderBy(_ => _rand.Next()).ToList();

            var lowGroup = shuffled.Take(lowCount).ToList();
            var mediumGroup = shuffled.Skip(lowCount).Take(medCount).ToList();
            var highGroup = shuffled.Skip(lowCount + medCount).Take(highCount).ToList();

            void AddLikes(List<Article> group, int min, int max)
            {
                foreach (var a in group)
                {
                    // Random likes for tier
                    int n = _rand.Next(min, max + 1);

                    // Enforce: likes <= views
                    if (a.Views <= 0)
                        n = 0;
                    else
                        n = Math.Min(n, a.Views);

                    if (n == 0) continue;

                    // Pick random distinct users
                    var selectedUsers = users
                        .OrderBy(_ => _rand.Next())
                        .Take(Math.Min(n, users.Count))
                        .ToList();

                    foreach (var u in selectedUsers)
                    {
                        output.Add(new ArticleLike
                        {
                            ArticleId = a.Id,
                            UserId = u.Id
                        });
                    }
                }
            }

            AddLikes(lowGroup, 1, 3);
            AddLikes(mediumGroup, 4, 10);
            AddLikes(highGroup, 10, 40);
        }

        /// <summary>
        /// Fully rebuilds Article.Likes based on ArticleLikes rows.
        /// </summary>
        public static async Task RebuildLikeCountersAsync(ApplicationDbContext context)
        {
            var counts = await context.ArticleLikes
                .GroupBy(l => l.ArticleId)
                .Select(g => new { g.Key, Count = g.Count() })
                .ToDictionaryAsync(x => x.Key, x => x.Count);

            var all = await context.Articles.ToListAsync();

            foreach (var a in all)
                a.Likes = counts.TryGetValue(a.Id, out var c) ? c : 0;

            await context.SaveChangesAsync();
        }
    }
}
