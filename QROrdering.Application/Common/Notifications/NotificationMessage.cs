namespace QROrdering.Application.Common.Notifications
{
    public class NotificationMessage
    {
        public string Type { get; set; } = null!;

        public string Title { get; set; } = null!;

        public string Content { get; set; } = null!;

        public Guid RestaurantId { get; set; }

        public Guid ReferenceId { get; set; }

        public DateTime CreatedAt { get; set; }
    }
}