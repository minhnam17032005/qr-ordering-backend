using QROrdering.Application.RestaurantManagement.Statistics.DTOs.Responses;

namespace QROrdering.Application.RestaurantManagement.Statistics.Interfaces
{
    public interface IStatisticsRepository
    {
        Task<bool> RestaurantExistsAsync(Guid restaurantId);

        Task<StatisticsOverviewResponse> GetOverviewAsync(
            Guid restaurantId,
            DateTime fromDate,
            DateTime toDate);

        Task<List<DailyStatisticsResponse>> GetDailyAsync(
            Guid restaurantId,
            DateTime fromDate,
            DateTime toDate);
    }
}
