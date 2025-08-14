using BTL_RENTING.Data;
using BTL_RENTING.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BTL_RENTING.Controllers
{
    public class RentalController : Controller
    {
        private readonly ApplicationDbContext _context;

        public RentalController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: Rental/MyRentals
        //Hiện danh sách các đơn thuê của ng dùng
        public async Task<IActionResult> MyRentals()
        {
            // Get current user ID from session
            int userId = HttpContext.Session.GetInt32("UserId") ?? 1;
            
            var rentals = await _context.Rentals
                .Include(r => r.Room)
                    .ThenInclude(r => r.Category)
                .Include(r => r.Room)
                    .ThenInclude(r => r.Owner)
                .Include(r => r.User)
                .Where(r => r.UserId == userId)
                .OrderByDescending(r => r.CreatedAt)
                .ToListAsync();

            return View(rentals);
        }

        // POST: Rental/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(int roomId, DateTime startDate, DateTime endDate)
        {
            var room = await _context.Rooms
                .Include(r => r.Owner)
                .FirstOrDefaultAsync(r => r.Id == roomId);
            
            if (room == null)
            {
                return NotFound(new { success = false, message = "Không tìm thấy phòng trọ" });
            }
            
            if (!room.IsAvailable)
            {
                return BadRequest(new { success = false, message = "Phòng trọ này đã được thuê" });
            }

            if (startDate >= endDate)
            {
                return BadRequest(new { success = false, message = "Ngày bắt đầu phải trước ngày kết thúc" });
            }

            if (startDate < DateTime.Now)
            {
                return BadRequest(new { success = false, message = "Ngày bắt đầu không thể là ngày trong quá khứ" });
            }

            // Get current user ID from session
            int userId = HttpContext.Session.GetInt32("UserId") ?? 1;
            
            var rental = new Rental
            {
                RoomId = roomId,
                UserId = userId,
                StartDate = startDate,
                EndDate = endDate,
                Status = "Pending",
                PaymentStatus = false,
                CreatedAt = DateTime.Now
            };

            _context.Rentals.Add(rental);
            await _context.SaveChangesAsync();

            if (Request.Headers["X-Requested-With"] == "XMLHttpRequest" || Request.Headers["Accept"].ToString().Contains("application/json"))
            {
                return Json(new { success = true, rentalId = rental.Id });
            }

            // Redirect to payment page
            return RedirectToAction(nameof(Payment), new { id = rental.Id });
        }

        // GET: Rental/Payment/5
        public async Task<IActionResult> Payment(int id)
        {
            var rental = await _context.Rentals
                .Include(r => r.Room)
                    .ThenInclude(r => r.Owner)
                .Include(r => r.User)
                .FirstOrDefaultAsync(r => r.Id == id);

            if (rental == null)
            {
                return NotFound();
            }

            // Get current user ID from session
            int userId = HttpContext.Session.GetInt32("UserId") ?? 1;
            if (rental.UserId != userId)
            {
                return Forbid();
            }

            // Nếu đã thanh toán, chuyển đến trang ThankYou
            if (rental.PaymentStatus)
            {
                return RedirectToAction(nameof(ThankYou), new { id = rental.Id });
            }

            return View(rental);
        }

        // POST: Rental/ConfirmPayment/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ConfirmPayment(int id)
        {
            var rental = await _context.Rentals
                .Include(r => r.Room)
                    .ThenInclude(r => r.Owner)
                .Include(r => r.User)
                .FirstOrDefaultAsync(r => r.Id == id);

            if (rental == null)
            {
                return NotFound();
            }

            // Get current user ID from session
            int userId = HttpContext.Session.GetInt32("UserId") ?? 1;
            if (rental.UserId != userId)
            {
                return Forbid();
            }

            // Calculate payment based on monthly pricing (just for reference)
            // decimal roomPrice = rental.Room?.Price ?? 0; 
            // int days = (int)(rental.EndDate - rental.StartDate).TotalDays;
            // decimal months = days / 30.0m; 
            // decimal totalAmount = roomPrice * months; 
            // decimal depositAmount = totalAmount * 0.1m;

            // Update payment status
            rental.PaymentStatus = true;
            rental.Status = "Confirmed"; // Cập nhật trạng thái sang "Confirmed" sau khi thanh toán
            rental.UpdatedAt = DateTime.Now;
            
            await _context.SaveChangesAsync();

            if (Request.Headers["X-Requested-With"] == "XMLHttpRequest" || Request.Headers["Accept"].ToString().Contains("application/json"))
            {
                return Json(new { success = true });
            }

            // Sau khi xử lý thanh toán thành công, chuyển đến trang cảm ơn
            return RedirectToAction(nameof(ThankYou), new { id = rental.Id });
        }

        // GET: Rental/ThankYou/5
        public async Task<IActionResult> ThankYou(int id)
        {
            var rental = await _context.Rentals
                .Include(r => r.Room)
                    .ThenInclude(r => r.Owner)
                .Include(r => r.User)
                .FirstOrDefaultAsync(r => r.Id == id);

            if (rental == null)
            {
                return NotFound();
            }

            return View(rental);
        }

        // GET: Rental/Cancel/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cancel(int id)
        {
            var rental = await _context.Rentals
                .Include(r => r.Room)
                    .ThenInclude(r => r.Owner)
                .Include(r => r.User)
                .FirstOrDefaultAsync(r => r.Id == id);
            
            if (rental == null)
            {
                return NotFound();
            }

            // Get current user ID from session
            int userId = HttpContext.Session.GetInt32("UserId") ?? 1;
            if (rental.UserId != userId)
            {
                return Forbid();
            }

            // Only pending reservations can be canceled
            if (rental.Status != "Pending")
            {
                return BadRequest(new { success = false, message = "Chỉ có thể hủy đơn đặt phòng đang chờ xác nhận" });
            }

            rental.Status = "Cancelled";
            rental.UpdatedAt = DateTime.Now;
            
            await _context.SaveChangesAsync();

            if (Request.Headers["X-Requested-With"] == "XMLHttpRequest" || Request.Headers["Accept"].ToString().Contains("application/json"))
            {
                return Json(new { success = true });
            }

            return RedirectToAction(nameof(MyRentals));
        }

        // GET: Rental/RentalDetails/5
        public async Task<IActionResult> RentalDetails(int id)
        {
            // Get current user ID from session
            int userId = HttpContext.Session.GetInt32("UserId") ?? 1;
            
            var rental = await _context.Rentals
                .Include(r => r.Room)
                    .ThenInclude(r => r.Category)
                .Include(r => r.Room)
                    .ThenInclude(r => r.Owner)
                .Include(r => r.User)
                .FirstOrDefaultAsync(r => r.Id == id);

            if (rental == null)
            {
                return NotFound();
            }

            // Only allow the owner of the rental or the room owner to see details
            if (rental.UserId != userId && rental.Room.OwnerId != userId)
            {
                return Forbid();
            }

            return View(rental);
        }
    }
} 