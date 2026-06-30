namespace KitaShop.Services
{
    public interface IActivityLogService
    {
        Task LogAsync(
            string actionType,
            string moduleName,
            string? entityName,
            int? entityId,
            string description,
            string? oldValue = null,
            string? newValue = null
        );
    }
}