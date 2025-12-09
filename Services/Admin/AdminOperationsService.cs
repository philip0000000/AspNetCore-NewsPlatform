using AFHP_NewsSite.Data;
using AFHP_NewsSite.Models;
using AFHP_NewsSite.Models.DTOs;
using AFHP_NewsSite.Repository;
using AFHP_NewsSite.Services.Interfaces;
using AFHP_NewsSite.ViewModels;
using AFHP_NewsSite.ViewModels.Employee;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.Globalization;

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

    public async Task<PagedResultVM<UserSummaryDto>> GetFilteredUsersAsync(
        string? search, string? role, bool? isActive,
        int sortColumn, bool sortOrder, Func<IQueryable<ApplicationUser>, int, bool, IQueryable<ApplicationUser>> sortFunc,
        int pageNumber, int pageSize)
    {
        var query = _context.Users.AsNoTracking();

        // Filter any Role first
        if (!role.IsNullOrEmpty())
        {
            var userRoles = _context.Set<IdentityUserRole<string>>();
            //query = query
            //    .Join(userRoles, u => u.Id, ur => ur.UserId, (u, ur) => new { User = u, UserRole = ur })
            //    .Join(_context.Roles.Where(r => r.Name == role), x => x.UserRole.RoleId, r => r.Id, (x, r) => x.User)
            //    .Distinct();
            query = query.Where(u => userRoles
                        .Any(ur => ur.UserId == u.Id &&
                            _context.Roles.Any(r => r.Id == ur.RoleId && r.Name == role)));
        }

        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(u => u.Email.Contains(search) || u.FirstName.Contains(search) || u.LastName.Contains(search));

        if (isActive.HasValue)
            query = query.Where(u => u.IsActive == isActive.Value);

        query = sortFunc(query, sortColumn, sortOrder);

        var totalCount = await query.CountAsync();
        var usersList = await query
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        var result = new List<UserSummaryDto>();

        foreach (var user in usersList)
        {
            var roles = await _userManager.GetRolesAsync(user);
            //if (!string.IsNullOrEmpty(role) && !roles.Contains(role))
            //    continue;

            result.Add(new UserSummaryDto
            {
                Id = user.Id,
                Email = user.Email,
                FullName = $"{user.FirstName} {user.LastName}",
                RegistrationDate = user.RegistrationDate,
                Roles = roles.ToList(),
                IsActive = user.IsActive
            });
        }

        return new PagedResultVM<UserSummaryDto>
        {
            Items = result,
            TotalCount = totalCount,
            PageNumber = pageNumber,
            PageSize = pageSize
        };
    }

    public async Task<PagedResultVM<UserSubscriptionsDto>> GetFilteredUsersWithSubscriptionsAsync(
        string? search, string? type, bool? hasActiveSub,
        int sortColumn, bool sortOrder, Func<IQueryable<UserSubscriptionsDto>, int, bool, IQueryable<UserSubscriptionsDto>> sortFunc,
        int pageNumber, int pageSize)
    {
        var query = _context.Users.AsNoTracking()
            .Include(u => u.Subscriptions)
            .ThenInclude(s => s.Payment)
            .Include(u => u.Subscriptions)
            .ThenInclude(s => s.SubscriptionType)
            .Where(u => u.Subscriptions.Any()) // Only include users with subscriptions
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(u => u.Email.Contains(search) || u.FirstName.Contains(search) || u.LastName.Contains(search));

        if (hasActiveSub.HasValue)
            query = query.Where(u => u.Subscriptions.Any(s => s.IsActive) == hasActiveSub.Value);

        var queryDTO = query
            .Select(u => new UserSubscriptionsDto
            {
                User = u,
                LatestSub = u.Subscriptions.OrderByDescending(s => s.Created).First(),
            });

        if (!type.IsNullOrEmpty())
            queryDTO = queryDTO.Where(dto => dto.LatestSub.SubscriptionType.TypeName == type);

        queryDTO = sortFunc(queryDTO, sortColumn, sortOrder);

        var totalCount = await queryDTO.CountAsync();
        var result = await queryDTO
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return new PagedResultVM<UserSubscriptionsDto>
        {
            Items = result,
            TotalCount = totalCount,
            PageNumber = pageNumber,
            PageSize = pageSize
        };
    }

    public async Task<PagedResultVM<UserSummaryDto>> GetAllUsersAsync(int pageNumber, int pageSize)
    {
        var query = _userManager.Users
            .OrderBy(u => u.Email); // Optional: sort by email or another field

        var totalCount = await query.CountAsync();

        var users = await query
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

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

        return new PagedResultVM<UserSummaryDto>
        {
            Items = result,
            TotalCount = totalCount,
            PageNumber = pageNumber,
            PageSize = pageSize
        };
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

    public async Task<UserDetailsVM?> GetUserDetailsAsync(string id)
    {
        if (string.IsNullOrWhiteSpace(id))
            return null;

        var user = await _userManager.Users
            .Include(u => u.Subscriptions)
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.Id == id);

        if (user == null)
            return null;

        var roles = await _userManager.GetRolesAsync(user);

        return new UserDetailsVM
        {
            Id = user.Id,
            UserName = user.UserName ?? string.Empty,
            Email = user.Email ?? string.Empty,
            FirstName = user.FirstName,
            LastName = user.LastName,
            DOB = user.DOB,
            RegistrationDate = user.RegistrationDate,          
            IsActive = user.IsActive,
            EmailConfirmed = user.EmailConfirmed,
            HasActiveSubscription = user.Subscriptions?.Any(s =>
                s.IsPaid && s.IsActive && s.Expires > DateTime.UtcNow) == true,
            Roles = roles.OrderBy(r => r).ToList()
        };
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

    public async Task<List<SubscriptionType>> GetSubscriptionTypesAsync()
    {
        return await _context.SubscriptionTypes
            .ToListAsync();
    }

    //TO DO: Revisit this method later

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

    public async Task<SubscriptionStatsVM> GetSubsByTypeStatsAsync()
    {
        // Subcriptions by Type

        var stats = await _context.Subscriptions
            .Include(s => s.SubscriptionType)
            .Where(s => s.IsActive)
            .GroupBy(s => s.SubscriptionType.TypeName, (type, subscriptions) => new 
            {
                Type = type,
                Count = subscriptions.Count()
            })
            .OrderBy(g => g.Type)
            .ToListAsync();

        var viewModel = new SubscriptionStatsVM();
        foreach (var item in stats)
        {
            viewModel.Labels.Add(item.Type);
            viewModel.Data.Add(item.Count);
        }

        return viewModel;
    }

    public async Task<SubscriptionStatsVM> GetSubsRevenueByTypeStatsAsync()
    {
        var stats = await _context.Subscriptions
            .Include(s => s.SubscriptionType)
            .Where(s => s.IsActive)
            .GroupBy(s => s.SubscriptionType.TypeName, (type, subscriptions) => new
            {
                Type = type,
                Sum = subscriptions.Sum(s => s.Price)
            })
            .OrderBy(g => g.Type)
            .ToListAsync();

        var viewModel = new SubscriptionStatsVM();
        foreach (var item in stats)
        {
            viewModel.Labels.Add(item.Type);
            viewModel.Data.Add((int) item.Sum);
        }

        return viewModel;
    }

    public async Task<SubscriptionStatsVM> GetSubsByMonthStatsAsync(int year)
    {
        var stats = await _context.Subscriptions
            .Where(s => s.Created.Year == year)
            .GroupBy(s => s.Created.Month, (month, subscriptions) => new
            {
                Month = month,
                Count = subscriptions.Count()
            })
            .OrderBy(g => g.Month)
            .ToListAsync();
        
        var cultureInfo = new CultureInfo("en-US");
        var viewModel = new SubscriptionStatsVM();
        for (int m = 1; m <= 12; m++)
        {
            viewModel.Labels.Add(new DateTime(2025, m, 1).ToString("MMMM", cultureInfo));
            viewModel.Data.Add(0);
        }

        foreach (var item in stats)
            viewModel.Data[item.Month - 1] = (int) item.Count;

        return viewModel;
    }
}
