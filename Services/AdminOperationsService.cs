using AFHP_NewsSite.Data;
using AFHP_NewsSite.Models;
using AFHP_NewsSite.Models.DTOs;
using AFHP_NewsSite.Repository;
using AFHP_NewsSite.Services.Interfaces;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

public class AdminOperationsService : IAdminOperationsService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly RoleManager<ApplicationRole> _roleManager;
    private readonly ISubscriptionRepository _subscriptionRepo;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ApplicationDbContext _context;

    public AdminOperationsService(
        UserManager<ApplicationUser> userManager,
        RoleManager<ApplicationRole> roleManager,
        ISubscriptionRepository subscriptionRepo,
        IHttpClientFactory httpClientFactory,
        ApplicationDbContext context)
    {
        _userManager = userManager;
        _roleManager = roleManager;
        _subscriptionRepo = subscriptionRepo;
        _httpClientFactory = httpClientFactory;
        _context = context;
    }

    public async Task<List<UserSummaryDto>> GetAllUsersAsync()
    {
        var users = _userManager.Users.ToList();
        var result = new List<UserSummaryDto>();

        foreach (var user in users)
        {
            var roles = await _userManager.GetRolesAsync(user);
            result.Add(new UserSummaryDto
            {
                Id = user.Id,
                Email = user.Email,
                FullName = $"{user.FirstName} {user.LastName}",
                Roles = roles.ToList(),
                IsActive = user.IsActive
            });
        }

        return result;
    }

    public async Task<UserSummaryDto?> GetUserByIdAsync(string userId)
    {
        var user = await _userManager.FindByIdAsync(userId);
        if (user == null) return null;

        var roles = await _userManager.GetRolesAsync(user);
        return new UserSummaryDto
        {
            Id = user.Id,
            Email = user.Email,
            FullName = $"{user.FirstName} {user.LastName}",
            Roles = roles.ToList(),
            IsActive = user.IsActive
        };
    }

    public async Task<bool> UpdateUserRoleAsync(string userId, string newRole)
    {
        var user = await _userManager.FindByIdAsync(userId);
        if (user == null || !await _roleManager.RoleExistsAsync(newRole)) return false;

        var currentRoles = await _userManager.GetRolesAsync(user);
        await _userManager.RemoveFromRolesAsync(user, currentRoles);
        await _userManager.AddToRoleAsync(user, newRole);

        return true;
    }

    public async Task<bool> ToggleUserStatusAsync(string userId)
    {
        var user = await _userManager.FindByIdAsync(userId);
        if (user == null) return false;

        user.IsActive = !user.IsActive;
        _context.Users.Update(user);
        await _context.SaveChangesAsync();

        return true;
    }


    public async Task<bool> DeleteUserAsync(string userId)
    {
        var user = await _userManager.FindByIdAsync(userId);
        if (user == null) return false;

        var result = await _userManager.DeleteAsync(user);
        return result.Succeeded;
    }

    public async Task<bool> CreateUserAsync(string email, string password, string role, string firstName, string lastName)
    {
        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            FirstName = firstName,
            LastName = lastName,
            IsActive = true,
            RegistrationDate = DateTime.UtcNow
        };

        var result = await _userManager.CreateAsync(user, password);
        if (!result.Succeeded) return false;

        var roleResult = await _userManager.AddToRoleAsync(user, role);
        return roleResult.Succeeded;
    }

    public async Task<SubscriptionStatsDto> GetSubscriptionStatsAsync()
    {
        var subscriptions = await _subscriptionRepo.GetAllAsync();
        var active = subscriptions.Count(s => s.Expires > DateTime.UtcNow);
        var expired = subscriptions.Count - active;

        return new SubscriptionStatsDto
        {
            Total = subscriptions.Count,
            Active = active,
            Expired = expired
        };
    }

    //public async Task<SiteAnalyticsDto> GetSiteAnalyticsAsync()
    //{
    //    var totalUsers = await _context.Users.CountAsync();
    //    var activeSubscriptions = await _context.Subscriptions.CountAsync(s => s.Expires > DateTime.UtcNow);
    //    var publishedArticles = await _context.Articles.CountAsync(a => a.PublishedTime != null);
    //    var viewsToday = await _context.Articles.Where(a => a.DateStamp.Date == DateTime.UtcNow.Date).SumAsync(a => a.Views);
    //    var likesToday = await _context.Articles.Where(a => a.DateStamp.Date == DateTime.UtcNow.Date).SumAsync(a => a.Likes);

    //    return new SiteAnalyticsDto
    //    {
    //        TotalUsers = totalUsers,
    //        ActiveSubscriptions = activeSubscriptions,
    //        ArticlesPublished = publishedArticles,
    //        ViewsToday = viewsToday,
    //        LikesToday = likesToday
    //    };
    //}

    //public async Task<List<ArticleDto>> GetAllArticlesAsync(bool includeArchived = false)
    //{
    //    var articles = await _context.Articles
    //        .Where(a => includeArchived || !a.ArticleStatus.StatusName.Equals("Archived"))
    //        .Include(a => a.Category)
    //        .Include(a => a.ArticleStatus)
    //        .OrderByDescending(a => a.CreatedTime)
    //        .ToListAsync();

    //    return articles.Select(a => new ArticleDto
    //    {
    //        Id = a.Id,
    //        Headline = a.Headline,
    //        Category = a.Category?.Name ?? "Uncategorized",
    //        Status = a.ArticleStatus?.StatusName ?? "Unknown",
    //        Created = a.CreatedTime,
    //        Published = a.PublishedTime,
    //        IsEditorChoice = a.IsEditorChoice
    //    }).ToList();
    //}

    public async Task<List<ArticleDto>> GetAllArticlesAsync(bool includeArchived = false)
    {
        var articles = await _context.Articles
            .Where(a => includeArchived || !a.ArticleStatus.StatusName.Equals("Archived"))
            .Include(a => a.Category)
            .Include(a => a.ArticleStatus)
            .OrderByDescending(a => a.CreatedTime)
            .Select(a => new ArticleDto
            {
                Id = a.Id,
                Headline = a.Headline,
                Category = a.Category != null ? a.Category.Name : "Uncategorized",
                Status = a.ArticleStatus != null ? a.ArticleStatus.StatusName : "Unknown",
                Created = a.CreatedTime,
                Published = a.PublishedTime,
                IsEditorChoice = a.IsEditorChoice,
                AuthorId = a.AuthorId 
            })
            .ToListAsync();

        return articles;
    }

}
