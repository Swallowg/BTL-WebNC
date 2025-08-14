using BTL_RENTING.Data;
using BTL_RENTING.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BTL_RENTING.Controllers
{
    public class CommentController : Controller
    {
        private readonly ApplicationDbContext _context;// AppDbC được inject thông qua constructor 

        public CommentController(ApplicationDbContext context)
        {
            _context = context;
        }

        // POST: Comment/Create
        //Nhận dl từ phía client Ajax, tạo 1 đánh giá mới trong hệ thống
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([FromBody] Comment comment)
        {
            try
            {
                // Check if user is logged in
                int? userId = HttpContext.Session.GetInt32("UserId");
                if (userId == null)
                {
                    return Json(new { success = false, message = "Bạn cần đăng nhập để gửi đánh giá." });
                }

                // Validate room exists
                var room = await _context.Rooms.FindAsync(comment.RoomId);
                if (room == null)
                {
                    return Json(new { success = false, message = "Phòng không tồn tại." });
                }

                // Validate content
                if (string.IsNullOrWhiteSpace(comment.Content))
                {
                    return Json(new { success = false, message = "Nội dung đánh giá không được để trống." });
                }

                // Set user ID and timestamps
                comment.UserId = userId.Value;
                comment.CreatedAt = DateTime.Now;

                _context.Add(comment);
                await _context.SaveChangesAsync();
                
                return Json(new { success = true, message = "Đánh giá của bạn đã được gửi thành công." });
            }
            catch (Exception ex)
            {
                // Log error (in a real application)
                Console.WriteLine(ex);
                return Json(new { success = false, message = "Có lỗi xảy ra khi gửi đánh giá. Vui lòng thử lại." });
            }
        }

        // DELETE: Comment/Delete/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            // Check if user is logged in
            int? userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
            {
                TempData["Error"] = "Bạn cần đăng nhập để xóa đánh giá.";
                return RedirectToAction("Index", "Room");
            }

            try
            {
                var comment = await _context.Comments
                    .Include(c => c.Room)
                    .FirstOrDefaultAsync(m => m.Id == id);
                
                if (comment == null)
                {
                    TempData["Error"] = "Không tìm thấy đánh giá.";
                    return RedirectToAction("Index", "Room");
                }

                // Check if user owns the comment or is admin
                string? userRole = HttpContext.Session.GetString("UserRole");
                if (comment.UserId != userId && userRole != "admin")
                {
                    TempData["Error"] = "Bạn không có quyền xóa đánh giá này.";
                    return RedirectToAction("Details", "Room", new { id = comment.RoomId });
                }

                _context.Comments.Remove(comment);
                await _context.SaveChangesAsync();
                
                TempData["Success"] = "Đánh giá đã được xóa thành công.";
                return RedirectToAction("Details", "Room", new { id = comment.RoomId });
            }
            catch (Exception ex)
            {
                // Log error (in a real application)
                Console.WriteLine(ex);
                TempData["Error"] = "Có lỗi xảy ra khi xóa đánh giá. Vui lòng thử lại.";
                return RedirectToAction("Index", "Room");
            }
        }
    }
} 