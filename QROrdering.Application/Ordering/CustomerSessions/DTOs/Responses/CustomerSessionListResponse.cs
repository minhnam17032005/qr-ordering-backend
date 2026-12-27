using QROrdering.Domain.Enums;

namespace QROrdering.Application.Ordering.CustomerSessions.DTOs.Responses
{
    public class CustomerSessionListResponse
    {
        public Guid Id { get; set; }

        public Guid TableId { get; set; }

        public int TableNumber { get; set; }

        public string Status { get; set; } = null!;

        public DateTime StartedAt { get; set; }

        public DateTime? EndedAt { get; set; }
    }
}