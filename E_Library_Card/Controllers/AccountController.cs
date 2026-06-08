using E_Library_Card.Data;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;

namespace E_Library_Card.Controllers
{
    public class AccountController : Controller
    {
        private readonly ThuVienContext _context;

        public AccountController(ThuVienContext context)
        {
            _context = context;
        }

        // ==========================================
        // 1. ĐĂNG NHẬP (LOGIN)
        // ==========================================

        [HttpGet]
        public IActionResult Login()
        {
            // Nếu đã đăng nhập thì điều hướng luôn
            if (User.Identity?.IsAuthenticated == true)
            {
                if (User.IsInRole("Admin")) return RedirectToAction("Index", "Admin");
                return RedirectToAction("MyCard", "Card");
            }
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Login(string maSV, string matKhau)
        {
            string passHash = HashPassword(matKhau);

            // Tìm sinh viên và kiểm tra mật khẩu
            var sv = _context.SinhViens.FirstOrDefault(s => s.MaSV == maSV && s.MatKhau == passHash);

            // Kiểm tra Null để tránh lỗi sập web
            if (sv != null)
            {
                // Xử lý dữ liệu an toàn (tránh null)
                string vaiTro = !string.IsNullOrEmpty(sv.VaiTro) ? sv.VaiTro : "SinhVien";
                string hoTen = !string.IsNullOrEmpty(sv.HoTen) ? sv.HoTen : "Sinh Viên";

                // Tạo Claims
                var claims = new List<Claim>
                {
                    new Claim(ClaimTypes.Name, hoTen),
                    new Claim("MaSV", sv.MaSV),
                    new Claim(ClaimTypes.Role, vaiTro)
                };

                var claimsIdentity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
                await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(claimsIdentity));

                // ---------------------------------------------------------
                // [TRẠM KIỂM SOÁT] CHẶN MẬT KHẨU MẶC ĐỊNH (123456)
                // ---------------------------------------------------------
                string defaultPassHash = HashPassword("123456");

                if (sv.MatKhau == defaultPassHash && sv.VaiTro != "Admin")
                {
                    TempData["Warning"] = "Đây là lần đăng nhập đầu tiên (hoặc mật khẩu vừa được reset). Bạn vui lòng đổi mật khẩu để bảo mật!";
                    return RedirectToAction("ChangePassword", "Account");
                }
                // ---------------------------------------------------------

                // Phân quyền điều hướng
                if (sv.VaiTro == "Admin")
                {
                    return RedirectToAction("Index", "Admin");
                }
                else
                {
                    return RedirectToAction("MyCard", "Card");
                }
            }

            ViewBag.Error = "Sai Mã Sinh Viên hoặc Mật khẩu!";
            return View();
        }

        // ==========================================
        // 2. ĐĂNG XUẤT (LOGOUT)
        // ==========================================
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction("Login");
        }

        // ==========================================
        // 3. ĐỔI MẬT KHẨU (CHANGE PASSWORD)
        // ==========================================

        // [QUAN TRỌNG] Phải có hàm GET này để hiện giao diện
        [HttpGet]
        [Authorize]
        public IActionResult ChangePassword()
        {
            return View();
        }

        [HttpPost]
        [Authorize]
        public async Task<IActionResult> ChangePassword(string matKhauCu, string matKhauMoi, string xacNhanMatKhau)
        {
            // 1. Kiểm tra xác nhận mật khẩu
            if (matKhauMoi != xacNhanMatKhau)
            {
                ViewBag.Error = "Mật khẩu xác nhận không khớp!";
                return View();
            }

            // 2. Cấm đặt lại 123456
            if (matKhauMoi == "123456")
            {
                ViewBag.Error = "Không được sử dụng mật khẩu mặc định (123456)! Hãy chọn mật khẩu an toàn hơn.";
                return View();
            }

            // 3. Kiểm tra độ dài
            if (matKhauMoi.Length < 6)
            {
                ViewBag.Error = "Mật khẩu mới phải có ít nhất 6 ký tự!";
                return View();
            }

            var maSV = User.FindFirst("MaSV")?.Value;
            var sv = _context.SinhViens.FirstOrDefault(s => s.MaSV == maSV);

            if (sv == null) return RedirectToAction("Login");

            // 4. Kiểm tra mật khẩu cũ
            string hashMatKhauCu = HashPassword(matKhauCu);
            if (sv.MatKhau != hashMatKhauCu)
            {
                ViewBag.Error = "Mật khẩu cũ không chính xác!";
                return View();
            }

            // 5. Cập nhật vào DB
            sv.MatKhau = HashPassword(matKhauMoi);
            _context.Update(sv);
            await _context.SaveChangesAsync();

            // 6. Đăng xuất để bắt đăng nhập lại
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);

            TempData["Success"] = "Đổi mật khẩu thành công! Vui lòng đăng nhập lại với mật khẩu mới.";
            return RedirectToAction("Login");
        }

        // ==========================================
        // 4. QUÊN MẬT KHẨU (FORGOT PASSWORD)
        // ==========================================
        [HttpGet]
        public IActionResult ForgotPassword()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> ForgotPassword(string maSV, string email, string matKhauMoi)
        {
            var sv = _context.SinhViens.FirstOrDefault(s => s.MaSV == maSV && s.Email == email);

            if (sv == null)
            {
                ViewBag.Error = "Thông tin không chính xác hoặc sinh viên chưa đăng ký Email.";
                return View();
            }

            // Đổi mật khẩu
            sv.MatKhau = HashPassword(matKhauMoi);
            _context.Update(sv);
            await _context.SaveChangesAsync();

            ViewBag.Success = "Lấy lại mật khẩu thành công! Hãy đăng nhập ngay.";
            return View();
        }

        // ==========================================
        // 5. HÀM MÃ HÓA (HELPER)
        // ==========================================
        private string HashPassword(string password)
        {
            if (string.IsNullOrEmpty(password)) return "";
            using (SHA256 sha256 = SHA256.Create())
            {
                byte[] bytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(password));
                StringBuilder builder = new StringBuilder();
                for (int i = 0; i < bytes.Length; i++)
                {
                    builder.Append(bytes[i].ToString("x2"));
                }
                return builder.ToString();
            }
        }
    }
}