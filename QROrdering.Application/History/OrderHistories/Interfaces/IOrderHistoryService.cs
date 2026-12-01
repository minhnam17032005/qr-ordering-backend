using QROrdering.Application.Common.Pagination;
using QROrdering.Application.History.OrderHistories.DTOs.Requests;
using QROrdering.Application.History.OrderHistories.DTOs.Responses;

namespace QROrdering.Application.History.OrderHistories.Interfaces
{
    public interface IOrderHistoryService
    {
        Task<PagedResponse<OrderHistoryListResponse>> GetOrderHistoriesAsync(
            Guid restaurantId,
            OrderHistoryPagedRequest request);

        Task<OrderHistoryDetailResponse> GetOrderHistoryByIdAsync(
            Guid restaurantId,
            Guid orderId);
    }
}