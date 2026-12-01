using QROrdering.Application.RestaurantManagement.Statistics.DTOs.Responses;

namespace QROrdering.Application.RestaurantManagement.Statistics.Interfaces
{
    public interface IStatisticsService
    {
        Task<StatisticsOverviewResponse> GetOverviewAsync(
            Guid restaurantId,
            DateTime? fromDate,
            DateTime? toDate);

        Task<List<DailyStatisticsResponse>> GetDailyAsync(
            Guid restaurantId,
            DateTime? fromDate,
            DateTime? toDate);
    }
}
