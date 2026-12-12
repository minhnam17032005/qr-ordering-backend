using System.ComponentModel.DataAnnotations;

namespace QROrdering.Application.Platform.Restaurants.DTOs.Requests
{
    public class AssignRestaurantOwnerRequest
    {
        [Required]
        public Guid UserId { get; set; }
    }
}