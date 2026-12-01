using QROrdering.Application.Common.Pagination;
using QROrdering.Domain.Enums;

namespace QROrdering.Application.History.OrderHistories.DTOs.Requests
{
    public class OrderHistoryPagedRequest : PagedRequest
    {
        public OrderStatus? Status { get; set; }

        public DateTime? FromDate { get; set; }

        public DateTime? ToDate { get; set; }
    }
}