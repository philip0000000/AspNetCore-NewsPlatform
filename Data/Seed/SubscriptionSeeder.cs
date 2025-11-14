using AFHP_NewsSite.Enums;
using AFHP_NewsSite.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace AFHP_NewsSite.Data.Seed
{
    public static class SubscriptionSeeder
    {
        public static async Task SeedAsync(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            await SeedSubscriptionTypesAsync(context);
            await SeedDemoSubscriptionsAsync(context, userManager);
        }

        // --- Subscription Types ---
        private static async Task SeedSubscriptionTypesAsync(ApplicationDbContext context)
        {
            if (await context.SubscriptionTypes.AnyAsync())
                return;

            await context.SubscriptionTypes.AddRangeAsync(
                new SubscriptionType { TypeName = "Basic", Description = "Basic plan", Price = 1m },
                new SubscriptionType { TypeName = "Premium", Description = "Premium plan", Price = 99m },
                new SubscriptionType { TypeName = "Premium Plus", Description = "Premium plus plan", Price = 149m }
            );

            await context.SaveChangesAsync();
        }

        // --- Subscriptions ---
        private static async Task SeedDemoSubscriptionsAsync(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            // only seed if table is empty (keeps idempotent)
            if (await context.Subscriptions.AnyAsync())
                return;

            var basic = await context.SubscriptionTypes.SingleAsync(t => t.TypeName == "Basic");
            var premium = await context.SubscriptionTypes.SingleAsync(t => t.TypeName == "Premium");
            var premiumPlus = await context.SubscriptionTypes.SingleAsync(t => t.TypeName == "Premium Plus");

            var uAlice = await userManager.Users.SingleAsync(u => u.Email == "alice@example.com");
            var uBob = await userManager.Users.SingleAsync(u => u.Email == "bob@example.com");
            var uCara = await userManager.Users.SingleAsync(u => u.Email == "cara@example.com");

            var now = DateTime.UtcNow;

            // (same 4 subscriptions you already have – copy them here)
            // Alice active Premium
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

            // Cara: active Basic (unpaid/grace period)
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

            // Alice: old expired Basic subscription
            context.Subscriptions.Add(new Subscription
            {
                UserId = uAlice.Id,
                SubscriptionTypeId = basic.Id,
                Price = basic.Price,
                Created = now.AddMonths(-6),
                Expires = now.AddMonths(-5),  // expired
                IsPaid = true,
                IsActive = false,
                Payment = new Payment
                {
                    PaymentProcessor = PaymentProcessor.Card,
                    PaidUntilUtc = now.AddMonths(-5).AddDays(-3),
                    NextBillingUtc = null
                }
            });

            await context.SaveChangesAsync();
        }
    }
}
