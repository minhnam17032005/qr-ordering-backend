using QROrdering.Application.RestaurantManagement.Restaurants.DTOs.Responses;
using QROrdering.Domain.Entities.RestaurantManagement;

namespace QROrdering.Application.RestaurantManagement.Restaurants.Interfaces
{
    public interface IRestaurantRepository
    {
        Task<RestaurantResponse?> GetByIdAsync(Guid restaurantId);

        Task<Restaurant?> GetEntityByIdAsync(Guid restaurantId);

        Task<List<NotificationManagerCandidateResponse>>
            GetNotificationManagerCandidatesAsync(Guid restaurantId);

        Task<bool> IsEligibleNotificationManagerAsync(
            Guid restaurantId,
            Guid userId);

        Task<bool> IsActiveMemberAsync(
            Guid userId,
            Guid restaurantId);
    }
}