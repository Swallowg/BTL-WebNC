using BTL_RENTING.Data;
using BTL_RENTING.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Threading.Tasks;

namespace BTL_RENTING.Controllers
{
    public class AdminController : Controller
    {
        //ADbC là Lớp truy cập CSDL, dùng Dependency Injection để lấy dl từ các bảng 
        private readonly ApplicationDbContext _context;

        public AdminController(ApplicationDbContext context)
        {
            _context = context;
        }

        //Kiểm tra quyền admin
        private bool IsAdmin()
        {
            string? userRole = HttpContext.Session.GetString("UserRole");
            return userRole == "admin";
            //Kiểm tra nếu Session["UserRole"]== "admin" thì xác nhận ng dùng là admin
        }

        private IActionResult RedirectToAdminLogin()
        {
            //Dùng khi người dùng chưa đăng nhập hoặc không phải admin → chuyển về trang đăng nhập.
            return RedirectToAction(nameof(Login));
        }

        [HttpGet]
        //Trả về form đăng nhập nếu chưa đăng nhập. Nếu đã là admin → chuyển về dashboard.
        public IActionResult Login()
        {
            if (IsAdmin())
            {
                return RedirectToAction(nameof(Index));
            }
            
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(string email, string password)
        {
            //Tìm user theo email
            if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password))
            {
                ViewBag.ErrorMessage = "Vui lòng điền đầy đủ thông tin";
                return View();
            }

            var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == email);
            //Kiểm tra mk   
            if (user != null && BCrypt.Net.BCrypt.Verify(password, user.PasswordHash))
            {
                //Kiểm tra quyền: role admin
                if (user.Role != "admin")
                {
                    ViewBag.ErrorMessage = "Bạn không có quyền truy cập trang quản trị";
                    return View();
                }
                
                HttpContext.Session.SetInt32("UserId", user.Id);
                HttpContext.Session.SetString("UserName", user.FullName);
                HttpContext.Session.SetString("UserRole", user.Role);

                return RedirectToAction(nameof(Index));
            }
            
            ViewBag.ErrorMessage = "Thông tin đăng nhập không chính xác";
            return View();
        }

        // Dashboard -Tổng quan
        public async Task<IActionResult> Index()
        {
            if (!IsAdmin())
            {
                return RedirectToAdminLogin();
            }

            //Thống kê: Phòng, Ng dùng, Lượt thuê
            ViewBag.RoomCount = await _context.Rooms.CountAsync();
            ViewBag.UserCount = await _context.Users.CountAsync();
            ViewBag.RentalCount = await _context.Rentals.CountAsync();
            ViewBag.PendingRoomCount = 0;
            //Load 5 phòng mới ngất kèm thông tin chủ phòng & danh mục
            var latestRooms = await _context.Rooms
                .Include(r => r.Owner)
                .Include(r => r.Category)
                .OrderByDescending(r => r.Id)
                .Take(5)
                .ToListAsync();

            return View(latestRooms);
        }

        //Qly phòng trọ
        public async Task<IActionResult> Rooms(string searchString, int? categoryId, string sortOrder, string status)
        {
            if (!IsAdmin())
            {
                return RedirectToAdminLogin();
            }

            ViewBag.TitleSortParam = string.IsNullOrEmpty(sortOrder) ? "title_desc" : "";
            ViewBag.PriceSortParam = sortOrder == "price" ? "price_desc" : "price";
            ViewBag.DateSortParam = sortOrder == "date" ? "date_desc" : "date";

            var roomsQuery = _context.Rooms
                .Include(r => r.Owner)
                .Include(r => r.Category)
                .AsQueryable();
            //Tìm kiếm theo tên, địa chỉ, chủ phòng
            if (!string.IsNullOrEmpty(searchString))
            {
                roomsQuery = roomsQuery.Where(r => 
                    r.Title.Contains(searchString) || 
                    r.Address.Contains(searchString) ||
                    r.Owner.FullName.Contains(searchString));
            }
            //Lọc theo category, status
            if (categoryId.HasValue)
            {
                roomsQuery = roomsQuery.Where(r => r.idCategory == categoryId.Value);
            }

            if (!string.IsNullOrEmpty(status))
            {
                bool isAvailable = status == "available";
                roomsQuery = roomsQuery.Where(r => r.IsAvailable == isAvailable);
            }

            /*if (!string.IsNullOrEmpty(approvalStatus))
            {
                roomsQuery = roomsQuery.Where(r => r.ApprovalStatus == approvalStatus);
            }*/

            // Apply sorting Sắp xếp theo tiêu đề, giá, ngày tạo
            switch (sortOrder)
            {
                case "title_desc":
                    roomsQuery = roomsQuery.OrderByDescending(r => r.Title);
                    break;
                case "price":
                    roomsQuery = roomsQuery.OrderBy(r => r.Price);
                    break;
                case "price_desc":
                    roomsQuery = roomsQuery.OrderByDescending(r => r.Price);
                    break;
                case "date":
                    roomsQuery = roomsQuery.OrderBy(r => r.Id);
                    break;
                case "date_desc":
                    roomsQuery = roomsQuery.OrderByDescending(r => r.Id);
                    break;
                default:
                    roomsQuery = roomsQuery.OrderBy(r => r.Title);
                    break;
            }

            ViewBag.Categories = await _context.Category.ToListAsync();
            var rooms = await roomsQuery.ToListAsync();
            return View(rooms);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        //Bật/tắt trạng thái còn trống của phòng
        public async Task<IActionResult> ToggleRoomStatus(int id)
        {
            if (!IsAdmin())
            {
                return RedirectToAdminLogin();
            }

            var room = await _context.Rooms.FindAsync(id);
            if (room == null)
            {
                return NotFound();
            }

            room.IsAvailable = !room.IsAvailable;
            await _context.SaveChangesAsync();

            TempData["Success"] = $"Đã {(room.IsAvailable ? "kích hoạt" : "vô hiệu hóa")} phòng thành công.";
            return RedirectToAction(nameof(Rooms));
        }

        // Delete room - nếu không có lịch sử thuê thì xóa đc, nếu có không cho phép xóa
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteRoom(int id)
        {
            if (!IsAdmin())
            {
                return RedirectToAdminLogin();
            }

            var room = await _context.Rooms.FindAsync(id);
            if (room == null)
            {
                return NotFound();
            }

            // Check if room has any rentals
            var hasRentals = await _context.Rentals.AnyAsync(r => r.RoomId == id);
            if (hasRentals)
            {
                TempData["Error"] = "Không thể xóa phòng đã có lịch sử đặt phòng.";
                return RedirectToAction(nameof(Rooms));
            }

            _context.Rooms.Remove(room);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Xóa phòng thành công.";
            return RedirectToAction(nameof(Rooms));
        }

        // Manage users - Quản lý ng dùng: Lọc, Xem chi tiết: phòng họ đăng,thuê
        public async Task<IActionResult> Users(string searchString, string role)
        {
            if (!IsAdmin())
            {
                return RedirectToAdminLogin();
            }

            var usersQuery = _context.Users.AsQueryable();

            // Apply search filter
            if (!string.IsNullOrEmpty(searchString))
            {
                usersQuery = usersQuery.Where(u => 
                    u.FullName.Contains(searchString) || 
                    u.Email.Contains(searchString) ||
                    u.PhoneNumber.Contains(searchString));
            }

            // Apply role filter
            if (!string.IsNullOrEmpty(role))
            {
                usersQuery = usersQuery.Where(u => u.Role == role);
            }

            var users = await usersQuery.OrderBy(u => u.FullName).ToListAsync();
            return View(users);
        }

        // View room details
        public async Task<IActionResult> RoomDetails(int? id)
        {
            if (!IsAdmin())
            {
                return RedirectToAdminLogin();
            }

            if (id == null)
            {
                return NotFound();
            }

            var room = await _context.Rooms
                .Include(r => r.Owner)
                .Include(r => r.Category)
                .Include(r => r.Comments)
                    .ThenInclude(c => c.User)
                .FirstOrDefaultAsync(m => m.Id == id);

            if (room == null)
            {
                return NotFound();
            }

            return View(room);
        }

        // Manage rentals- Qly đơn đặt phòng: Lọc, cập nhật trạng thái đơn thuê 
        public IActionResult Rentals(string searchString, string status)
        {
            if (!IsAdmin())
            {
                return RedirectToAdminLogin();
            }

            var rentals = _context.Rentals
                .Include(r => r.Room)
                    .ThenInclude(r => r.Owner)
                .Include(r => r.User)
                .OrderByDescending(r => r.CreatedAt)
                .AsQueryable();

            // Filter by search string
            if (!string.IsNullOrEmpty(searchString))
            {
                rentals = rentals.Where(r => 
                    (r.Room != null && r.Room.Title.Contains(searchString)) ||
                    (r.User != null && r.User.FullName.Contains(searchString)) ||
                    (r.User != null && r.User.Email.Contains(searchString))
                );
            }

            // Filter by status
            if (!string.IsNullOrEmpty(status))
            {
                rentals = rentals.Where(r => r.Status == status);
            }

            return View(rentals.ToList());
        }

        // Update rental status
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateRentalStatus(int id, string status)
        {
            if (!IsAdmin())
            {
                return RedirectToAdminLogin();
            }

            var rental = await _context.Rentals.FindAsync(id);
            if (rental == null)
            {
                return NotFound();
            }

            rental.Status = status;
            rental.UpdatedAt = DateTime.Now;
            await _context.SaveChangesAsync();

            TempData["Success"] = "Cập nhật trạng thái đặt phòng thành công.";
            return RedirectToAction(nameof(Rentals));
        }

        // User details
        public async Task<IActionResult> UserDetails(int? id)
        {
            if (!IsAdmin())
            {
                return RedirectToAdminLogin();
            }

            if (id == null)
            {
                return NotFound();
            }

            var user = await _context.Users
                .Include(u => u.OwnedRooms)
                .Include(u => u.Rentals)
                    .ThenInclude(r => r.Room)
                .FirstOrDefaultAsync(u => u.Id == id);

            if (user == null)
            {
                return NotFound();
            }

            return View(user);
        }

        
    }
} 