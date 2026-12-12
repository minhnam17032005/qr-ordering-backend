
using System.ComponentModel.DataAnnotations;

namespace QROrdering.Application.RestaurantManagement.Restaurants.DTOs.Requests
{
    public class CreateRestaurantRegistrationRequest
    {
        // Người đăng ký

        [Required]
        [MaxLength(150)]
        public string ContactName { get; set; } = null!;

        [Required]
        [EmailAddress]
        [MaxLength(255)]
        public string Email { get; set; } = null!;

        [MaxLength(20)]
        public string? PhoneNumber { get; set; }

        // Thông tin nhà hàng

        [Required]
        [MaxLength(200)]
        public string RestaurantName { get; set; } = null!;

        [Required]
        [MaxLength(500)]
        public string RestaurantAddress { get; set; } = null!;

        [MaxLength(20)]
        public string? RestaurantPhoneNumber { get; set; }

        [EmailAddress]
        [MaxLength(255)]
        public string? RestaurantEmail { get; set; }

        [MaxLength(1000)]
        public string? RestaurantDescription { get; set; }

        [Url]
        [MaxLength(500)]
        public string? RestaurantLogoUrl { get; set; }
    }
}
