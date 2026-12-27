using QROrdering.Domain.Enums;

namespace QROrdering.Application.History.OrderHistories.DTOs.Responses
{
    public class OrderHistoryListResponse
    {
        public Guid OrderId { get; set; }

        public string OrderCode { get; set; } = null!;

        public int TableNumber { get; set; }

        public OrderStatus OrderStatus { get; set; }//note

        public decimal TotalAmount { get; set; }

        public DateTime OrderCreatedAt { get; set; }

        public int ItemCount { get; set; }
    }
}