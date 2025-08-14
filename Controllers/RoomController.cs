using BTL_RENTING.Data;
using BTL_RENTING.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Http;
using System;
using System.IO;

//Đây là controller dùng để quản lý các bài đăng phòng trọ
//gồm các chức năng xem danh sách, lọc phòng, đăng phòng, chỉnh sửa phòng, và quản lý các phòng của người dùng
namespace BTL_RENTING.Controllers
{
    public class RoomController : Controller
    {
        //Lớp dùng để thao tác với database thông qua Entity Framework
        //dùng Dependency Injection để lấy dl từ các bảng 
        private readonly ApplicationDbContext _context;

        public RoomController(ApplicationDbContext context)
        {
            //Sử dụng _context để lấy dữ liệu từ bảng
            _context = context;
        }
        
        //Tạo action mới 
        public async Task<IActionResult> AllRooms()
        {
            var rooms = await _context.Rooms
                .Include(r => r.Category)
                .Include(r => r.Owner)
                .ToListAsync();

            // Giải mã VerifyKey
            foreach (var room in rooms)
            {
                room.VerifyKey = EncryptionHelper.Decrypt(room.VerifyKey);
            }

            return View(rooms);
        }


        // GET: Room - Danh sách phòng
        public async Task<IActionResult> Index(string location, int? priceRange, int? categoryId)
        {
            //Chỉ lấy các phòng đang ở trạng thái mở
            var roomsQuery = _context.Rooms
                .Where(r => r.IsAvailable)
                .Include(r => r.Category)
                .Include(r => r.Owner)
                .AsQueryable();

            // Filter by location - hiển thị với bộ lọc địa điểm
            if (!string.IsNullOrEmpty(location))
            {
                roomsQuery = roomsQuery.Where(r => r.Address.Contains(location));
            }

            // Filter by price range - lọc giá
            if (priceRange.HasValue)
            {
                switch (priceRange.Value)
                {
                    case 1: // < 1 million
                        roomsQuery = roomsQuery.Where(r => r.Price < 1000000);
                        break;
                    case 2: // 1-2 million
                        roomsQuery = roomsQuery.Where(r => r.Price >= 1000000 && r.Price < 2000000);
                        break;
                    case 3: // 2-3 million
                        roomsQuery = roomsQuery.Where(r => r.Price >= 2000000 && r.Price < 3000000);
                        break;
                    case 4: // 3-5 million
                        roomsQuery = roomsQuery.Where(r => r.Price >= 3000000 && r.Price < 5000000);
                        break;
                    case 5: // > 5 million
                        roomsQuery = roomsQuery.Where(r => r.Price >= 5000000);
                        break;
                }
            }

            // Filter by category - lọc loại phòng
            if (categoryId.HasValue)
            {
                roomsQuery = roomsQuery.Where(r => r.idCategory == categoryId.Value);
            }

            var rooms = await roomsQuery.OrderByDescending(r => r.Id).ToListAsync();
            // Giải mã VerifyKey
            foreach (var room in rooms)
            {
                room.VerifyKey = EncryptionHelper.Decrypt(room.VerifyKey);
            }
            // Get categories for filter dropdown
            ViewBag.Categories = await _context.Category.ToListAsync();

            return View(rooms);
        }

        // GET: Room/Details/5 -Chi tiết phòng theo id
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }
            //kèm theo loại phòng - chủ phòng - mục bình luận
            var room = await _context.Rooms
                .Include(r => r.Category)
                .Include(r => r.Owner)
                .Include(r => r.Comments)
                    .ThenInclude(c => c.User)
                .FirstOrDefaultAsync(m => m.Id == id);

            if (room == null)
            {
                return NotFound();
            }
             room.VerifyKey = EncryptionHelper.Decrypt(room.VerifyKey);


            return View(room);
        }

        // GET: Room/Create --Đăng tin phòng
        public async Task<IActionResult> Create()
        {
            //Truyền danh sách loại phòng để chọn
            ViewBag.Categories = new SelectList(await _context.Category.ToListAsync(), "Id", "NameCategory");
            //View đăng tin
            return View();
        }

        // POST: Room/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Room room, IFormFile RoomImage)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    //nhận thông tin phòng và ảnh từ form
                    int userId = HttpContext.Session.GetInt32("UserId") ?? 1;
                    room.OwnerId = userId;//Lấy từ Session
                    room.IsAvailable = true;


                    // Mã hóa VerifyKey
                    room.VerifyKey = EncryptionHelper.Encrypt(room.VerifyKey);


                    if (RoomImage != null && RoomImage.Length > 0)
                    {
                        //Lưu ảnh: Đổi tên file bằng Guid để tránh trùng
                        string fileName = Guid.NewGuid().ToString() + Path.GetExtension(RoomImage.FileName);
                        //Lưu vào thư mục wwwroot/images
                        string uploadPath = Path.Combine("wwwroot", "images", fileName);
                        
                        Directory.CreateDirectory(Path.GetDirectoryName(uploadPath));
                        using (var fileStream = new FileStream(uploadPath, FileMode.Create))
                        {
                            await RoomImage.CopyToAsync(fileStream);
                        }
                        room.ImageUrl = fileName;
                    }

                    _context.Add(room);
                    await _context.SaveChangesAsync();
                    
                    TempData["Success"] = "Đăng tin phòng trọ thành công! Tin của bạn đang chờ được phê duyệt.";
                    return RedirectToAction("MyRooms"); // Redirect to user's room listings
                }
                catch (Exception ex)
                {
                    TempData["Error"] = "Lỗi khi đăng tin: " + ex.Message;
                    ModelState.AddModelError("", "Có lỗi xảy ra khi lưu dữ liệu. Vui lòng thử lại.");
                }
            }

            ViewBag.Categories = new SelectList(await _context.Category.ToListAsync(), "Id", "NameCategory", room.idCategory);
            return View(room);
        }

        // GET: Room/Edit/5 -chỉnh sửa phòng
        public async Task<IActionResult> Edit(int? id)
        {
            //Lấy phòng cần sửa dựa vào id
            if (id == null)
            {
                return NotFound();
            }

            var room = await _context.Rooms.FindAsync(id);
            if (room == null)
            {
                return NotFound();
            }
            // Giải mã để hiện ra cho người dùng thấy
            room.VerifyKey = EncryptionHelper.Decrypt(room.VerifyKey);

            //Loag danh sách danh mục cho dropdown
            ViewBag.Categories = new SelectList(await _context.Category.ToListAsync(), "Id", "NameCategory", room.idCategory);
            return View(room);
        }

        // POST: Room/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Room room, IFormFile RoomImage)
        {
            //Kiểm tra id hợp lệ
            if (id != room.Id)
            {
                return NotFound();
            }

            var existingRoom = await _context.Rooms.AsNoTracking().FirstOrDefaultAsync(r => r.Id == id);
            if (existingRoom == null)
            {
                return NotFound();
            }


            if (ModelState.IsValid)
            {
                try
                {
                    //Giữ nguyên ownerId
                    room.OwnerId = existingRoom.OwnerId;
                    
                    // Mã hóa lại VerifyKey nếu có sửa
                    room.VerifyKey = EncryptionHelper.Encrypt(room.VerifyKey);

                    // Handle image upload
                    if (RoomImage != null && RoomImage.Length > 0)
                    {
                        // Generate unique filename
                        string fileName = Guid.NewGuid().ToString() + Path.GetExtension(RoomImage.FileName);
                        string uploadPath = Path.Combine("wwwroot", "images", fileName);
                        
                        // Ensure directory exists
                        Directory.CreateDirectory(Path.GetDirectoryName(uploadPath));
                        
                        // Save file to disk - như phần create
                        using (var fileStream = new FileStream(uploadPath, FileMode.Create))
                        {
                            await RoomImage.CopyToAsync(fileStream);
                        }
                        
                        // Delete old image if it exists - Xóa ảnh cũ nếu có 
                        if (!string.IsNullOrEmpty(existingRoom.ImageUrl))
                        {
                            string oldImagePath = Path.Combine("wwwroot", "images", existingRoom.ImageUrl);
                            if (System.IO.File.Exists(oldImagePath))
                            {
                                try { System.IO.File.Delete(oldImagePath); } catch { /* Ignore errors */ }
                            }
                        }
                        
                        // Save filename to database
                        room.ImageUrl = fileName;
                    }
                    else
                    {
                        // -> ko có ảnh mới thì giữ ảnh cũ Keep existing image if no new one was uploaded
                        room.ImageUrl = existingRoom.ImageUrl;
                    }
                    
                    _context.Update(room);
                    await _context.SaveChangesAsync();
                    
                    TempData["Success"] = "Cập nhật thông tin phòng trọ thành công!";
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!RoomExists(room.Id))
                    {
                        return NotFound();
                    }
                    else
                    {
                        throw;
                    }
                }
                catch (Exception ex)
                {
                    TempData["Error"] = "Lỗi khi cập nhật: " + ex.Message;
                    ModelState.AddModelError("", "Có lỗi xảy ra khi lưu dữ liệu. Vui lòng thử lại.");
                    ViewBag.Categories = new SelectList(await _context.Category.ToListAsync(), "Id", "NameCategory", room.idCategory);
                    return View(room);
                }
                
                return RedirectToAction(nameof(Details), new { id = room.Id });
            }

            ViewBag.Categories = new SelectList(await _context.Category.ToListAsync(), "Id", "NameCategory", room.idCategory);
            return View(room);//về chi tiết phòng
        }

        //Kiểm tra phòng tồn tại
        private bool RoomExists(int id)
        {
            return _context.Rooms.Any(e => e.Id == id);
        }

        // GET: Room/MyRooms - Quản lý phòng của chủ trọ
        public async Task<IActionResult> MyRooms()
        {
            //Lấy danh sách các phòng ng dùng hiện tại đăng (theo Session UserId)
            int? userId = HttpContext.Session.GetInt32("UserId");
            //Nếu chưa đăng nhập chuyển hướng về Account/Login
            if (userId == null)
            {
                return RedirectToAction("Login", "Account");
            }

            var userRooms = await _context.Rooms
                .Include(r => r.Category)
                .Where(r => r.OwnerId == userId)
                .OrderByDescending(r => r.Id)
                .ToListAsync();

            return View(userRooms);
        }

        [HttpPost]
        public JsonResult CheckVerifyKey(string verifyKey)
        {
            // Kiểm tra VerifyKey: bắt đầu bằng số và dài 10 ký tự
            bool isValid = false;

            if (!string.IsNullOrEmpty(verifyKey))
            {
                isValid = verifyKey.Length == 10 && char.IsDigit(verifyKey[0]);
            }

            return Json(new { isValid });
        }

    }
} 