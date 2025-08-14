using System.ComponentModel.DataAnnotations;

namespace BTL_RENTING.Models
{
    public class Comment
    {
        public int Id { get; set; }

        [Required]
        public int UserId { get; set; }

        [Required]
        public int RoomId { get; set; }

        [Required]
        public string Content { get; set; } = string.Empty;

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public DateTime? UpdatedAt { get; set; }

        public User User { get; set; } = null!;
        public Room Room { get; set; } = null!;
    }
} 