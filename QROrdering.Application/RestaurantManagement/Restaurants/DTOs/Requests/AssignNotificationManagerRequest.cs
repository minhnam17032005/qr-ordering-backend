using System.ComponentModel.DataAnnotations;

namespace QROrdering.Application.RestaurantManagement.Restaurants.DTOs.Requests
{
    public class AssignNotificationManagerRequest
    {
        [Required]
        public Guid UserId { get; set; }
    }
}