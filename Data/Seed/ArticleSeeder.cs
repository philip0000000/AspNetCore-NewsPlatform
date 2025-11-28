using AFHP_NewsSite.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace AFHP_NewsSite.Data.Seed
{
    public static class ArticleSeeder
    {
        public static async Task SeedAsync(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            // If there are no articles yet, seed sample articles (add example articles to the database).
            if (await context.Articles.AnyAsync())
                return;

            // Use UTC time so dates are consistent across machines/environments
            var utcNow = DateTime.UtcNow;

            // writers by email (same as before)
            var w1 = await userManager.Users.SingleAsync(u => u.Email == "writer@example.com");
            var w2 = await userManager.Users.SingleAsync(u => u.Email == "writer2@example.com");
            var w3 = await userManager.Users.SingleAsync(u => u.Email == "writer3@example.com");

            // Get category IDs so each article can link to the correct category
            var categoryIds = await context.Categories
                .AsNoTracking()
                .Where(c => new[] { "Local", "Sweden", "World", "Weather", "Economy", "Sport" }.Contains(c.Name))
                .ToDictionaryAsync(c => c.Name, c => c.Id);

            // Gets the database IDs for statuses.
            var draftId = await context.ArticleStatuses
                .AsNoTracking()
                .Where(s => s.StatusName == ArticleStatusIds.Draft)
                .Select(s => s.Id)
                .SingleAsync();

            var reviewId = await context.ArticleStatuses
                .Where(s => s.StatusName == ArticleStatusIds.Review)
                .Select(s => s.Id)
                .SingleAsync();

            var publishedId = await context.ArticleStatuses
                .AsNoTracking() // Make the query fast, nothing else.
                .Where(s => s.StatusName == ArticleStatusIds.Published)
                .Select(s => s.Id)
                .SingleAsync(); // Get one record only (fails if none or more than one is found).

            var archivedId = await context.ArticleStatuses
                .AsNoTracking()
                .Where(s => s.StatusName == ArticleStatusIds.Archived)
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
                    Content =
                        "The city council meeting drew a large crowd as residents followed the debate about housing costs and access to affordable rentals. " +
                        "Several experts presented data showing how rising prices have pushed young families and students out of the centre.\n\n" +
                        "The new plan includes funding for mixed-income buildings, renovation of older apartments, and incentives for landlords who keep rents stable. " +
                        "A monitoring group will follow progress and report back to the council each year.\n\n" +
                        "Local community groups welcomed the decision but said they expect clear timelines and transparent communication. " +
                        "They also want the city to listen to tenants when the first projects start.",
                    Views = 120,
                    Likes = 0,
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
                    Content =
                        "Investors started the day cautiously after the release of higher-than-expected inflation figures. " +
                        "Trading volumes increased in the morning session as many traders tried to adjust their portfolios.\n\n" +
                        "Banks and energy companies saw small gains, while retail and tech shares fell. " +
                        "Analysts said the data could lead to another rate hike if price growth does not slow down during the next quarter.\n\n" +
                        "Several market watchers pointed out that long-term expectations are still stable, " +
                        "but they warned that households will feel more pressure if wages do not keep up with rising prices.",
                    Views = 260,
                    Likes = 0,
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
                    Content =
                        "Delegations from several countries arrived in the capital early in the morning for the first round of renewed talks. " +
                        "The main focus is on energy security, border trade, and cooperation on new infrastructure projects.\n\n" +
                        "Officials described the tone of the meetings as calm but careful. " +
                        "Both sides exchanged proposals on transit routes and long-term supply contracts, while smaller working groups met to discuss technical details.\n\n" +
                        "Observers say that even small steps would be seen as progress after months of limited contact. " +
                        "They expect follow-up sessions later this year if the current talks remain constructive.",
                    Views = 80,
                    Likes = 0,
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
                    Content =
                        "Fans around the world were surprised when the underdog team took an early lead in the final. " +
                        "Their defence stayed organised, and the goalkeeper made several key saves in the first half.\n\n" +
                        "After the break, the favourites tried to change tactics and pushed higher up the field. " +
                        "However, a quick counter-attack from the underdogs ended with a second goal and put the game out of reach.\n\n" +
                        "Supporters stayed in the stadium long after the final whistle, celebrating with flags and songs. " +
                        "Commentators called it one of the most memorable finals in recent years.",
                    Views = 540,
                    Likes = 0,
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
                    Content =
                        "Meteorologists issued a strong storm warning for the northern coast after new satellite images showed a rapid change in wind patterns. " +
                        "Local authorities asked residents to secure loose objects and avoid non-essential travel.\n\n" +
                        "Emergency teams prepared sandbags and checked drainage systems in low-lying areas. " +
                        "Ferries and some train services announced delays, and several outdoor events were cancelled or moved indoors.\n\n" +
                        "People living close to the shoreline were advised to follow updates closely and to have a simple plan ready " +
                        "in case power cuts or road closures occur during the peak of the storm.",
                    Views = 870,
                    Likes = 0,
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
                    Content =
                        "The town square was filled with food stalls, music stages, and small tents where visitors could try local crafts. " +
                        "Families arrived early in the day to enjoy children’s activities and street performances.\n\n" +
                        "In the evening, a group of local bands played to a large crowd, and volunteers served traditional dishes from the region. " +
                        "The atmosphere was relaxed, and many people stayed until late to talk with neighbours and friends.\n\n" +
                        "Organisers said the festival is an important way to support small businesses and community groups. " +
                        "They also plan to expand the event next year with more workshops and student projects.",
                    Views = 300,
                    Likes = 0,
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
                    Content =
                        "New figures from international agencies show modest but stable growth in many regions. " +
                        "Shipping delays have become less common, and stock levels in key sectors are slowly returning to normal.\n\n" +
                        "Several countries reported higher export numbers, especially in machinery and technology. " +
                        "At the same time, central banks remain careful and continue to watch inflation and wage trends.\n\n" +
                        "Economists warned that the recovery is not even and that some areas still face high energy costs and labour shortages. " +
                        "They stressed that long-term investment in skills and infrastructure will be needed to keep growth on track.",
                    Views = 1550,
                    Likes = 0,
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
                    Content =
                        "Government representatives, business leaders, and scientists gathered at the summit to review progress on climate targets. " +
                        "Presentations focused on renewable energy projects, new transport solutions, and the phase-out of coal.\n\n" +
                        "Several countries announced fresh investments in wind and solar power, as well as support schemes for households that want to improve home insulation. " +
                        "Speakers also highlighted the need to protect biodiversity and to adapt cities to more extreme weather.\n\n" +
                        "Participants agreed to meet again next year to compare results and share best practices. " +
                        "Observers noted that real success will depend on how quickly promised projects move from plans into daily life.",
                    Views = 1340,
                    Likes = 0,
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
                    Content =
                        "A new youth sports initiative will provide funding for local clubs, free training sessions, and basic equipment in schools. " +
                        "The goal is to remove simple barriers so that more children can try different sports.\n\n" +
                        "Coaches and teachers will receive support to create inclusive training plans that focus on health, teamwork, and confidence. " +
                        "Special attention will be given to areas where participation has been low in recent years.\n\n" +
                        "Organisers hope that the program will not only improve physical activity but also help young people build social networks " +
                        "and discover talents that they can develop further.",
                    Views = 610,
                    Likes = 0,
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
                    Content =
                        "Long-range forecasts suggest that temperatures are likely to stay slightly above the seasonal average in many parts of Europe. " +
                        "This could reduce heating costs for households and lower pressure on energy supplies.\n\n" +
                        "Experts warn, however, that a mild winter does not rule out short periods of snow and ice. " +
                        "They recommend that cities still prepare road services and public transport for sudden weather changes.\n\n" +
                        "Climate researchers are studying how changing wind patterns and ocean temperatures influence these trends. " +
                        "They say that better data will help planners adapt buildings, roads, and energy systems to future conditions.",
                    Views = 780,
                    Likes = 0,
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
                    Content =
                        "Dozens of local companies have signed a new pledge to cut waste, save energy, and use more recycled materials. " +
                        "Many of them are restaurants, small shops, and service firms that work directly with the public.\n\n" +
                        "The city offers simple support tools, such as free energy checks and advice on greener packaging. " +
                        "Some businesses already report lower monthly costs after making small upgrades to lighting and heating.\n\n" +
                        "Business owners say that customers increasingly ask about climate-friendly options. " +
                        "They hope that clear labelling and open communication will help people make more sustainable choices in daily life.",
                    Views = 420,
                    Likes = 0,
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
                    Content =
                        "Rapid progress in digital tools and automation was the main topic at the policy summit this week. " +
                        "Leaders discussed how new technology can support health care, transport, and education, but also how it may affect jobs.\n\n" +
                        "Experts called for clear rules on the use of personal data and strong security standards for critical systems. " +
                        "They also argued for investment in training programs so that workers can learn new skills.\n\n" +
                        "Several pilot projects are already running in Swedish cities, testing smart traffic lights, digital classrooms, " +
                        "and more efficient public services. The results will be shared with other countries later this year.",
                    Views = 980,
                    Likes = 0,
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
                    Content =
                        "At the annual economic forum, new data showed strong job growth in service and technology industries. " +
                        "Companies reported higher demand for digital tools, support services, and creative work.\n\n" +
                        "Speakers linked the positive figures to earlier investments in broadband, green technology, and staff training. " +
                        "They also underlined that many roles now require a mix of technical and social skills.\n\n" +
                        "Unions and employers agreed that lifelong learning will be central in the coming decade. " +
                        "They asked governments to help make training more flexible for people who are already working full time.",
                    Views = 1450,
                    Likes = 0,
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
                    Content =
                        "A new funding package will support repairs and upgrades in several city parks over the next two years. " +
                        "Plans include new walking paths, improved lighting, and more benches and picnic areas.\n\n" +
                        "Landscape architects also want to plant more native trees and flowers to support birds and insects. " +
                        "Some playgrounds will be rebuilt with softer surfaces and more inclusive play equipment.\n\n" +
                        "Local residents will be invited to suggest small changes and help with community planting days. " +
                        "The city hopes the refreshed parks will encourage more outdoor exercise and social activity.",
                    Views = 370,
                    Likes = 0,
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
                    Content =
                        "A growing tech company has opened a new hub in Gothenburg to bring together specialists in artificial intelligence and green energy. " +
                        "The office includes co-working spaces, small labs, and rooms for workshops.\n\n" +
                        "The startup plans to work closely with local universities and other firms in the region. " +
                        "Early projects will look at smarter energy use in buildings, traffic optimisation, and tools for analysing large data sets.\n\n" +
                        "City officials say the hub is part of a broader strategy to attract innovative companies and create skilled jobs in western Sweden.",
                    Views = 210,
                    Likes = 0,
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
                    Content =
                        "A small community garden that started on one corner plot has now grown into a network across three districts. " +
                        "Residents share tools, seeds, and simple tips on how to grow vegetables in limited space.\n\n" +
                        "Schools visit the gardens during term time so that children can learn about soil, insects, and the food cycle. " +
                        "Many families say that the project helps children eat more fresh food and spend more time outdoors.\n\n" +
                        "Organisers hope to add more raised beds, a small greenhouse, and regular weekend workshops for beginners.",
                    Views = 190,
                    Likes = 0,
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
                    Content =
                        "This draft describes a recent community event with local music, food, and charity activities. " +
                        "The writer has collected quotes from volunteers, visitors, and organisers.\n\n" +
                        "The article is now waiting in the review queue. An editor will check the structure, clarity, and tone " +
                        "before deciding whether to publish it or send it back with feedback.",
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
                    Content =
                        "The draft covers planned renovations at the local library, including new study rooms, " +
                        "better lighting, and updated digital services for visitors.\n\n" +
                        "It is currently under editorial review. Once approved, the story will be visible on the site " +
                        "and can be shared with readers who want updates on public projects.",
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
                    Content =
                        "In this draft, a local coach talks about youth training, motivation, and how to keep players active through the whole season. " +
                        "The writer has included short answers and a simple match summary.\n\n" +
                        "The interview text will be reviewed for length and clarity. " +
                        "Editors may ask for a shorter introduction or extra context before the article goes live.",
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
                    Content =
                        "This draft is created automatically so writers have something to see in their dashboard. " +
                        "It shows how a headline, summary, and main content work together in the system.\n\n" +
                        "You can edit this text freely, change the image, or move it to review when you are ready.",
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
                    Content =
                        "This example draft gives another simple starting point for writers. " +
                        "It represents a short report about a local event, with space for quotes and basic details.\n\n" +
                        "Use this item to practise editing, saving, and submitting articles for review in the writer workflow.",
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
                    Content =
                        "A new café is preparing to open its doors in the town centre, offering coffee, light meals, and pastries made with local ingredients. " +
                        "The owners hope to create a calm place where people can meet, study, or work.\n\n" +
                        "During the first week, the café plans to run small tasting events and invite nearby businesses to drop in. " +
                        "If the launch goes well, they will extend opening hours and add regular evening events such as book clubs and live music.",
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
}
