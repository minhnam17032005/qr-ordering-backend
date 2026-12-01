using QROrdering.Domain.Enums;

namespace QROrdering.Application.History.OrderHistories.DTOs.Responses
{
    public class OrderItemHistoryResponse
    {
        public Guid ProductId { get; set; }

        public string ProductName { get; set; } = null!;

        public int Quantity { get; set; }

        public decimal UnitPrice { get; set; }

        public string? Note { get; set; }

        public OrderItemStatus Status { get; set; }
    }
}