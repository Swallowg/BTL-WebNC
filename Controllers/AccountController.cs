using BTL_RENTING.Data;
using BTL_RENTING.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;
using System.Text;

namespace BTL_RENTING.Controllers
{
    public class AccountController : Controller
    {
        private readonly ApplicationDbContext _context;

        public AccountController(ApplicationDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        //hiển thị trang đăng ký
        public IActionResult Register()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(string email, string fullName, string password, string address, string phoneNumber, string cccd, string role)
        {
            //kiểm tra thông tin đầu vào
            if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password) || string.IsNullOrEmpty(fullName))
            {
                ViewBag.ErrorMessage = "Vui lòng điền đầy đủ thông tin";
                return View();
            }

            //kiểm tra email đã tổn tại trong DB chưa
            if (await _context.Users.AnyAsync(u => u.Email == email))
            {
                ViewBag.ErrorMessage = "Email đã được sử dụng.";
                return View();
            }
            //Băm mật khẩu để bảo mật
            string passwordHash = BCrypt.Net.BCrypt.HashPassword(password);

            //Tạo User mới và lưu vào database
            string validRole = role;
            if (string.IsNullOrEmpty(validRole) || (validRole != "admin" && validRole != "user"))
            {
                validRole = "user"; 
            }

            var user = new User
            {
                Email = email,
                FullName = fullName,
                PasswordHash = passwordHash,
                PhoneNumber = phoneNumber,
                CCCD = cccd ?? string.Empty,
                Address = address ?? "Chưa cập nhật",
                Role = validRole
            };

            //lưu thông tin vào Session để user đăng nhập luôn sau khi đăng kí thành công
            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            HttpContext.Session.SetInt32("UserId", user.Id);
            HttpContext.Session.SetString("UserName", user.FullName);
            HttpContext.Session.SetString("UserRole", user.Role);

            return RedirectToAction("Index", "Home");
        }

        [HttpGet]
        //Hiển thị trang đăng nhập
        public IActionResult Login()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(string email, string password, bool rememberMe = false)
        {
            //kiểm tra email và password
            //Đúng lưu tt vào Session -> chuyển hướng về trang củ
            //Sai báo lỗi
            if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password))
            {
                ViewBag.ErrorMessage = "Vui lòng điền đầy đủ thông tin";
                return View();
            }

            var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == email);
            
            if (user != null && BCrypt.Net.BCrypt.Verify(password, user.PasswordHash))
            {
                HttpContext.Session.SetInt32("UserId", user.Id);
                HttpContext.Session.SetString("UserName", user.FullName);
                HttpContext.Session.SetString("UserRole", user.Role);

                return RedirectToAction("Index", "Home");
            }

            ViewBag.ErrorMessage = "Email hoặc mật khẩu không đúng.";
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        //Đăng xuất -> Xóa tất cả session
        public IActionResult Logout()
        {
            HttpContext.Session.Clear();
            
            return RedirectToAction("Index", "Home");
        }

        [HttpGet]
        //Hiển thị form nhập email để đặt lại mật khẩu
        public IActionResult ForgotPassword()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ForgotPassword(string email)
        {
            if (string.IsNullOrEmpty(email))
            {
                ViewBag.ErrorMessage = "Vui lòng nhập email";
                return View();
            }

            //Tìm người dùng theo email
            var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == email);
            if (user == null)
            {
                ViewBag.SuccessMessage = "Nếu email của bạn tồn tại trong hệ thống, bạn sẽ nhận được hướng dẫn đặt lại mật khẩu.";
                return View();
            }
            //Tạo token ngẫu nhiên(chuỗi ngẫu nhiên 20 ký tự), tạo link reset có chứa email và token
            string token = GenerateResetToken();
            string resetUrl = Url.Action("ResetPassword", "Account", new { email = email, token = token }, Request.Scheme);
            //Lưu token và hạn sử dụng token vào TempData
            ViewBag.SuccessMessage = $"Link đặt lại mật khẩu đã được tạo: {resetUrl}";
            TempData["Success"] = $"Link đặt lại mật khẩu đã được tạo: {resetUrl}";
            TempData["ResetToken:" + email] = token;
            TempData["ResetTokenExpiry:" + email] = DateTime.Now.AddHours(24).ToString("o");

            return View();
        }

        [HttpGet]
        //Đặt lại mật khẩu
        public async Task<IActionResult> ResetPassword(string email, string token)
        {
            if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(token))
            {
                return RedirectToAction("Login");
            }

            string storedToken = TempData["ResetToken:" + email] as string;
            string expiryString = TempData["ResetTokenExpiry:" + email] as string;

            if (storedToken != null)
            {
                TempData.Keep("ResetToken:" + email);
                TempData.Keep("ResetTokenExpiry:" + email);
            }

            bool tokenValid = false;
            
            if (storedToken != null && storedToken == token && expiryString != null)
            {
                DateTime expiry;
                if (DateTime.TryParse(expiryString, out expiry) && expiry > DateTime.Now)
                {
                    tokenValid = true;
                }
            }

            if (!tokenValid)
            {
                TempData["Error"] = "Link đặt lại mật khẩu không hợp lệ hoặc đã hết hạn.";
                return RedirectToAction("Login");
            }

            ViewBag.Email = email;
            ViewBag.Token = token;
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResetPassword(string email, string token, string password, string confirmPassword)
        {
            //kiểm tra token
            if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(token) || string.IsNullOrEmpty(password) || string.IsNullOrEmpty(confirmPassword))
            {
                ViewBag.ErrorMessage = "Vui lòng điền đầy đủ thông tin";
                ViewBag.Email = email;
                ViewBag.Token = token;
                return View();
            }

            if (password != confirmPassword)
            {
                ViewBag.ErrorMessage = "Mật khẩu xác nhận không khớp";
                ViewBag.Email = email;
                ViewBag.Token = token;
                return View();
            }

            string storedToken = TempData["ResetToken:" + email] as string;
            string expiryString = TempData["ResetTokenExpiry:" + email] as string;
            
            bool tokenValid = false;
            
            if (storedToken != null && storedToken == token && expiryString != null)
            {
                DateTime expiry;
                if (DateTime.TryParse(expiryString, out expiry) && expiry > DateTime.Now)
                {
                    tokenValid = true;
                }
            }

            if (!tokenValid)
            {
                TempData["Error"] = "Link đặt lại mật khẩu không hợp lệ hoặc đã hết hạn.";
                return RedirectToAction("Login");
            }

            var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == email);
            if (user == null)
            {
                TempData["Error"] = "Không tìm thấy tài khoản.";
                return RedirectToAction("Login");
            }

            user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(password);
            _context.Users.Update(user);

            await _context.SaveChangesAsync();
            //Xóa token trong TempData
            TempData.Remove("ResetToken:" + email);
            TempData.Remove("ResetTokenExpiry:" + email);

            TempData["Success"] = "Mật khẩu đã được đổi thành công. Vui lòng đăng nhập lại.";
            return RedirectToAction("Login");
        }

        private string GenerateResetToken()
        {
            byte[] randomBytes = new byte[32];
            using (var rng = RandomNumberGenerator.Create())
            {
                rng.GetBytes(randomBytes);
            }
            return Convert.ToBase64String(randomBytes)
                .Replace("+", "")
                .Replace("/", "")
                .Replace("=", "")
                .Substring(0, 20);
        }

        public IActionResult AccessDenied()
        {
            return View();
        }

        [HttpGet]
        //Trang hồ sơ cá nhân
        public async Task<IActionResult> Profile()
        {
            //Lấy tt từ Session
            int? userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null)
            {
                return RedirectToAction("Login");
            }

            var user = await _context.Users.FindAsync(userId);
            if (user == null)
            {
                return NotFound();
            }
            //tải thoogn tin từ DB và truyền về View
            return View(user);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateProfile(int id, string fullName, string phoneNumber, string address, string currentPassword = "", string newPassword = "", string confirmPassword = "")
        {
            int? userId = HttpContext.Session.GetInt32("UserId");
            if (userId == null || userId != id)
            {
                return RedirectToAction("Login");
            }

            var user = await _context.Users.FindAsync(userId);
            if (user == null)
            {
                return NotFound();
            }
            //Cho cập nhật thông tin Tên, Sdt, dchi
            user.FullName = fullName;
            user.PhoneNumber = phoneNumber;
            user.Address = address;
            //Điền mk cũ +mới -> cho đổi mk
            if (!string.IsNullOrEmpty(currentPassword) && !string.IsNullOrEmpty(newPassword))
            {
                if (!BCrypt.Net.BCrypt.Verify(currentPassword, user.PasswordHash))
                {
                    TempData["Error"] = "Mật khẩu hiện tại không đúng.";
                    return View("Profile", user);
                }

                if (newPassword != confirmPassword)
                {
                    TempData["Error"] = "Mật khẩu mới và xác nhận không khớp.";
                    return View("Profile", user);
                }

                // Update password
                user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(newPassword);
                TempData["Success"] = "Cập nhật thông tin và mật khẩu thành công.";
            }
            else
            {
                TempData["Success"] = "Cập nhật thông tin thành công.";
            }

            _context.Users.Update(user);
            await _context.SaveChangesAsync();

            // Update session
            HttpContext.Session.SetString("UserName", user.FullName);

            return RedirectToAction("Profile");
        }
    }
} 