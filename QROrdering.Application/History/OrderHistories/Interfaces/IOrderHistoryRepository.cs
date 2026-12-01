using QROrdering.Application.History.OrderHistories.DTOs.Requests;
using QROrdering.Application.History.OrderHistories.DTOs.Responses;

namespace QROrdering.Application.History.OrderHistories.Interfaces
{
    public interface IOrderHistoryRepository
    {
        Task<bool> RestaurantExistsAsync(Guid restaurantId);

        Task<int> CountByRestaurantAsync(
            Guid restaurantId,
            OrderHistoryPagedRequest request);

        Task<List<OrderHistoryListResponse>> GetPagedByRestaurantAsync(
            Guid restaurantId,
            OrderHistoryPagedRequest request);

        Task<OrderHistoryDetailResponse?> GetByOrderIdInRestaurantAsync(
            Guid restaurantId,
            Guid orderId);
    }
}