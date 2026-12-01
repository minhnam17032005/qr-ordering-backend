
using QROrdering.Domain.Entities.RestaurantManagement;
using QROrdering.Domain.Enums;

namespace QROrdering.Domain.Entities.History
{

    public class OrderHistory : BaseEntity
    {
        public Guid RestaurantId { get; set; }

        // ID của Order gốc, chỉ dùng để tham chiếu lịch sử.
        // Không tạo Foreign Key đến Orders.
        public Guid OrderId { get; set; }

        public string OrderCode { get; set; } = null!;

        public int TableNumber { get; set; }

        public OrderStatus OrderStatus { get; set; }

        public decimal TotalAmount { get; set; }

        // Thời điểm Order gốc được tạo, không phải thời điểm archive.
        public DateTime OrderCreatedAt { get; set; }

        public string? Note { get; set; }

        public Restaurant Restaurant { get; set; } = null!;

        public ICollection<OrderItemHistory> OrderItemHistories { get; set; }
            = new List<OrderItemHistory>();
    }

}
