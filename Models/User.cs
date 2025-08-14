using System.ComponentModel.DataAnnotations;

namespace BTL_RENTING.Models
{
    public class User
    {
        public int Id { get; set; }

        [Required]
        [StringLength(100)]
        public string FullName { get; set; } = string.Empty;

        [StringLength(20)]
        public string CCCD { get; set; } = string.Empty;

        [Required]
        public string Address { get; set; } = string.Empty;

        [Required]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required]
        public string PasswordHash { get; set; } = string.Empty;

        [Phone]
        [Required]
        public string PhoneNumber { get; set; } = string.Empty;

        public string Role { get; set; } = "user"; // admin, user

        public ICollection<Room> OwnedRooms { get; set; } = new List<Room>();
        public ICollection<Rental> Rentals { get; set; } = new List<Rental>();
        public ICollection<Comment> Comments { get; set; } = new List<Comment>();
    }
} 