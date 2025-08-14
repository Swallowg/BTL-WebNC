using System.ComponentModel.DataAnnotations;

namespace BTL_RENTING.Models
{
    public class PasswordReset
    {
        public int Id { get; set; }
        
        [Required]
        [EmailAddress]
        public string Email { get; set; } = string.Empty;
        
        [Required]
        public string Token { get; set; } = string.Empty;
        
        [Required]
        public DateTime CreatedAt { get; set; } = DateTime.Now;
        
        [Required]
        public DateTime ExpiresAt { get; set; } = DateTime.Now.AddHours(24);
        
        public bool IsUsed { get; set; } = false;
    }
} 