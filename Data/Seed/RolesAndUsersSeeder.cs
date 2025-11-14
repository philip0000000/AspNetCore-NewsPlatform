using AFHP_NewsSite.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace AFHP_NewsSite.Data.Seed
{
    public static class RolesAndUsersSeeder
    {
        public static async Task SeedAsync(
            UserManager<ApplicationUser> userManager,
            RoleManager<ApplicationRole> roleManager)
        {
            await SeedRolesAsync(roleManager);
            await SeedCoreUsersAsync(userManager);
        }

        private static async Task SeedRolesAsync(RoleManager<ApplicationRole> roleManager)
        {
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
        }

        private static async Task SeedCoreUsersAsync(UserManager<ApplicationUser> userManager)
        {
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

            // --- Subscription Types ---
            async Task<ApplicationUser> EnsureReaderAsync(string email, string fn, string ln)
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

            // Create 1 Admin
            await EnsureStaffAsync("admin@example.com", "Adam", "Admin", Roles.Admin);

            // Create 1 Editor
            await EnsureStaffAsync("editor@example.com", "Eda", "Editor", Roles.Editor);

            // Create 3 Writers
            await EnsureWriterAsync("writer@example.com", "Seed", "Writer"); // "Writer" is lastname, and not role
            await EnsureWriterAsync("writer2@example.com", "Alex", "Writer");
            await EnsureWriterAsync("writer3@example.com", "Maya", "Writer");

            // Create 3 Readers
            await EnsureReaderAsync("alice@example.com", "Alice", "Reader"); // "Reader" is lastname, and not role
            await EnsureReaderAsync("bob@example.com", "Bob", "Reader");
            await EnsureReaderAsync("cara@example.com", "Cara", "Reader");
        }
    }
}
