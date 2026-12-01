using QROrdering.Application.RestaurantManagement.Restaurants.DTOs.Requests;
using QROrdering.Application.RestaurantManagement.Restaurants.DTOs.Responses;

namespace QROrdering.Application.RestaurantManagement.Restaurants.Interfaces
{
    public interface IRestaurantService
    {
        Task<RestaurantResponse> GetByIdAsync(Guid restaurantId);

        Task<RestaurantResponse> UpdateAsync(
            Guid restaurantId,
            UpdateRestaurantRequest request);

        Task<List<NotificationManagerCandidateResponse>>
            GetNotificationManagerCandidatesAsync(Guid restaurantId);

        Task<RestaurantResponse> AssignNotificationManagerAsync(
            Guid restaurantId,
            AssignNotificationManagerRequest request);

        Task<RestaurantResponse> RemoveNotificationManagerAsync(
            Guid restaurantId);
    }
}