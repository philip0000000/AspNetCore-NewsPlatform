using AFHP_NewsSite.Services.Claims_Roles;
using AFHP_NewsSite.Services.Newsletter;
using Azure;
using Azure.Data.Tables;
using Microsoft.AspNetCore.Identity.UI.Services;

public class AzureNewsletterService : INewsletterService
{
    private readonly TableClient _tableClient;
    private readonly IEmailSender _emailSender;
    private readonly IUserService _userService;

    public AzureNewsletterService(
        IConfiguration config,
        IEmailSender emailSender,
        IUserService userService)
    {
        _emailSender = emailSender ?? throw new ArgumentNullException(nameof(emailSender));
        _userService = userService ?? throw new ArgumentNullException(nameof(userService));

        var connectionString = config["AzureWebJobsStorage"]
            ?? throw new ArgumentNullException("AzureWebJobsStorage connection string is not configured.");

        var tableServiceClient = new TableServiceClient(connectionString);
        _tableClient = tableServiceClient.GetTableClient("NewsletterSubscriptions");
        _tableClient.CreateIfNotExists();
    }

    public async Task SubscribeAsync(string userId, string tier = "Basic", string? category = null)
    {
        var entity = new NewsletterSubscriptionEntity
        {
            PartitionKey = "Newsletter",
            RowKey = userId,
            IsSubscribed = true,
            Tier = tier,
            Category = category,
            SubscribedOn = DateTime.UtcNow
        };

        await _tableClient.UpsertEntityAsync(entity);
    }

    public async Task UnsubscribeAsync(string userId)
    {
        try
        {
            var response = await _tableClient.GetEntityAsync<NewsletterSubscriptionEntity>("Newsletter", userId);
            var entity = response.Value;

            entity.IsSubscribed = false;
            entity.UnsubscribedOn = DateTime.UtcNow;

            await _tableClient.UpdateEntityAsync(entity, entity.ETag);
        }
        catch (RequestFailedException ex)
        {
            Console.WriteLine($"Unsubscribe failed for {userId}: {ex.Message}");
        }
    }

    public async Task<bool> IsSubscribedAsync(string userId)
    {
        try
        {
            var response = await _tableClient.GetEntityAsync<NewsletterSubscriptionEntity>("Newsletter", userId);
            return response.Value.IsSubscribed;
        }
        catch
        {
            return false;
        }
    }

    public async Task<IEnumerable<NewsletterSubscriptionEntity>> GetSubscribersAsync(string? tier = null, string? category = null)
    {
        var query = _tableClient.QueryAsync<NewsletterSubscriptionEntity>(e => e.IsSubscribed);
        var results = new List<NewsletterSubscriptionEntity>();

        await foreach (var entity in query)
        {
            if ((tier == null || entity.Tier == tier) &&
                (category == null || entity.Category == category))
            {
                results.Add(entity);
            }
        }

        return results;
    }

    //public async Task SendConfirmationEmailAsync(string email, bool subscribed, string? tier = null)
    //{
    //    if (string.IsNullOrWhiteSpace(email)) return;

    //    var subject = subscribed ? "Newsletter Subscription Confirmed" : "Newsletter Unsubscribed";
    //    var body = subscribed
    //        ? $@"<h2 style='color:#00c380;'>Welcome aboard!</h2>
    //            <p>Thank you for joining our newsletter family. We’re excited to share fresh updates and stories with you every week.</p>
    //            <p>Warm regards,<br/><strong><em>The AFHP News Team</em></strong></p>"
    //        : @"<h2 style='color:#00c380;'>We’ll miss you!</h2>
    //            <p>You’ve successfully unsubscribed from our newsletter. We’re sorry to see you go, but you’re always welcome back anytime.</p>
    //            <p>Warm regards,<br/><strong><em>The AFHP News Team</em></strong></p>";

    //    await _emailSender.SendEmailAsync(email, subject, body);
    //}

    public async Task SendConfirmationEmailAsync(string email, bool subscribed, string? tier = null)
    {
        if (string.IsNullOrWhiteSpace(email)) return;

        var subject = subscribed ? "Newsletter Subscription Confirmed" : "Newsletter Unsubscribed";

        // ✅ Shared logo block
        var logo = @"<div style=""text-align:center; margin-bottom:20px;"">
                    <a href=""https://afhpnewssite.azurewebsites.net/"">
                        <img src=""https://afhpnewssite.azurewebsites.net/context/images/screenshot%202025-10-15%20103611.png"" 
                             alt=""AFHP News Logo"" 
                             style=""max-width:150px; height:auto;"" />
                    </a>
                 </div>";

        // ✅ Confirmation message
        var body = subscribed
            ? $@"{logo}
            <h2 style='color:#00c380; text-align:center;'>🎉 Welcome aboard!</h2>
            <p style='font-family:Segoe UI, Arial, sans-serif; font-size:14px; color:#333;'>
                Thank you for joining our newsletter family{(string.IsNullOrEmpty(tier) ? "" : $" as a <strong>{tier}</strong> member")}.
                We’re excited to share fresh updates and stories with you every week.
            </p>
            <p style='font-family:Segoe UI, Arial, sans-serif; font-size:14px; color:#333;'>
                You can manage your preferences anytime by visiting 
                <a href='https://afhpnewssite.azurewebsites.net/Newsletter/Manage' style='color:#0078d4;'>Manage Newsletter</a>.
            </p>
            <p style='margin-top:20px;'><strong><em>Warm regards,<br/>The AFHP News Team</em></strong></p>"
            : $@"{logo}
            <h2 style='color:#e53935; text-align:center;'>💔 We’ll miss you!</h2>
            <p style='font-family:Segoe UI, Arial, sans-serif; font-size:14px; color:#333;'>
                You’ve successfully unsubscribed from our newsletter. We’re sorry to see you go, but you’re always welcome back anytime.
            </p>
            <p style='font-family:Segoe UI, Arial, sans-serif; font-size:14px; color:#333;'>
                If you change your mind, you can re-subscribe here: 
                <a href='https://afhpnewssite.azurewebsites.net/Subscription/Index' style='color:#0078d4;'>Subscription Plans</a>.
            </p>
            <p style='margin-top:20px;'><strong><em>Warm regards,<br/>The AFHP News Team</em></strong></p>";

        await _emailSender.SendEmailAsync(email, subject, body);
    }


    public async Task SendWeeklyNewsletterAsync(Func<NewsletterSubscriptionEntity, Task<string>> bodyBuilder)
    {
        var subscribers = await GetSubscribersAsync();

        foreach (var sub in subscribers)
        {
            try
            {
                var userDetails = await _userService.GetUserDetailsAsync(sub.RowKey);
                if (string.IsNullOrWhiteSpace(userDetails?.Email))
                {
                    Console.WriteLine($"Skipping {sub.RowKey}: missing email.");
                    continue;
                }

                var body = await bodyBuilder(sub);

                await _emailSender.SendEmailAsync(
                    userDetails.Email,
                    "Your Weekly Newsletter",
                    body
                );
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error sending to {sub.RowKey}: {ex.Message}");
            }
        }
    }
}




