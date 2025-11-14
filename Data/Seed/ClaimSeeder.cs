using AFHP_NewsSite.Models;
using Microsoft.EntityFrameworkCore;

namespace AFHP_NewsSite.Data.Seed
{
    public static class ClaimSeeder
    {
        public static async Task SeedClaimsMaster(IServiceProvider services)
        {
            try
            {
                using var scope = services.CreateScope();
                var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

                // Read existing claim values so we do not insert duplicates
                var existingValues = await context.ClaimMasters
                    .AsNoTracking()
                    .Select(c => c.ClaimValue)
                    .ToListAsync();

                var claims = new List<ClaimMaster>
                {
                    // User-level only
                    new() { Id = Guid.NewGuid(), ClaimType = "Permission", ClaimValue = "AddUser",    Category = "User",        Description = "Can create new users" },
                    new() { Id = Guid.NewGuid(), ClaimType = "Permission", ClaimValue = "EditUser",   Category = "User",        Description = "Can edit users" },
                    new() { Id = Guid.NewGuid(), ClaimType = "Permission", ClaimValue = "DeleteUser", Category = "User",        Description = "Can delete users" },

                    // Role-level only (general role management)
                    new() { Id = Guid.NewGuid(), ClaimType = "Permission", ClaimValue = "AddRole",    Category = "Role",        Description = "Can create new roles" },
                    new() { Id = Guid.NewGuid(), ClaimType = "Permission", ClaimValue = "EditRole",   Category = "Role",        Description = "Can edit roles" },
                    new() { Id = Guid.NewGuid(), ClaimType = "Permission", ClaimValue = "DeleteRole", Category = "Role",        Description = "Can delete roles" },

                    // Writer permissions (role-level)
                    new() { Id = Guid.NewGuid(), ClaimType = "Permission", ClaimValue = "Article.Create",          Category = "Role", Description = "Writer can create draft articles" },
                    new() { Id = Guid.NewGuid(), ClaimType = "Permission", ClaimValue = "Article.EditOwn",         Category = "Role", Description = "Writer can edit own drafts" },
                    new() { Id = Guid.NewGuid(), ClaimType = "Permission", ClaimValue = "Article.DeleteOwnDraft",  Category = "Role", Description = "Writer can delete own drafts" },
                    new() { Id = Guid.NewGuid(), ClaimType = "Permission", ClaimValue = "Article.SubmitForReview", Category = "Role", Description = "Writer can submit drafts for review" },

                    // Editor permissions (role-level)
                    new() { Id = Guid.NewGuid(), ClaimType = "Permission", ClaimValue = "Article.Review",             Category = "Role", Description = "Editor can review articles" },
                    new() { Id = Guid.NewGuid(), ClaimType = "Permission", ClaimValue = "Article.Approve",            Category = "Role", Description = "Editor can approve articles" },
                    new() { Id = Guid.NewGuid(), ClaimType = "Permission", ClaimValue = "Article.Reject",             Category = "Role", Description = "Editor can reject articles" },
                    new() { Id = Guid.NewGuid(), ClaimType = "Permission", ClaimValue = "Article.Publish",            Category = "Role", Description = "Editor can publish articles" },
                    new() { Id = Guid.NewGuid(), ClaimType = "Permission", ClaimValue = "Article.Archive",            Category = "Role", Description = "Editor can archive articles" },
                    new() { Id = Guid.NewGuid(), ClaimType = "Permission", ClaimValue = "Article.DeleteAny",          Category = "Role", Description = "Editor can delete any article" },
                    new() { Id = Guid.NewGuid(), ClaimType = "Permission", ClaimValue = "Article.MarkEditorsChoice",  Category = "Role", Description = "Editor can toggle Editor's Choice" },

                    // Shared claims (Both)
                    new() { Id = Guid.NewGuid(), ClaimType = "Permission", ClaimValue = "ViewUsers",   Category = "Both",       Description = "Can view users list" },
                    new() { Id = Guid.NewGuid(), ClaimType = "Permission", ClaimValue = "ViewRoles",   Category = "Both",       Description = "Can view roles list" },
                    new() { Id = Guid.NewGuid(), ClaimType = "Permission", ClaimValue = "ExportReports",Category = "Both",      Description = "Can export reports to CSV/PDF" },
                    new() { Id = Guid.NewGuid(), ClaimType = "Permission", ClaimValue = "ManageClaims", Category = "Both",      Description = "Can assign and revoke claims" },

                    // Subscription-level claims
                    new() { Id = Guid.NewGuid(), ClaimType = "Subscription", ClaimValue = "Free",         Category = "Subscription", Description = "Access level for Free users" },
                    new() { Id = Guid.NewGuid(), ClaimType = "Subscription", ClaimValue = "Basic",        Category = "Subscription", Description = "Access level for Basic users" },
                    new() { Id = Guid.NewGuid(), ClaimType = "Subscription", ClaimValue = "BasicDiscount",Category = "Subscription", Description = "Access level for discounted Basic users" },
                    new() { Id = Guid.NewGuid(), ClaimType = "Subscription", ClaimValue = "Premium",      Category = "Subscription", Description = "Access level for Premium users" },
                    new() { Id = Guid.NewGuid(), ClaimType = "Subscription", ClaimValue = "Premium Plus", Category = "Subscription", Description = "Access level for Premium Plus users" }
                };

                // Only insert claims that are not already in the database
                var toAdd = claims
                    .Where(c => !existingValues.Contains(c.ClaimValue))
                    .GroupBy(c => c.ClaimValue)
                    .Select(g => g.First())
                    .ToList();

                if (!toAdd.Any())
                {
                    Console.WriteLine("No new ClaimMasters to seed.");
                    return;
                }

                await context.ClaimMasters.AddRangeAsync(toAdd);
                await context.SaveChangesAsync();

                Console.WriteLine("ClaimMasters seeded successfully.");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error occurred while seeding ClaimMasters: {ex.Message}");
            }
        }
    }
}
