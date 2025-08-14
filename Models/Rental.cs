using System.ComponentModel.DataAnnotations;

namespace BTL_RENTING.Models
{
    public class Rental
    {
        public int Id { get; set; }

        [Required]
        public int UserId { get; set; }

        [Required]
        public int RoomId { get; set; }

        [Required]
        [DataType(DataType.Date)]
        public DateTime StartDate { get; set; }

        [Required]
        [DataType(DataType.Date)]
        public DateTime EndDate { get; set; }

        [Required]
        public string Status { get; set; } = "Pending"; // Options: Pending, Confirmed, Completed, Cancelled

        public bool PaymentStatus { get; set; } = false;

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public DateTime? UpdatedAt { get; set; }

        // Navigation properties
        public User User { get; set; } = null!;
        public Room Room { get; set; } = null!;
    }
} 