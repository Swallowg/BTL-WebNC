using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace BTL_RENTING.Models
{
    public class Room
    {
        public int Id { get; set; }

        [Required]
        [StringLength(255)]
        public string Title { get; set; } = string.Empty;

        [Required]
        public string Description { get; set; } = string.Empty;

        [Required]
        [StringLength(255)]
        public string Address { get; set; } = string.Empty;

        [Required]
        [Column(TypeName = "decimal(12,2)")]
        public decimal Price { get; set; }

        [Required]
        public int OwnerId { get; set; }

        [Required]
        public int MaxOccupants { get; set; }

        [Required]
        public int idCategory { get; set; }

        public string? ImageUrl { get; set; }

        [Display(Name = "Có sẵn")]
        public bool IsAvailable { get; set; }
        // Thêm VerifyKey
        [Display(Name = "Mã xác thực")]
        [Required(ErrorMessage = "Mã xác thực không được bỏ trống")]
        [StringLength(10, MinimumLength = 10, ErrorMessage = "Verify Key phải có đúng 10 ký tự.")]
        [RegularExpression(@"^[0-9].*", ErrorMessage = "Verify Key phải bắt đầu bằng một chữ số.")]
        public string VerifyKey { get; set; } = string.Empty;
    
        public User Owner { get; set; } = null!;
        public Category Category { get; set; } = null!;
        public ICollection<Rental> Rentals { get; set; } = new List<Rental>();
        public ICollection<Comment> Comments { get; set; } = new List<Comment>();
    }
} 