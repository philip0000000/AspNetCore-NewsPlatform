using AFHP_NewsSite.Data;
using AFHP_NewsSite.Data.Seed;
using AFHP_NewsSite.Models;
using AFHP_NewsSite.Models.Config;
using AFHP_NewsSite.Repository;
using AFHP_NewsSite.Services;
using AFHP_NewsSite.Services.AI;
using AFHP_NewsSite.Services.API;
using AFHP_NewsSite.Services.Claims_Roles;
using AFHP_NewsSite.Services.Interfaces;
using AFHP_NewsSite.Services.Newsletter;
using AFHP_NewsSite.Services.Payment;
using AFHP_NewsSite.Services.Storage;
using AFHP_NewsSite.Services.SubscriptionActions;
using Azure.Data.Tables;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.EntityFrameworkCore;
using Stripe;

namespace AFHP_NewsSite
{
    public class Program
    {
        public static async Task Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // Add services to the container.
            var useAzure = builder.Configuration.GetValue<bool>("UseAzureDb");

            // Choose local or Azure database based on config (example with User Secrets).
            // This only switches the connection string and does not change any other logic.
            var connectionString = useAzure
                ? builder.Configuration.GetConnectionString("AzureConnection")
                : builder.Configuration.GetConnectionString("DefaultConnection");
            if (string.IsNullOrWhiteSpace(connectionString)) // Stop app if no connection string is found
            {
                throw new InvalidOperationException("Connection string not found. Check UseAzureDb and your configuration.");
            }

            builder.Services.AddDbContext<ApplicationDbContext>(options => // Use the chosen connection string for the database
                options.UseSqlServer(connectionString));

            builder.Services.AddDatabaseDeveloperPageExceptionFilter();

            builder.Services
                .AddDefaultIdentity<ApplicationUser>(options =>
                {
                    options.SignIn.RequireConfirmedAccount = false; // No email confirm needed for login
                })
                .AddRoles<ApplicationRole>()                        // enables role management using our custom role class (Admin / Editor / Writer etc.)
                .AddEntityFrameworkStores<ApplicationDbContext>();  // store users and roles in our database via EF Core

            builder.Services.AddControllersWithViews();
            // Add claim rules for writer actions
            builder.Services.AddAuthorization(options =>
            {
                options.AddPolicy("Article.Create",
                    p => p.RequireClaim("Permission", "Article.Create"));

                options.AddPolicy("Article.EditOwn",
                    p => p.RequireClaim("Permission", "Article.EditOwn"));

                options.AddPolicy("Article.DeleteOwnDraft",
                    p => p.RequireClaim("Permission", "Article.DeleteOwnDraft"));

                options.AddPolicy("Article.SubmitForReview",
                    p => p.RequireClaim("Permission", "Article.SubmitForReview"));
            });
            builder.Services.AddScoped<IArticleService, ArticleService>();
            builder.Services.AddScoped<ICategoryService, CategoryService>();
            builder.Services.AddScoped<IAdminOperationsService, AdminOperationsService>();
            builder.Services.AddScoped<IRoleService, RoleService>();
            builder.Services.AddScoped<IUserService, UserService>();
            builder.Services.AddScoped<IClaimsService, ClaimsService>();
            builder.Services.AddScoped<ISubscriptionService, SubscriptionService>();
            builder.Services.AddScoped<ISubscriptionRepository, SubscriptionRepository>();
            builder.Services.AddScoped<ISubscriptionStatusService, SubscriptionStatusService>();
            builder.Services.AddScoped<IAnalyticsService, AnalyticsService>();
            builder.Services.AddScoped<ElPriceService>(); // Register the ElPriceService
            builder.Services.AddScoped<IWeatherHistoryService, WeatherHistoryService>();
            builder.Services.AddScoped<IElPriceHistoryService, ElPriceHistoryService>();
            builder.Services.AddScoped<INewsletterService, AzureNewsletterService>();
            builder.Services.AddScoped<INewsletterTemplateService, NewsletterTemplateService>();
            builder.Services.AddScoped<ICurrencyService, CurrencyService>();
            builder.Services.AddScoped<ICurrencyHistoryService, CurrencyHistoryService>();

            builder.Services.AddHttpClient<IBusinessNewsService, BusinessNewsService>(); // For getting business news from external API

            // Bind BusinessNewsApi section from appsettings.json to the config class
            builder.Services.Configure<BusinessNewsConfig>(
                builder.Configuration.GetSection("BusinessNewsApi"));

            builder.Services.AddHttpClient(); // Required for AdminOperationsService

            builder.Services.AddTransient<IEmailSender, EmailSender>();

            // AI Translation
            builder.Services.AddTransient<ITranslationService, TranslationService>();

            builder.Services.AddSingleton<IPaymentProcessorHandler, PaymentProcessorHandler>();

            // Stripe Payment
            var stripeSecretKey = builder.Configuration["Stripe:SecretKey"];
            StripeConfiguration.ApiKey = stripeSecretKey;
            builder.Services.AddSingleton<IPaymentManager, StripeManager>();

            // Card Payment
            builder.Services.AddSingleton<IPaymentManager, CardManager>();

            builder.Services.AddRazorPages();

            // Storage
            if (builder.Configuration.GetValue<bool>("UseAzureBlob")) // (You can set UseAzureBlob true/false in "User Secrets")
            {
                builder.Services.AddSingleton<IBlobStorageService, AzureBlobStorageService>(); // Azure cloud upload
            }
            else
            {
                builder.Services.AddSingleton<IBlobStorageService, LocalFileStorageService>(); // Local file upload
            }

            if (builder.Environment.IsDevelopment())
            {
                // Do not use in production
                builder.Services.Configure<IdentityOptions>(options =>
                {
                    // Password settings
                    options.Password.RequireDigit = false;
                    options.Password.RequireLowercase = false;
                    options.Password.RequireNonAlphanumeric = false;
                    options.Password.RequireUppercase = false;
                    options.Password.RequiredLength = 6;
                    options.Password.RequiredUniqueChars = 1;

                    // Lockout settings
                    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(5);
                    options.Lockout.MaxFailedAccessAttempts = 5;
                    options.Lockout.AllowedForNewUsers = true;

                    // User settings.
                    options.User.AllowedUserNameCharacters = "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789-._@+";
                    options.User.RequireUniqueEmail = true;
                });
            }

            // Needed for session state
            builder.Services.AddDistributedMemoryCache();

            builder.Services.AddSession(options =>
            {
                options.Cookie.HttpOnly = false;
                options.Cookie.IsEssential = false;
                options.IdleTimeout = TimeSpan.FromMinutes(30);
            });

            // Register TableClient for PollVotes table
            builder.Services.AddSingleton<TableClient>(sp =>
            {
                var connectionString = builder.Configuration["AzureWebJobsStorage"];
                var serviceClient = new TableServiceClient(connectionString);
                var tableClient = serviceClient.GetTableClient("PollVotes");
                tableClient.CreateIfNotExists();
                return tableClient;
            });

            var app = builder.Build();

            // Create a temporary service scope for database work
            // (a small, private area where we can use DI services and clean them up when done)
            using (var scope = app.Services.CreateScope())
            {
                // Get the service provider and database context from dependency injection (DI)
                var services = scope.ServiceProvider;
                var db = services.GetRequiredService<ApplicationDbContext>();

                // Apply migrations and seed data
                await db.Database.MigrateAsync();

                // Run seeders only in Development.
                // When running locally in Visual Studio, ASPNETCORE_ENVIRONMENT is set to "Development"
                // (found in Properties/launchSettings.json).
                // On a real server / Production, this value is different, so seeding will not run there.
                if (app.Environment.IsDevelopment())
                {
                    await ClaimSeeder.SeedClaimsMaster(services);
                    await SeedData.InitializeAsync(services);

                    // Generate X amount of Reader users
                    const int addNumberOfReaderUsers = 50;
                    if (addNumberOfReaderUsers > 0)
                    {
                        await SeedData.SeedStressReadersAsync(services, addNumberOfReaderUsers);
                    }

                    // Generate X amount of Articles
                    const int addNumberOfArticles = 5;
                    if (addNumberOfArticles > 0)
                    {
                        await SeedData.SeedStressArticlesAsync(services, addNumberOfArticles);
                    }
                }
            }            

            // Configure the HTTP request pipeline.
            if (app.Environment.IsDevelopment())
            {
                app.UseMigrationsEndPoint();
            }
            else
            {
                app.UseExceptionHandler("/Home/Error");
                // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
                app.UseHsts();
            }

            app.UseHttpsRedirection();
            app.UseStaticFiles();

            app.UseRouting();

            app.UseSession();

            app.UseAuthentication();
            app.UseAuthorization();

            app.MapControllerRoute(

                name: "default",
                pattern: "{controller=Home}/{action=Index}/{id?}");
            app.MapRazorPages();

            app.Run();
        }
    }
}
