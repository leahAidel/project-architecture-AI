using System.ComponentModel.DataAnnotations;
using static project.Models.Gift;

namespace project.Models.DTO
{
    public class GiftDTO
    {
        [Required(ErrorMessage = "Gift name is required")]
        [MinLength(2, ErrorMessage = "Gift name must be at least 2 characters")]
        [MaxLength(100, ErrorMessage = "Gift name cannot exceed 100 characters")]
        public string Name { get; set; }

        [MaxLength(500, ErrorMessage = "Description cannot exceed 500 characters")]
        public string Description { get; set; }

        [Required(ErrorMessage = "Amount is required")]
        public int Amount { get; set; }

        [Required(ErrorMessage = "Price is required")]
        public int Price { get; set; }

        [Required(ErrorMessage = "AvailableTickets is required")]
        public int AvailableTickets { get; set; }

        [Required(ErrorMessage = "SponsorId is required")]
        public int SponsorId { get; set; }

        public string ImageUrl { get; set; }

        [Required(ErrorMessage = "Category is required")]
        public GiftCategory Category { get; set; }
    }
}
