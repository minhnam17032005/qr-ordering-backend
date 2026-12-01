using System.ComponentModel.DataAnnotations;
using QROrdering.Domain.Enums;

namespace QROrdering.Domain.Entities.History
{

    public class OrderItemHistory : BaseEntity
    {
        public Guid OrderHistoryId { get; set; }

        // ID sản phẩm gốc, không tạo Foreign Key đến Products.
        public Guid ProductId { get; set; }

        // Snapshot thông tin sản phẩm tại thời điểm đặt hàng.
        public string ProductName { get; set; } = null!;

        public int Quantity { get; set; }

        public decimal UnitPrice { get; set; }

        public string? Note { get; set; }

        public OrderItemStatus Status { get; set; }

        public OrderHistory OrderHistory { get; set; } = null!;
    }

}
