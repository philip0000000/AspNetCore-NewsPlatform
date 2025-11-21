using AFHP_NewsSite.Data;
using AFHP_NewsSite.Data.Seed;
using AFHP_NewsSite.Enums;
using AFHP_NewsSite.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

public static class SeedData
{
    private static readonly Random _rand = new();

    public static async Task InitializeAsync(IServiceProvider services)
    {
        var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger("SeedData");
        var env = services.GetRequiredService<IHostEnvironment>();
        var config = services.GetRequiredService<IConfiguration>();

        // Prevent seeding when using Azure SQL
        var useAzure = config.GetValue<bool>("UseAzureDb");

        // Allow seeding ONLY when:
        // * Environment is Development
        // * AND we are using Local DB
        if (!env.IsDevelopment() || useAzure)
        {
            logger.LogInformation("Skipping database seed: environment is not Development.");
            return;
        }

        try
        {
            // Get the database and identity services from the system (Dependency Injection(DI) container).
            // These are needed to add users, roles, and data to the database.
            var context = services.GetRequiredService<ApplicationDbContext>();
            var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
            var roleManager = services.GetRequiredService<RoleManager<ApplicationRole>>();

            // Seed roles and basic users (Writer, Editor, Admin, Reader)
            await RolesAndUsersSeeder.SeedAsync(userManager, roleManager);
            // Seed subscription types and demo subscription history
            await SubscriptionSeeder.SeedAsync(context, userManager);
            // Seed categories and article statuses
            await LookupSeeder.SeedAsync(context);
            // Seed example articles for the news site
            await ArticleSeeder.SeedAsync(context, userManager);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error occurred while seeding the database.");
            throw;
        }
    }

    private static readonly string[] _readerFirstNames =
    {
        "Anna", "Johan", "Sara", "Erik", "Lina",
        "Fredrik", "Emma", "Oskar", "Maja", "Karin"
    };

    private static readonly string[] _readerLastNames =
    {
        "Svensson", "Johansson", "Nilsson", "Larsson", "Karlsson",
        "Bergström", "Lindgren", "Lundqvist", "Andersson", "Holm"
    };

    /// <summary>
    /// Creates many Reader users for test.
    /// Makes randome combination names for the first 100 users.
    /// After that uses Reader1@example.com, Reader2@example.com, etc.
    /// Each user gets password "123", Reader role,
    /// and one random subscription.
    /// </summary>
    public static async Task SeedStressReadersAsync(IServiceProvider services, int readerCount)
    {
        var config = services.GetRequiredService<IConfiguration>();
        var env = services.GetRequiredService<IHostEnvironment>();

        // Do not use this method if we are using Azure
        if (!env.IsDevelopment() || config.GetValue<bool>("UseAzureDb"))
            return;

        var context = services.GetRequiredService<ApplicationDbContext>();
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
        var roleManager = services.GetRequiredService<RoleManager<ApplicationRole>>();

        // Make sure roles exist (Reader, Writer, Editor, Admin)
        await RolesAndUsersSeeder.SeedAsync(userManager, roleManager);

        // Load subscription types (Basic / Premium / Premium Plus)
        var subTypes = await context.SubscriptionTypes.ToListAsync();
        if (!subTypes.Any())
        {
            // Ensure base subscription types exist first
            await SubscriptionSeeder.SeedAsync(context, userManager);
            subTypes = await context.SubscriptionTypes.ToListAsync();
        }

        // Keep track of existing emails so we do not collide
        var existingEmails = await userManager.Users
            .Select(u => u.Email!)
            .ToListAsync();

        var usedEmails = new HashSet<string>(existingEmails, StringComparer.OrdinalIgnoreCase);

        var created = 0;
        var index = 0;

        while (created < readerCount)
        {
            string firstName;
            string lastName;
            string email;

            // First 100 users: combine first/last names
            if (index < _readerFirstNames.Length * _readerLastNames.Length)
            {
                var firstIndex = index % _readerFirstNames.Length;
                var lastIndex = (index / _readerFirstNames.Length) % _readerLastNames.Length;

                firstName = _readerFirstNames[firstIndex];
                lastName = _readerLastNames[lastIndex];
                email = $"{firstName.ToLowerInvariant()}.{lastName.ToLowerInvariant()}@example.com";
            }
            else
            {
                // After 100, use Reader1@example.com, Reader2@example.com, etc
                var num = index - (_readerFirstNames.Length * _readerLastNames.Length) + 1;
                firstName = "Reader";
                lastName = num.ToString();
                email = $"reader{num}@example.com";
            }

            index++;

            if (usedEmails.Contains(email))
            {
                // skip and try next index
                continue;
            }

            usedEmails.Add(email);

            var user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                FirstName = firstName,
                LastName = lastName,
                IsActive = true
            };

            var hasher = new PasswordHasher<ApplicationUser>();
            user.PasswordHash = hasher.HashPassword(user, "123"); // dev only

            var createResult = await userManager.CreateAsync(user);
            if (!createResult.Succeeded)
            {
                // if this fails, skip and try next index
                continue;
            }

            // Give the user the Reader role
            await userManager.AddToRoleAsync(user, Roles.Reader);

            // Add one random subscription per user
            var type = subTypes[_rand.Next(subTypes.Count)];
            var now = DateTime.UtcNow;
            var createdDate = now.AddDays(-_rand.Next(1, 60));
            var paidUntil = createdDate.AddDays(30);

            var payment = new Payment
            {
                PaymentProcessor = PaymentProcessor.Card,
                PaidUntilUtc = paidUntil,
                NextBillingUtc = paidUntil
            };

            var sub = new Subscription
            {
                UserId = user.Id,
                SubscriptionTypeId = type.Id,
                Price = type.Price,
                Created = createdDate,
                Expires = paidUntil.AddDays(3), // simple grace period
                IsPaid = true,
                IsActive = paidUntil > now,
                Payment = payment
            };

            context.Subscriptions.Add(sub);

            created++;
        }

        await context.SaveChangesAsync();
    }

    private static readonly string[] _stressImageUrls =
    {
        "https://fastly.picsum.photos/id/1033/1200/600.jpg?hmac=OOZdwKXcCU-uwDx_v4LW7bcgZjKQwCH0vM6FRBFyI5c",
        "https://fastly.picsum.photos/id/729/1200/600.jpg?hmac=p-mDNg8bFHKQYAH1VoHghNEpos9XZ5T7YYDCYVaFCfM",
        "https://fastly.picsum.photos/id/677/1200/600.jpg?hmac=RVU4B10c6nl1C9tXGa-iDo-Y9bm_MWS5DzMFPl8MIBg",
        "https://fastly.picsum.photos/id/701/1200/600.jpg?hmac=LSTKn_6YTAXnSsiJBabubu8nqnMlye1ty-1-pj_Ldtg",
        "https://fastly.picsum.photos/id/648/1200/600.jpg?hmac=FyQnlic3Yyrm1-zZrQFhBhMhdcC6I_unu-L5ILBvVfg",
        "https://fastly.picsum.photos/id/102/1200/600.jpg?hmac=QNclXkIUydKOl9ZYpra9E-8Z78ef-xI9KvZoBaUC8KI",
        "https://fastly.picsum.photos/id/361/1200/600.jpg?hmac=fUVwd68Sm9P_wEtyW7msPiTqUgaksP7pgK78vyeCrEM",
        "https://fastly.picsum.photos/id/780/1200/600.jpg?hmac=gptcDtikW05f4gNRAy29LItG4-39pl2CVDCyV20ODdQ",
        "https://fastly.picsum.photos/id/161/1200/600.jpg?hmac=fctFw8K-0UY3q9zqesj3XLM5LZsUJ6F6IHTyXbP3cHU",
        "https://fastly.picsum.photos/id/1080/1200/600.jpg?hmac=iJWq7CNriM9g9ZcP9oRaV9rj5VMqlpveULjMyMnTSmw",
        "https://fastly.picsum.photos/id/986/1200/600.jpg?hmac=QO7eL1WFz2eZPTNMYiSxilEyGoh2gYPz7LeSSsLjgSE",
        "https://fastly.picsum.photos/id/357/1200/600.jpg?hmac=Nb-xLFW9LVd4PZkZo8DKn8Xcy8qfI7WxfG3lo_xvmcw",
        "https://fastly.picsum.photos/id/183/1200/600.jpg?hmac=3rwdRC8CRcdwQYK45cM1MBXyUkKnfe1k1NmCoBPZJDU",
        "https://fastly.picsum.photos/id/738/1200/600.jpg?hmac=5JvToLC4iW4G6sLUXk3TdKwUVDYO18Sg0QpNUv0utiQ",
        "https://fastly.picsum.photos/id/958/1200/600.jpg?hmac=ScMkHzHsrAvsuHhUmeKtca4-Ikg78Alj-uHfU37Whe8",
        "https://fastly.picsum.photos/id/326/1200/600.jpg?hmac=4aRxo3uN7OicqKB8JXo3DbKjY_xxOINIvx5V4ahw7C4",
        "https://fastly.picsum.photos/id/610/1200/600.jpg?hmac=MG9SCadMc9g2ZzM7AcOiXNwX8BPHgYH16tfirNCdOWo",
        "https://fastly.picsum.photos/id/181/1200/600.jpg?hmac=kkeA1uHfStqebGuXU9UNrvRsLYHnTNXoD59-0LzIy7Q",
        "https://fastly.picsum.photos/id/459/1200/600.jpg?hmac=-yzUFNaCIcPmswFBgWIfDh8kirCAntbghfYsx8830Go",
        "https://fastly.picsum.photos/id/700/1200/600.jpg?hmac=mraWnKSxwSMxHs-QZr0IAx-9ZgQ-St0anADu8RhBlkc",
        "https://fastly.picsum.photos/id/1038/1200/600.jpg?hmac=KFytytb1D_JXuo06v3BIUkrtFlyxb3pbPmmcKfs2mvM",
        "https://fastly.picsum.photos/id/369/1200/600.jpg?hmac=gWrImNDESWbtYPwWCtXt9tSHRr6pRb95CCY0CKKC6rM",
        "https://fastly.picsum.photos/id/108/1200/600.jpg?hmac=OBgxV_03HYA343nPffVgn9eKwJdLi1_9Nk2ScqH4lu4",
        "https://fastly.picsum.photos/id/564/1200/600.jpg?hmac=VbbOT_6tVysZ9f_nI6QdTfQJ-YWQGVMm3Fkjm8LYt1o",
        "https://fastly.picsum.photos/id/926/1200/600.jpg?hmac=VKZos9yOST8Fr5x31zesZVJH989te5kS8l7yJtfyUAE",
    };

    private static readonly string[] _loremParagraphs =
    {
        "Lorem ipsum dolor sit amet, consectetur adipiscing elit. Quisque sollicitudin dignissim lobortis. Donec imperdiet ligula at mollis pulvinar. Sed ultricies faucibus mauris, sed consectetur enim rutrum vel. Lorem ipsum dolor sit amet, consectetur adipiscing elit. Nunc est lorem, molestie ac commodo in, dignissim et eros. Vivamus commodo luctus congue. Proin tincidunt sapien vel sem dignissim venenatis. Donec ultrices viverra quam id dignissim. Ut iaculis a metus et efficitur. Proin mollis mauris ac nisi tempor, nec vulputate elit finibus. Curabitur eleifend turpis massa, quis rhoncus augue fringilla at. Nunc vel sapien quis purus laoreet gravida.\n\n",

        "Curabitur eleifend eros lectus, in porttitor risus porta quis. Donec enim arcu, posuere ut hendrerit a, pharetra eget urna. Praesent in eleifend libero. Curabitur non velit non tortor tempor volutpat. Ut ullamcorper, nisi sed vestibulum tempus, eros justo tempus urna, varius congue sapien lacus tincidunt risus. Quisque et cursus elit, non mattis velit. In hac habitasse platea dictumst. Nullam sagittis et eros id sagittis. Ut volutpat fermentum rhoncus. Proin tempor congue porttitor. Vivamus commodo diam magna, vitae dapibus felis tincidunt at. Duis luctus ac neque sollicitudin bibendum. Vivamus ornare enim eu ipsum porta, non condimentum est tristique. Cras nec purus pharetra, dictum lacus eget, eleifend velit. Fusce purus metus, varius id lacus vel, aliquet laoreet nisi. Vivamus lacinia ut orci vel fermentum.\n\n",

        "Vivamus nibh lorem, feugiat eu ultrices in, posuere nec magna. Proin varius tellus et imperdiet finibus. Duis eu elementum tortor. Pellentesque sed semper lorem. Aliquam hendrerit nisl magna. Donec at pharetra magna, et maximus lorem. Pellentesque habitant morbi tristique senectus et netus et malesuada fames ac turpis egestas. Nullam vehicula turpis vel libero dapibus porttitor. Vestibulum sed ornare diam. Maecenas non erat non tortor varius congue. Etiam tempus, quam sit amet pharetra gravida, massa odio commodo justo, ac fringilla justo turpis in eros. Pellentesque ac diam laoreet, congue nulla vitae, cursus purus. Morbi tempor consequat enim, quis lacinia neque luctus ac. Curabitur tortor orci, laoreet sit amet hendrerit sit amet, interdum vitae risus. Fusce blandit sed diam quis suscipit.\n\n",

        "Nunc aliquet commodo lectus, vitae luctus ex mattis egestas. Integer sagittis neque sed diam facilisis imperdiet. Donec in nibh urna. Vestibulum vestibulum dolor lacus, nec sollicitudin diam viverra in. Ut eu tortor id ante mattis aliquet sed id magna. Fusce eget vehicula mauris. Curabitur non urna iaculis mi ornare sollicitudin eget eget odio. Nam venenatis sem a nunc ornare volutpat. Maecenas ornare sagittis justo sed mollis. Duis suscipit, nisi non sodales suscipit, arcu libero aliquam magna, vel volutpat nibh sapien eu ex. Morbi aliquet metus id mi dapibus, sed malesuada augue euismod. Vestibulum in pretium arcu, eu bibendum tortor. In id vehicula massa.\n\n",

        "Morbi hendrerit nulla ex. Praesent ultricies nec justo non eleifend. Vestibulum semper bibendum leo, et euismod orci porttitor non. In hendrerit ligula ut accumsan ultricies. Nunc sodales laoreet tortor, sed faucibus nisi aliquam laoreet. Etiam volutpat sapien et sagittis fermentum. Curabitur sed rhoncus mauris, at ultrices enim. Aenean interdum nunc massa, et tristique nisl volutpat sed. Morbi eget faucibus quam, iaculis feugiat dolor. In posuere eros in ligula commodo malesuada."
    };

    /// <summary>
    /// Generates a specified number of articles with randomized data,
    /// including content length, images, categories, statuses, authors, dates,
    /// and engagement metrics.
    /// </summary>
    public static async Task SeedStressArticlesAsync(IServiceProvider services, int articleCount)
    {
        if (articleCount <= 0) return;

        var config = services.GetRequiredService<IConfiguration>();
        var env = services.GetRequiredService<IHostEnvironment>();

        // Do not use this method if we are using Azure
        if (!env.IsDevelopment() || config.GetValue<bool>("UseAzureDb"))
            return;

        var context = services.GetRequiredService<ApplicationDbContext>();
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();

        // We assume base lookup and users are already seeded by InitializeAsync
        var categories = await context.Categories.AsNoTracking().ToListAsync();
        var statuses = await context.ArticleStatuses.AsNoTracking().ToListAsync();
        var authors = await userManager.Users.AsNoTracking().ToListAsync();

        if (!categories.Any() || !statuses.Any() || !authors.Any())
            return; // nothing to work with

        var existingCount = await context.Articles.CountAsync();
        var utcNow = DateTime.UtcNow;

        var newArticles = new List<Article>();

        for (int i = 0; i < articleCount; i++)
        {
            var articleIndex = existingCount + i + 1;   // 1-based for Article1, Article2…

            // Headline and slug
            var headline = $"Article{articleIndex}";
            var slugBase = $"article-{articleIndex}";
            var slug = $"{slugBase}-{Guid.NewGuid().ToString("N").Substring(0, 6)}".ToLowerInvariant();

            // Random paragraphs: 1–5
            var paragraphCount = _rand.Next(1, 6);
            paragraphCount = Math.Min(paragraphCount, _loremParagraphs.Length);

            var contentBuilder = new System.Text.StringBuilder();
            for (int p = 0; p < paragraphCount; p++)
            {
                if (p > 0) contentBuilder.AppendLine().AppendLine();
                contentBuilder.Append(_loremParagraphs[p]);
            }

            var content = contentBuilder.ToString();

            // Summary = first ~250 chars
            var maxSummaryLength = 250;
            var summary = content.Length > maxSummaryLength
                ? content.Substring(0, maxSummaryLength) + "..."
                : content;

            // Random category
            var category = categories[_rand.Next(categories.Count)];

            // Random status
            var status = statuses[_rand.Next(statuses.Count)];
            var statusName = status.StatusName;

            // Random dates (last 160 days)
            var created = utcNow.AddDays(-_rand.Next(1, 160));
            var lastEdited = created.AddHours(_rand.Next(0, 72));

            DateTime? published = null;
            if (string.Equals(statusName, ArticleStatusIds.Published, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(statusName, ArticleStatusIds.Archived, StringComparison.OrdinalIgnoreCase))
            {
                var maxHours = (int)Math.Max(1, (utcNow - created).TotalHours);
                published = created.AddHours(_rand.Next(0, maxHours));
                if (lastEdited < published.Value)
                {
                    lastEdited = published.Value.AddMinutes(_rand.Next(0, 180));
                }
            }
            else
            {
                // Draft / Review: keep PublishedTime null
                published = null;
            }

            // Random author (any user)
            var author = authors[_rand.Next(authors.Count)];

            // Views / Likes
            int views;
            int likes;

            // Draft articles start with 0 views
            if (string.Equals(statusName, ArticleStatusIds.Draft, StringComparison.OrdinalIgnoreCase))
            {
                views = 0;
                likes = 0;
            }
            else
            {
                views = _rand.Next(0, 5000);
                likes = views == 0
                    ? 0
                    : _rand.Next(0, Math.Min(views + 1, 500)); // cannot exceed views
            }

            // Editor's choice: only for published, random 20 %
            var isEditorChoice =
                string.Equals(statusName, ArticleStatusIds.Published, StringComparison.OrdinalIgnoreCase) &&
                _rand.NextDouble() < 0.2;

            // Cycle image URLs
            var imageUrl = _stressImageUrls.Length > 0
                ? _stressImageUrls[i % _stressImageUrls.Length]
                : "https://fastly.picsum.photos/id/454/1200/600.jpg?hmac=6h4_3ygfuD00No8Mm96H7n56KsI4aAY3Ci6kbjjTqcg"; // default image

            var article = new Article
            {
                AuthorId = author.Id,
                CreatedTime = created,
                LastEditedTime = lastEdited,
                PublishedTime = published,
                Slug = slug,
                Headline = headline,
                ContentSummary = summary,
                Content = content,
                Views = views,
                Likes = likes,
                ImageUrl = imageUrl,
                CategoryId = category.Id,
                ArticleStatusId = status.Id,
                IsEditorChoice = isEditorChoice
            };

            newArticles.Add(article);
        }

        await context.Articles.AddRangeAsync(newArticles);
        await context.SaveChangesAsync();
    }
}
