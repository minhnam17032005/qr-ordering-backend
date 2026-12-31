using QROrdering.Domain.Enums;

namespace QROrdering.Application.Ordering.Payments.DTOs.Responses
{
    public class PaymentListResponse
    {
        public Guid Id { get; set; }

        public Guid CustomerSessionId { get; set; }

        public int TableNumber { get; set; }

        public string PaymentMethod { get; set; } = null!;

        public string Status { get; set; } = null!;

        public decimal Amount { get; set; }

        public DateTime CreatedAt { get; set; }

        public DateTime? PaidAt { get; set; }
    }
}