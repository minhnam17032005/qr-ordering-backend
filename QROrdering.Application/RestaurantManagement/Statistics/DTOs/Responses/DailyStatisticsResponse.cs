namespace QROrdering.Application.RestaurantManagement.Statistics.DTOs.Responses
{
    public class DailyStatisticsResponse
    {
        public DateTime RevenueDate { get; set; }

        public int TotalOrders { get; set; }

        public int CompletedOrders { get; set; }

        public int CancelledOrders { get; set; }

        public int TotalItemsSold { get; set; }

        public decimal TotalRevenue { get; set; }
    }
}
