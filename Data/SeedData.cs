using AFHP_NewsSite.Enums;
using AFHP_NewsSite.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;   // IHostEnvironment
using Microsoft.Extensions.Logging;   // ILoggerFactory

namespace AFHP_NewsSite.Data
{
    // This class adds start-up data (roles, user, categories, articles) to the database.
    // (It helps the site work right away, even before real data is added)
    public static class SeedData
    {
        // This method runs once when the app starts.
        // It adds start-up data only if the database tables are empty.
        public static async Task InitializeAsync(IServiceProvider services)
        {
            var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger("SeedData");
            var env = services.GetRequiredService<IHostEnvironment>();

            // Prevent seeding in production
            if (!env.IsDevelopment())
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

                // --- Roles (minimal for authoring) ---
                // Create the default user roles for the site if they do not exist yet
                // These roles control what users can do (Reader, Writer, Editor, Admin)
                var roles = new[] { Roles.Reader, Roles.Writer, Roles.Editor, Roles.Admin };
                // Go through each role name and check if it exists in the database.
                foreach (var role in roles)
                {
                    if (!await roleManager.RoleExistsAsync(role))
                    {
                        // Role not found, so create a new ApplicationRole with metadata 
                        // (used to manage roles more cleanly in Admin UI and permissions pages).
                        await roleManager.CreateAsync(new ApplicationRole
                        {
                            Name = role,
                            NormalizedName = role.ToUpperInvariant(),
                            Description = role switch
                            {
                                Roles.Admin => "Full access; manage users & roles",
                                Roles.Editor => "Publish and manage articles",
                                Roles.Writer => "Create and edit drafts",
                                Roles.Reader => "Default site reader",
                                _ => null
                            },
                            IsActive = true,
                            CreatedOn = DateTime.UtcNow
                        });
                    }
                }

                // --- Ensure a Writer user exists (owner of seeded articles) ---
                async Task<ApplicationUser> EnsureWriterAsync(string email, string first, string last)
                {
                    // Check if a Writer user already exists
                    var u = await userManager.Users.FirstOrDefaultAsync(x => x.Email == email);
                    if (u != null) return u;

                    // Writer user not found, create a new Writer user.
                    u = new ApplicationUser
                    {
                        UserName = email,
                        Email = email,
                        EmailConfirmed = true,
                        FirstName = first,
                        LastName = last,
                        IsActive = true
                    };

                    // Create the user with a simple dev password (only for testing).
                    //await userManager.CreateAsync(writer, "P@ssw0rd!");

                    // This is for one-time seeding only. Otherwise, passwords must follow the default rules:
                    // 6 characters, 1 uppercase, 1 lowercase, 1 digit, and 1 non-alphanumeric character
                    var hasher = new PasswordHasher<ApplicationUser>();
                    u.PasswordHash = hasher.HashPassword(u, "123");
                    await userManager.CreateAsync(u);

                    // Give the user the Writer role.
                    await userManager.AddToRoleAsync(u, Roles.Writer);

                    return u;
                }

                // Create 3 writers
                var w1 = await EnsureWriterAsync("writer@example.com", "Seed", "Writer");
                var w2 = await EnsureWriterAsync("writer2@example.com", "Alex", "Writer");
                var w3 = await EnsureWriterAsync("writer3@example.com", "Maya", "Writer");

                // --- Ensure staff users (Editor/Admin) ---
                async Task<ApplicationUser> EnsureStaffAsync(string email, string first, string last, string role)
                {
                    var u = await userManager.Users.FirstOrDefaultAsync(x => x.Email == email);
                    if (u == null)
                    {
                        u = new ApplicationUser
                        {
                            UserName = email,
                            Email = email,
                            EmailConfirmed = true,
                            FirstName = first,
                            LastName = last,
                            IsActive = true
                        };

                        // dev-only password
                        var hasher = new PasswordHasher<ApplicationUser>();
                        u.PasswordHash = hasher.HashPassword(u, "123");
                        await userManager.CreateAsync(u);
                    }

                    // make sure role assignment exists (idempotent)
                    if (!await userManager.IsInRoleAsync(u, role))
                        await userManager.AddToRoleAsync(u, role);

                    return u;
                }

                // seed one Editor and one Admin
                var editor = await EnsureStaffAsync("editor@example.com", "Eda", "Editor", Roles.Editor);
                var admin = await EnsureStaffAsync("admin@example.com", "Adam", "Admin", Roles.Admin);

                // --- Subscription Types ---
                if (!await context.SubscriptionTypes.AnyAsync())
                {
                    await context.SubscriptionTypes.AddRangeAsync(
                        new SubscriptionType { TypeName = "Basic", Description = "Basic plan", Price = 1m },
                        new SubscriptionType { TypeName = "Premium", Description = "Premium plan", Price = 99m },
                        new SubscriptionType { TypeName = "Premium Plus", Description = "Premium plus plan", Price = 149m }
                    );
                    await context.SaveChangesAsync();
                }

                var basic = await context.SubscriptionTypes.SingleAsync(t => t.TypeName == "Basic");
                var premium = await context.SubscriptionTypes.SingleAsync(t => t.TypeName == "Premium");
                var premiumPlus = await context.SubscriptionTypes.SingleAsync(t => t.TypeName == "Premium Plus");

                // helper to ensure a user exists
                async Task<ApplicationUser> EnsureUserAsync(string email, string fn, string ln)
                {
                    var u = await userManager.Users.FirstOrDefaultAsync(x => x.Email == email);
                    if (u != null) return u;

                    u = new ApplicationUser
                    {
                        UserName = email,
                        Email = email,
                        EmailConfirmed = true,
                        FirstName = fn,
                        LastName = ln,
                        IsActive = true
                    };

                    var hasher = new PasswordHasher<ApplicationUser>();
                    u.PasswordHash = hasher.HashPassword(u, "123"); // dev only
                    await userManager.CreateAsync(u);
                    await userManager.AddToRoleAsync(u, Roles.Reader);
                    return u;
                }

                // demo readers
                var uAlice = await EnsureUserAsync("alice@example.com", "Alice", "Reader");
                var uBob = await EnsureUserAsync("bob@example.com", "Bob", "Reader");
                var uCara = await EnsureUserAsync("cara@example.com", "Cara", "Reader");

                // --- Subscriptions ---
                // only seed if table is empty (keeps idempotent)
                if (!await context.Subscriptions.AnyAsync())
                {
                    var now = DateTime.UtcNow;

                    // Alice has an active subscription

                // Alice: active Premium
                context.Subscriptions.Add(new Subscription
                {
                    UserId = uAlice.Id,
                    SubscriptionTypeId = premium.Id,
                    Price = premium.Price,
                    Created = now.AddDays(-5),
                    Expires = now.AddDays(25),
                    IsPaid = true,
                    IsActive = true,
                    Payment = new Payment
                    {
                        PaymentProcessor = PaymentProcessor.Card,
                        PaidUntilUtc = now.AddDays(22),
                        NextBillingUtc = now.AddDays(22)
                    }
                });

                    // Bob will have one subscription in the past but no active one

                // Bob: expired Premium Plus
                context.Subscriptions.Add(new Subscription
                {
                    UserId = uBob.Id,
                    SubscriptionTypeId = premiumPlus.Id,
                    Price = premiumPlus.Price,
                    Created = now.AddMonths(-2),
                    Expires = now.AddDays(-10), // expired
                    IsPaid = true,
                    IsActive = false,
                    Payment = new Payment
                    {
                        PaymentProcessor = PaymentProcessor.Card,
                        PaidUntilUtc = now.AddDays(-13),
                        NextBillingUtc = null
                    }
                });

                    // Cara has subscription in (extra long) Grace period, waiting for payment to go through

                // one more Basic active
                context.Subscriptions.Add(new Subscription
                {
                    UserId = uCara.Id,
                    SubscriptionTypeId = basic.Id,
                    Price = basic.Price,
                    Created = now.AddDays(-10),
                    Expires = now.AddDays(15),
                    IsPaid = false,
                    IsActive = true,
                    Payment = new Payment
                    {
                        PaymentProcessor = PaymentProcessor.Card,
                        PaidUntilUtc = now.AddDays(-1),
                        NextBillingUtc = now.AddDays(-1)
                    }
                });

                // Alice gets one expired in the past
                context.Subscriptions.Add(new Subscription
                {
                    UserId = uAlice.Id,
                    SubscriptionTypeId = basic.Id,
                    Price = basic.Price,
                    Created = now.AddMonths(-6),
                    Expires = now.AddMonths(-5),       // expired
                    IsPaid = true,
                    IsActive = false,
                    Payment = new Payment
                    {
                        PaymentProcessor = PaymentProcessor.Card,
                        PaidUntilUtc = now.AddMonths(-5).AddDays(-3),
                        NextBillingUtc = null
                    }
                });

                    // Bob gets a new active Monthly (overlaps for test)
                    //context.Subscriptions.Add(new Subscription
                    //{
                    //    UserId = uBob.Id,
                    //    SubscriptionTypeId = basic.Id,
                    //    Price = basic.Price,
                    //    Created = now.AddDays(-1),
                    //    Expires = now.AddDays(29),
                    //    IsPaid = true,
                    //    IsActive = true,
                    //    Payment = new Payment
                    //    {
                    //        ProcessorName = "Paypal",
                    //        PaidUntil = now.AddDays(26),
                    //        NextBilling = now.AddDays(25)
                    //    }
                    //});


                    await context.SaveChangesAsync();
                }

                // --- Categories ---
                // Check if there are no categories in the database
                if (!await context.Categories.AnyAsync())
                {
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

                // --- Article Statuses ---
                // Check if there are no article statuses in the database
                if (!await context.ArticleStatuses.AnyAsync())
                {
                    // If no article statuses exist yet, add default statuses for the news site
                    await context.ArticleStatuses.AddRangeAsync(
                        new ArticleStatus { StatusName = "Draft" },
                        new ArticleStatus { StatusName = "Review" },
                        new ArticleStatus { StatusName = "Published" },
                        new ArticleStatus { StatusName = "Archived" }
                    );
                    await context.SaveChangesAsync(); // Save to database
                }

                // Makes sure the “Review” status exists even if the database already had other statuses.
                // (Can prevents crashes when Editor dashboard loads.)
                if (!await context.ArticleStatuses.AnyAsync(s => s.StatusName == "Review"))
                {
                    context.ArticleStatuses.Add(new ArticleStatus { StatusName = "Review" });
                    await context.SaveChangesAsync();
                }

                // --- Articles ---
                // If there are no articles yet, seed sample articles (add example articles to the database).
                if (!await context.Articles.AnyAsync())
                {
                    // Use UTC time so dates are consistent across machines/environments
                    var utcNow = DateTime.UtcNow;

                    // Get category IDs so each article can link to the correct category
                    var categoryIds = await context.Categories
                        .AsNoTracking() // Make the query fast, nothing else.
                        .Where(c => new[] { "Local", "Sweden", "World", "Weather", "Economy", "Sport" }.Contains(c.Name))
                        .ToDictionaryAsync(c => c.Name, c => c.Id);

                    // Gets the database IDs for statuses.
                    var draftId = await context.ArticleStatuses
                        .AsNoTracking()
                        .Where(s => s.StatusName == "Draft")
                        .Select(s => s.Id)
                        .SingleAsync();

                    var reviewId = await context.ArticleStatuses
                        .Where(s => s.StatusName == "Review")
                        .Select(s => s.Id)
                        .SingleAsync();

                    var publishedId = await context.ArticleStatuses
                        .AsNoTracking() // Make the query fast, nothing else.
                        .Where(s => s.StatusName == "Published")
                        .Select(s => s.Id)
                        .SingleAsync(); // Get one record only (fails if none or more than one is found).

                    var archivedId = await context.ArticleStatuses
                        .AsNoTracking()
                        .Where(s => s.StatusName == "Archived")
                        .Select(s => s.Id)
                        .SingleAsync();

                    // Round-robin helper: rotate authors between 3 writers
                    var authors = new[] { w1.Id, w2.Id, w3.Id };
                    int authorIdx = 0;
                    string NextAuthor() => authors[(authorIdx++) % authors.Length];

                    // Add the articles.
                    var articles = new List<Article>
                    {
                        new Article
                        {
                            AuthorId = NextAuthor(),
                            CreatedTime = utcNow.AddDays(-3),
                            LastEditedTime = utcNow.AddDays(-2),
                            PublishedTime = utcNow.AddDays(-2),
                            Slug = "city-council-approves-housing-plan",
                            Headline = "City Council Approves Ambitious Housing Plan",
                            ContentSummary = "The council passed a package aimed at increasing affordable housing over the next five years.",
                            Content = "Full article body… include paragraphs, quotes, and lists as needed for layout testing.",
                            Views = 120, Likes = 14,
                            ImageUrl = "https://fastly.picsum.photos/id/389/1200/600.jpg?hmac=K6YEDKCWfpPeduX-MV1RNid_OSIocKBRmi38pmrxn8s",
                            CategoryId = categoryIds["Local"],
                            ArticleStatusId = publishedId,
                            IsEditorChoice = true
                        },
                        new Article
                        {
                            AuthorId = NextAuthor(),
                            CreatedTime = utcNow.AddDays(-3),
                            LastEditedTime = utcNow.AddDays(-1),
                            //PublishedTime = null,                   // draft so not published
                            Slug = "markets-react-to-inflation-figures",
                            Headline = "Markets React to Latest Inflation Figures",
                            ContentSummary = "Regional markets dipped after higher-than-expected core inflation in Q3.",
                            Content = "Full article body… charts and commentary placeholders.",
                            Views = 260, Likes = 31,
                            ImageUrl = "https://fastly.picsum.photos/id/377/1200/600.jpg?hmac=L2euGITjFAWOQYWmMkf2Uc-k-Nnuuj8GFuIc4WP3GkQ",
                            CategoryId = categoryIds["Economy"],
                            ArticleStatusId = draftId,       // set as Draft
                            IsEditorChoice = false
                        },
                        new Article
                        {
                            AuthorId = NextAuthor(),
                            CreatedTime = utcNow.AddDays(-5),
                            LastEditedTime = utcNow.AddDays(-4),
                            PublishedTime = utcNow.AddDays(-4),
                            Slug = "diplomatic-talks-resume-in-capital",
                            Headline = "Diplomatic Talks Resume in Capital",
                            ContentSummary = "Envoys reconvened to discuss energy security and trade routes.",
                            Content = "Full article body…",
                            Views = 80, Likes = 9,
                            ImageUrl = "https://fastly.picsum.photos/id/335/1200/600.jpg?hmac=2B-mg3DIIMZeUsd23BYooIIlbc79FT6gdp4AqaDx2ow",
                            CategoryId = categoryIds["Sweden"],
                            ArticleStatusId = publishedId,
                            IsEditorChoice = false
                        },
                        new Article
                        {
                            AuthorId = NextAuthor(),
                            CreatedTime = utcNow.AddDays(-7),
                            LastEditedTime = utcNow.AddDays(-6),
                            PublishedTime = utcNow.AddDays(-6),
                            Slug = "sports-championship-ends-with-surprise-victory",
                            Headline = "Sports Championship Ends with a Surprise Victory",
                            ContentSummary = "The underdogs triumphed after a tense final, stunning the defending champions.",
                            Content = "Fans around the world were shocked as the unseeded team delivered an incredible performance. Analysts say this could mark a new era for the league.",
                            Views = 540, Likes = 78,
                            ImageUrl = "https://fastly.picsum.photos/id/301/1200/600.jpg?hmac=aPg4fX6wa9aXspE9vjlPYVGvlKXanmqJNv47bAXMl20",
                            CategoryId = categoryIds["Sport"],
                            ArticleStatusId = publishedId,
                            IsEditorChoice = false
                        },
                        new Article
                        {
                            AuthorId = NextAuthor(),
                            CreatedTime = utcNow.AddDays(-2),
                            LastEditedTime = utcNow.AddDays(-1),
                            PublishedTime = utcNow.AddDays(-1),
                            Slug = "storm-warning-issued-for-northern-coast",
                            Headline = "Storm Warning Issued for Northern Coast",
                            ContentSummary = "Meteorologists urge residents to prepare for strong winds and heavy rainfall this weekend.",
                            Content = "Emergency services have been put on alert, and citizens are advised to stay indoors during the peak of the storm.",
                            Views = 870, Likes = 62,
                            ImageUrl = "https://fastly.picsum.photos/id/907/1200/600.jpg?hmac=DIl1GudqHy5ROyw-m2uKMJeYCuSkS9H9ugGnn6TZzDM",
                            CategoryId = categoryIds["Weather"],
                            ArticleStatusId = publishedId,
                            IsEditorChoice = false
                        },
                        new Article
                        {
                            AuthorId = NextAuthor(),
                            CreatedTime = utcNow.AddDays(-8),
                            LastEditedTime = utcNow.AddDays(-7),
                            PublishedTime = utcNow.AddDays(-7),
                            Slug = "local-festival-celebrates-community-spirit",
                            Headline = "Local Festival Celebrates Community Spirit",
                            ContentSummary = "Thousands attended this year’s cultural festival showcasing local food, crafts, and performances.",
                            Content = "The mayor praised the event as an example of unity and inclusion. Attendees enjoyed live music and artisan stalls from across the region.",
                            Views = 300, Likes = 25,
                            ImageUrl = "https://fastly.picsum.photos/id/980/1200/600.jpg?hmac=yuvkJs7Kli0UBpn_D3WO-14a8AAMa9xkaRGPuIuyyZE",
                            CategoryId = categoryIds["Local"],
                            ArticleStatusId = publishedId,
                            IsEditorChoice = false
                        },
                        new Article
                        {
                            AuthorId = NextAuthor(),
                            CreatedTime = utcNow.AddDays(-10),
                            LastEditedTime = utcNow.AddDays(-9),
                            PublishedTime = utcNow.AddDays(-9),
                            Slug = "global-economy-shows-signs-of-recovery",
                            Headline = "Global Economy Shows Signs of Recovery",
                            ContentSummary = "International markets recorded modest growth as supply chain pressures ease.",
                            Content = "Analysts credit reduced inflation fears and improving trade conditions. However, some regions remain cautious as energy prices fluctuate.",
                            Views = 1550, Likes = 112,
                            ImageUrl = "https://fastly.picsum.photos/id/1070/1200/600.jpg?hmac=MvQe1lH2C5sz8TXGRo0pMg2Pcbvri9rpG_rvoBFpqxw",
                            CategoryId = categoryIds["Economy"],
                            ArticleStatusId = archivedId,    // set as Archived
                            IsEditorChoice = false
                        },
                        new Article
                        {
                            AuthorId = NextAuthor(),
                            CreatedTime = utcNow.AddDays(-11),
                            LastEditedTime = utcNow.AddDays(-10),
                            PublishedTime = utcNow.AddDays(-10),
                            Slug = "international-summit-addresses-climate-goals",
                            Headline = "International Summit Addresses Climate Goals",
                            ContentSummary = "Sweden leaders meet to discuss renewable energy, emission targets, and green investments.",
                            Content = "The summit outlined a roadmap to phase out coal dependency by 2035, with commitments from over 40 nations.",
                            Views = 1340, Likes = 93,
                            ImageUrl = "https://fastly.picsum.photos/id/306/1200/600.jpg?hmac=hGR20BvErdnidcDU98ksJEWOOF8WG7F7khY9unn-tKo",
                            CategoryId = categoryIds["Sweden"],
                            ArticleStatusId = publishedId,
                            IsEditorChoice = true
                        },
                        new Article
                        {
                            AuthorId = NextAuthor(),
                            CreatedTime = utcNow.AddDays(-9),
                            LastEditedTime = utcNow.AddDays(-8),
                            PublishedTime = utcNow.AddDays(-8),
                            Slug = "youth-sports-initiative-launched-nationwide",
                            Headline = "New Youth Sports Initiative Launched Nationwide",
                            ContentSummary = "The program aims to increase participation and accessibility in community-level athletics.",
                            Content = "Sports organizations are partnering with local schools to provide equipment and mentorship programs for young athletes.",
                            Views = 610, Likes = 47,
                            ImageUrl = "https://fastly.picsum.photos/id/328/1200/600.jpg?hmac=KevO962i44czFChQpRKyzKyL6g1I7KSr2BeWCmpjOTE",
                            CategoryId = categoryIds["Sport"],
                            ArticleStatusId = publishedId,
                            IsEditorChoice = false
                        },
                        new Article
                        {
                            AuthorId = NextAuthor(),
                            CreatedTime = utcNow.AddDays(-12),
                            LastEditedTime = utcNow.AddDays(-11),
                            PublishedTime = utcNow.AddDays(-11),
                            Slug = "weather-forecast-predicts-mild-winter",
                            Headline = "Weather Forecast Predicts Mild Winter Across Europe",
                            ContentSummary = "Meteorologists expect above-average temperatures, reducing energy consumption needs.",
                            Content = "Climate experts link the mild pattern to Atlantic jet stream variations and El Niño effects.",
                            Views = 780, Likes = 65,
                            ImageUrl = "https://fastly.picsum.photos/id/7/1200/600.jpg?hmac=9BZXw2Tg--BqxsEs_QtlArAbdjZ0i9kPoW9GM4O7LCs",
                            CategoryId = categoryIds["Weather"],
                            ArticleStatusId = publishedId,
                            IsEditorChoice = false
                        },
                        new Article
                        {
                            AuthorId = NextAuthor(),
                            CreatedTime = utcNow.AddDays(-15),
                            LastEditedTime = utcNow.AddDays(-14),
                            PublishedTime = utcNow.AddDays(-14),
                            Slug = "local-businesses-join-sustainability-push",
                            Headline = "Local Businesses Join Sustainability Push",
                            ContentSummary = "Small and medium enterprises are adopting green policies to reduce waste and carbon output.",
                            Content = "Incentives from the local government have encouraged over 300 companies to invest in eco-friendly operations.",
                            Views = 420, Likes = 39,
                            ImageUrl = "https://fastly.picsum.photos/id/519/1200/600.jpg?hmac=Zq5glrSdUAn20hC7qhMmUp7L1mPVrXPrzAHawLyytSc",
                            CategoryId = categoryIds["Local"],
                            ArticleStatusId = publishedId,
                            IsEditorChoice = false
                        },
                        new Article
                        {
                            AuthorId = NextAuthor(),
                            CreatedTime = utcNow.AddDays(-13),
                            LastEditedTime = utcNow.AddDays(-12),
                            PublishedTime = utcNow.AddDays(-12),
                            Slug = "world-leaders-respond-to-tech-advancements",
                            Headline = "Sweden Leaders Respond to Rapid Tech Advancements",
                            ContentSummary = "Artificial intelligence and automation dominate discussions in new international policy summit.",
                            Content = "Experts call for stronger digital ethics, cybersecurity frameworks, and workforce retraining to balance innovation with job protection.",
                            Views = 980, Likes = 70,
                            ImageUrl = "https://fastly.picsum.photos/id/219/1200/600.jpg?hmac=aTQ9PHyVp7R8bLOfdm_fsR-7Y-HumzGgSR-KhUunjEk",
                            CategoryId = categoryIds["Sweden"],
                            ArticleStatusId = publishedId,
                            IsEditorChoice = false
                        },
                        new Article
                        {
                            AuthorId = NextAuthor(),
                            CreatedTime = utcNow.AddDays(-16),
                            LastEditedTime = utcNow.AddDays(-15),
                            PublishedTime = utcNow.AddDays(-15),
                            Slug = "economic-forum-highlights-job-market-growth",
                            Headline = "Economic Forum Highlights Job Market Growth",
                            ContentSummary = "Data shows strong rebound in service and tech sectors following a challenging year.",
                            Content = "The forum cited investment in green technologies and digital transformation as key factors in sustained employment gains.",
                            Views = 1450, Likes = 120,
                            ImageUrl = "https://fastly.picsum.photos/id/531/1200/600.jpg?hmac=faQbbfB4NAnY_z1y1Jouze00UN3qtxCQyWcsNH3l2ME",
                            CategoryId = categoryIds["Economy"],
                            ArticleStatusId = publishedId,
                            IsEditorChoice = false
                        },
                        new Article
                        {
                            AuthorId = NextAuthor(),
                            CreatedTime = utcNow.AddDays(-17),
                            LastEditedTime = utcNow.AddDays(-16),
                            PublishedTime = utcNow.AddDays(-16),
                            Slug = "city-parks-receive-major-renovation-funding",
                            Headline = "City Parks Receive Major Renovation Funding",
                            ContentSummary = "Urban renewal projects aim to expand green spaces and improve public accessibility.",
                            Content = "The initiative will plant thousands of new trees and restore walking paths, enhancing community health and livability.",
                            Views = 370, Likes = 41,
                            ImageUrl = "https://fastly.picsum.photos/id/778/1200/600.jpg?hmac=je5rx-I7PiSP5anXMeTI2FAcoggubFub0mVpAi8W9lE",
                            CategoryId = categoryIds["World"],
                            ArticleStatusId = publishedId,
                            IsEditorChoice = false
                        },
                        new Article
                        {
                            AuthorId = NextAuthor(),
                            CreatedTime = utcNow.AddDays(-6),
                            LastEditedTime = utcNow.AddDays(-5),
                            PublishedTime = utcNow.AddDays(-5),
                            Slug = "tech-startup-opens-new-hub",
                            Headline = "Tech Startup Opens New Hub in Gothenburg",
                            ContentSummary = "The hub will focus on AI and green energy solutions.",
                            Content = "Full article body… about innovation, collaboration, and sustainability.",
                            Views = 210, Likes = 19,
                            ImageUrl = "https://fastly.picsum.photos/id/12/1200/600.jpg?hmac=0UCMNVQzMiLFu8kYxu-imMRlUm_I-z1IkEa2ir2f0iY",
                            CategoryId = categoryIds["Economy"],
                            ArticleStatusId = publishedId,
                            IsEditorChoice = false
                        },
                        new Article
                        {
                            AuthorId = NextAuthor(),
                            CreatedTime = utcNow.AddDays(-4),
                            LastEditedTime = utcNow.AddDays(-3),
                            PublishedTime = utcNow.AddDays(-3),
                            Slug = "community-garden-project-expands",
                            Headline = "Community Garden Project Expands to Three Districts",
                            ContentSummary = "Volunteers grow fresh food and teach children about nature and sustainability.",
                            Content = "Full article body… including local interviews and community impact stories.",
                            Views = 190, Likes = 21,
                            ImageUrl = "https://fastly.picsum.photos/id/816/1200/600.jpg?hmac=VK3PTo5SlSWGEaOGnJQjICZCfqy2ybC_KYFQa011QFU",
                            CategoryId = categoryIds["Local"],
                            ArticleStatusId = publishedId,
                            IsEditorChoice = false
                        },
                        new Article
                        {
                            AuthorId = NextAuthor(),
                            CreatedTime = utcNow.AddHours(-12),
                            LastEditedTime = utcNow.AddHours(-11),
                            //PublishedTime = null,                   // review so not published
                            Slug = "community-event-awaits-review",
                            Headline = "Community Event Story Awaiting Review",
                            ContentSummary = "This article is waiting for an editor to review and approve it.",
                            Content = "Full article body text for testing review workflow.",
                            Views = 0,
                            Likes = 0,
                            ImageUrl = "https://fastly.picsum.photos/id/458/1200/600.jpg?hmac=jywv0Ogcqy2BCKTNNfcY5skVI-Mn7ucieMlg3NQPbt8",
                            CategoryId = categoryIds["Local"],
                            ArticleStatusId = reviewId,
                            IsEditorChoice = false
                        },
                        new Article
                        {
                            AuthorId = NextAuthor(),
                            CreatedTime = utcNow.AddHours(-10),
                            LastEditedTime = utcNow.AddHours(-9),
                            //PublishedTime = null,                   // review so not published
                            Slug = "local-library-renovation-awaits-review",
                            Headline = "Library Renovation Story Awaiting Review",
                            ContentSummary = "A short article waiting for editor approval.",
                            Content = "Short placeholder text for review workflow testing.",
                            Views = 0,
                            Likes = 0,
                            ImageUrl = "https://fastly.picsum.photos/id/839/1200/600.jpg?hmac=4uHS7kgm6Tcl7FaTtSmz82H70iLZQHY0i1hU27t_KuQ",
                            CategoryId = categoryIds["Local"],
                            ArticleStatusId = reviewId,
                            IsEditorChoice = false
                        },
                        new Article
                        {
                            AuthorId = NextAuthor(),
                            CreatedTime = utcNow.AddHours(-6),
                            LastEditedTime = utcNow.AddHours(-5),
                            //PublishedTime = null,                   // review so not published
                            Slug = "sports-coach-interview-awaits-review",
                            Headline = "Interview With Local Sports Coach Awaiting Review",
                            ContentSummary = "An interview draft submitted for editor review.",
                            Content = "Short text for editor test use. No full formatting needed.",
                            Views = 0,
                            Likes = 0,
                            ImageUrl = "https://fastly.picsum.photos/id/804/1200/600.jpg?hmac=PaD2WoJM25SQueO6HFeYpep0s_GqV0W_QoZzoutbB7g",
                            CategoryId = categoryIds["Sport"],
                            ArticleStatusId = reviewId,
                            IsEditorChoice = false
                        },
                        new Article
                        {
                            AuthorId = w1.Id,                  // writer@example.com
                            CreatedTime = utcNow,
                            LastEditedTime = utcNow,
                            // PublishedTime = null (draft)
                            Slug = $"my-first-draft-{utcNow:yyyyMMddHHmmss}",
                            Headline = "My First Draft (seed)",
                            ContentSummary = "Short summary for seed data.",
                            Content = "Draft body text for testing the Writer dashboard.",
                            Views = 0,
                            Likes = 0,
                            ImageUrl = "https://fastly.picsum.photos/id/814/1200/600.jpg?hmac=-LzrLKO7FAaFtVy5hozAgmgqbH2bV4eBoNWy9NmeRoc",
                            CategoryId = categoryIds["Local"],
                            ArticleStatusId = draftId,         // Draft
                            IsEditorChoice = false
                        },
                        new Article
                        {
                            AuthorId = w1.Id,                 // force this one to writer@example.com
                            CreatedTime = utcNow,
                            LastEditedTime = utcNow,
                            Slug = "my-first-draft-example",
                            Headline = "Example Draft: Local Community Event 2",
                            ContentSummary = "A draft article to test the writer dashboard. 2",
                            Content = "This is a simple draft so the writer has something editable. 2",
                            Views = 0,
                            Likes = 0,
                            ImageUrl = "https://fastly.picsum.photos/id/1016/1200/600.jpg?hmac=xzaua4geSM9wNfdnM8K9yeZLYDv9THR0hutm6dDbSP0",
                            CategoryId = categoryIds["Local"],
                            ArticleStatusId = draftId,        // Draft
                            IsEditorChoice = false
                        },
                        new Article
                        {
                            AuthorId = w1.Id,   // writer@example.com
                            CreatedTime = utcNow,
                            LastEditedTime = utcNow,
                            Slug = "local-cafe-opens-soon",   // keep simple; slug must be unique
                            Headline = "Local Café Set to Open Next Week",
                            ContentSummary = "A new café is opening in the town center, focusing on local products.",
                            Content = "The café owner says they want to create a cozy community space. More details will follow.",
                            Views = 0,
                            Likes = 0,
                            ImageUrl = "https://fastly.picsum.photos/id/290/1200/600.jpg?hmac=us8EZ2-aJwZAqmDa06GfHap2ZbJZCBjCnDb3-DV0erw",
                            CategoryId = categoryIds["Local"],
                            ArticleStatusId = draftId,   // Draft
                            IsEditorChoice = false
                        },
                    };

                    // Adds many new articles to the database context at once, not saved yet,
                    // just prepared for saving.
                    await context.Articles.AddRangeAsync(articles);
                    // Save to database
                    await context.SaveChangesAsync();
                }
            }
            // Log failure in a clean way
            catch (Exception ex)
            {
                logger.LogError(ex, "Error occurred while seeding the database.");
                throw; // (rethrow to fail fast on dev)
            }
        }
    }
}
