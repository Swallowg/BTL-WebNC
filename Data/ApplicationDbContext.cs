using BTL_RENTING.Models;
using Microsoft.EntityFrameworkCore;

namespace BTL_RENTING.Data
{
    public class ApplicationDbContext : DbContext
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<Category> Category { get; set; }
        public DbSet<Room> Rooms { get; set; }
        public DbSet<Rental> Rentals { get; set; }
        public DbSet<Comment> Comments { get; set; }
        public DbSet<User> Users { get; set; }
        public DbSet<PasswordReset> PasswordResets { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Configure relationships
            modelBuilder.Entity<Room>()
                .HasOne(r => r.Owner)
                .WithMany(u => u.OwnedRooms)
                .HasForeignKey(r => r.OwnerId);

            modelBuilder.Entity<Room>()
                .HasOne(r => r.Category)
                .WithMany(c => c.Rooms)
                .HasForeignKey(r => r.idCategory);

            modelBuilder.Entity<Rental>()
                .HasOne(r => r.User)
                .WithMany(u => u.Rentals)
                .HasForeignKey(r => r.UserId);

            modelBuilder.Entity<Rental>()
                .HasOne(r => r.Room)
                .WithMany(r => r.Rentals)
                .HasForeignKey(r => r.RoomId);

            modelBuilder.Entity<Comment>()
                .HasOne(c => c.User)
                .WithMany(u => u.Comments)
                .HasForeignKey(c => c.UserId);

            modelBuilder.Entity<Comment>()
                .HasOne(c => c.Room)
                .WithMany(r => r.Comments)
                .HasForeignKey(c => c.RoomId);
        }
    }
} 