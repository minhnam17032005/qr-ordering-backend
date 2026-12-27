using QROrdering.Domain.Enums;

namespace QROrdering.Application.RestaurantManagement.Tables.DTOs.Responses
{
    public class TableListResponse
    {
        public Guid Id { get; set; }

        public int TableNumber { get; set; }

        public string Status { get; set; } = null!;

        public bool IsActive { get; set; }
    }
}