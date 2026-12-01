namespace QROrdering.Application.History.OrderArchiving.Models
{
    public class OrderArchiveCandidate
    {
        public Guid RestaurantId { get; set; }

        public Guid CustomerSessionId { get; set; }
    }
}