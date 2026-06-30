using KitaShop.Data;
using KitaShop.Models;
using Microsoft.AspNetCore.Http;

namespace KitaShop.Services
{
    public class ActivityLogService : IActivityLogService
    {
        private readonly KitaShopContext _context;
        private readonly IHttpContextAccessor _httpContextAccessor;

        public ActivityLogService(
            KitaShopContext context,
            IHttpContextAccessor httpContextAccessor)
        {
            _context = context;
            _httpContextAccessor = httpContextAccessor;
        }

        public async Task LogAsync(
            string actionType,
            string moduleName,
            string? entityName,
            int? entityId,
            string description,
            string? oldValue = null,
            string? newValue = null)
        {
            var httpContext = _httpContextAccessor.HttpContext;

            int? userId = httpContext?.Session.GetInt32("UserId");
            string? username = httpContext?.Session.GetString("Username");
            string? role = httpContext?.Session.GetString("Role");

            string? ipAddress = httpContext?.Connection.RemoteIpAddress?.ToString();

            var log = new ActivityLog
            {
                UserId = userId,
                Username = username,
                Role = role,
                ActionType = actionType,
                ModuleName = moduleName,
                EntityName = entityName,
                EntityId = entityId,
                Description = description,
                OldValue = oldValue,
                NewValue = newValue,
                IpAddress = ipAddress,
                CreatedDate = DateTime.Now
            };

            _context.ActivityLogs.Add(log);
            await _context.SaveChangesAsync();
        }
    }
}