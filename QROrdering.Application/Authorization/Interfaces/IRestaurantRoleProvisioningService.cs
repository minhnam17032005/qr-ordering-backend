namespace QROrdering.Application.Authorization.Interfaces
{
    public interface IRestaurantRoleProvisioningService
    {
        Task<Guid> CreateDefaultRolesAsync(Guid restaurantId);
    }
}