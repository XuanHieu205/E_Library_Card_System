using E_Library_Card.Data;
using E_Library_Card.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OfficeOpenXml; // Thư viện Excel
using System.IO.Compression; // Thư viện nén Zip
using System.Security.Cryptography;
using System.Text;
using E_Library_Card.Helpers; // [MỚI THÊM] Gọi hộp đồ nghề chứa hàm tạo mã Base32

namespace E_Library_Card.Controllers
{
    [Authorize(Roles = "Admin")] // Chỉ Admin mới vào được
    public class AdminController : Controller
    {
        private readonly ThuVienContext _context;
        private readonly IWebHostEnvironment _environment;

        public AdminController(ThuVienContext context, IWebHostEnvironment environment)
        {
            _context = context;
            _environment = environment;
        }

        // 1. Hiển thị danh sách sinh viên
        // GET: Admin/Index
        public IActionResult Index(string tuKhoa, string lop, string khoa)
        {
            // 1. Tạo câu truy vấn cơ bản (Lấy tất cả trừ Admin)
            var query = _context.SinhViens.Where(s => s.VaiTro != "Admin");

            // 2. Lọc theo Từ khóa (Tìm trong Mã SV hoặc Họ Tên)
            if (!string.IsNullOrEmpty(tuKhoa))
            {
                query = query.Where(s => s.MaSV.Contains(tuKhoa) || s.HoTen.Contains(tuKhoa));
            }

            // 3. Lọc theo Lớp (Nếu có chọn lớp)
            if (!string.IsNullOrEmpty(lop))
            {
                query = query.Where(s => s.Lop == lop);
            }

            // 4. Lọc theo Khoa (Nếu có chọn khoa)
            if (!string.IsNullOrEmpty(khoa))
            {
                query = query.Where(s => s.Khoa == khoa);
            }

            // 5. Chuẩn bị dữ liệu cho Dropdown (để người dùng chọn Lớp/Khoa có sẵn)
            ViewBag.DsLop = _context.SinhViens
                                     .Where(s => s.VaiTro != "Admin" && s.Lop != null)
                                     .Select(s => s.Lop)
                                     .Distinct()
                                     .OrderBy(l => l)
                                     .ToList();

            ViewBag.DsKhoa = _context.SinhViens
                                      .Where(s => s.VaiTro != "Admin" && s.Khoa != null)
                                      .Select(s => s.Khoa)
                                      .Distinct()
                                      .OrderBy(k => k)
                                      .ToList();

            // 6. Lưu lại giá trị đang tìm để hiển thị lại trên form (UX)
            ViewBag.CurrentTuKhoa = tuKhoa;
            ViewBag.CurrentLop = lop;
            ViewBag.CurrentKhoa = khoa;

            // 7. Trả về danh sách đã lọc
            return View(query.ToList());
        }

        // 2. Chức năng nhập từ Excel
        [HttpPost]
        public async Task<IActionResult> ImportExcel(IFormFile fileExcel)
        {
            if (fileExcel == null || fileExcel.Length <= 0)
            {
                TempData["Error"] = "Chưa chọn file Excel!";
                return RedirectToAction("Index");
            }

            int count = 0;
            int errorCount = 0;

            using (var stream = new MemoryStream())
            {
                await fileExcel.CopyToAsync(stream);
                using (var package = new ExcelPackage(stream))
                {
                    if (package.Workbook.Worksheets.Count == 0)
                    {
                        TempData["Error"] = "File Excel lỗi: Không có sheet dữ liệu!";
                        return RedirectToAction("Index");
                    }

                    var sheet = package.Workbook.Worksheets[0];

                    if (sheet.Dimension == null)
                    {
                        TempData["Error"] = "File Excel lỗi: Sheet rỗng!";
                        return RedirectToAction("Index");
                    }

                    int rows = sheet.Dimension.Rows;

                    // Bắt đầu đọc từ dòng 2
                    for (int i = 2; i <= rows; i++)
                    {
                        // Cột 2: Mã SV
                        var maSV = sheet.Cells[i, 2].Value?.ToString()?.Trim();
                        // Cột 3: Họ Tên
                        var hoTen = sheet.Cells[i, 3].Value?.ToString()?.Trim();
                        // Cột 4: Lớp
                        var lop = sheet.Cells[i, 4].Value?.ToString()?.Trim() ?? "Chưa cập nhật";
                        // Cột 5: Khoa
                        var khoa = sheet.Cells[i, 5].Value?.ToString()?.Trim() ?? "Chưa cập nhật";
                        // Cột 6: Email
                        var email = sheet.Cells[i, 6].Value?.ToString()?.Trim() ?? "Chưa cập nhật";

                        if (string.IsNullOrEmpty(maSV) || string.IsNullOrEmpty(hoTen)) continue;

                        if (!_context.SinhViens.Any(s => s.MaSV == maSV))
                        {
                            var sv = new SinhVien
                            {
                                MaSV = maSV,
                                HoTen = hoTen,
                                Lop = lop,
                                Khoa = khoa,
                                Email = email,
                                VaiTro = "SinhVien",
                                MatKhau = HashPassword("123456"),
                                AvatarUrl = null,

                                // [MỚI THÊM] Tự động cấp cho sinh viên một mã khóa bảo mật Base32 ngay khi tạo tài khoản
                                SecretKey = SecurityHelper.GenerateBase32Secret(16)
                            };
                            _context.SinhViens.Add(sv);
                            count++;
                        }
                        else
                        {
                            errorCount++;
                        }
                    }
                    await _context.SaveChangesAsync();
                }
            }

            TempData["Success"] = $"Đã thêm {count} sinh viên (Bỏ qua {errorCount} trùng).";
            return RedirectToAction("Index");
        }

        // --- CHỨC NĂNG XUẤT RA EXCEL (EXPORT) ---
        public IActionResult ExportExcel()
        {
            var listSV = _context.SinhViens
                .Where(s => s.VaiTro != "Admin")
                .OrderBy(s => s.Lop)
                .ThenBy(s => s.HoTen)
                .ToList();

            var stream = new MemoryStream();
            using (var package = new ExcelPackage(stream))
            {
                var sheet = package.Workbook.Worksheets.Add("DanhSachSinhVien");

                string[] headers = { "STT", "Mã Sinh Viên", "Họ và Tên", "Lớp", "Khoa", "Email" };

                for (int i = 0; i < headers.Length; i++)
                {
                    sheet.Cells[1, i + 1].Value = headers[i];
                }

                // Trang trí tiêu đề
                using (var range = sheet.Cells[1, 1, 1, headers.Length])
                {
                    range.Style.Font.Bold = true;
                    range.Style.Fill.PatternType = OfficeOpenXml.Style.ExcelFillStyle.Solid;
                    range.Style.Fill.BackgroundColor.SetColor(System.Drawing.Color.LightBlue);
                    range.Style.HorizontalAlignment = OfficeOpenXml.Style.ExcelHorizontalAlignment.Center;
                }

                // Đổ dữ liệu
                int rowIndex = 2;
                int stt = 1;

                foreach (var sv in listSV)
                {
                    sheet.Cells[rowIndex, 1].Value = stt;
                    sheet.Cells[rowIndex, 2].Value = sv.MaSV;
                    sheet.Cells[rowIndex, 3].Value = sv.HoTen;
                    sheet.Cells[rowIndex, 4].Value = sv.Lop;
                    sheet.Cells[rowIndex, 5].Value = sv.Khoa;
                    sheet.Cells[rowIndex, 6].Value = sv.Email;

                    rowIndex++;
                    stt++;
                }

                sheet.Cells.AutoFitColumns();
                package.Save();
            }

            stream.Position = 0;
            string fileName = $"DanhSachSV_Full_{DateTime.Now:ddMMyyyy_HHmm}.xlsx";
            return File(stream, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileName);
        }

        // 3. Chức năng Upload ảnh hàng loạt (Zip)
        [HttpPost]
        public async Task<IActionResult> ImportPhotos(IFormFile fileZip)
        {
            if (fileZip == null) { TempData["Error"] = "Chưa chọn file Zip!"; return RedirectToAction("Index"); }

            string folderPath = Path.Combine(_environment.WebRootPath, "images");
            if (!Directory.Exists(folderPath)) Directory.CreateDirectory(folderPath);

            int count = 0;
            using (var stream = fileZip.OpenReadStream())
            using (var archive = new ZipArchive(stream))
            {
                foreach (var entry in archive.Entries)
                {
                    if (string.IsNullOrEmpty(entry.Name)) continue;

                    string maSV = Path.GetFileNameWithoutExtension(entry.Name); // Lấy tên file làm Mã SV
                    string ext = Path.GetExtension(entry.Name).ToLower();

                    var sv = _context.SinhViens.FirstOrDefault(s => s.MaSV == maSV);
                    if (sv != null && (ext == ".jpg" || ext == ".png" || ext == ".jpeg"))
                    {
                        string newFileName = Guid.NewGuid() + ext; // Đổi tên file ngẫu nhiên tránh trùng
                        string path = Path.Combine(folderPath, newFileName);
                        entry.ExtractToFile(path, true);

                        sv.AvatarUrl = "/images/" + newFileName;
                        count++;
                    }
                }
                await _context.SaveChangesAsync();
            }
            TempData["Success"] = $"Đã cập nhật ảnh cho {count} sinh viên!";
            return RedirectToAction("Index");
        }

        // --- CHỨC NĂNG SỬA THỦ CÔNG (EDIT) ---

        // 1. Hiện form sửa (GET)
        [HttpGet]
        public IActionResult Edit(string id)
        {
            if (string.IsNullOrEmpty(id)) return RedirectToAction("Index");

            var sv = _context.SinhViens.Find(id);
            if (sv == null)
            {
                TempData["Error"] = "Không tìm thấy sinh viên!";
                return RedirectToAction("Index");
            }

            return View(sv);
        }

        // 2. Xử lý lưu dữ liệu (POST)
        [HttpPost]
        public async Task<IActionResult> Edit(string MaSV, string HoTen, string Lop, string Khoa, string Email, IFormFile? AnhDaiDien)
        {
            var sv = _context.SinhViens.Find(MaSV);
            if (sv == null)
            {
                TempData["Error"] = "Sinh viên không tồn tại!";
                return RedirectToAction("Index");
            }

            // Cập nhật thông tin
            sv.HoTen = HoTen;
            sv.Lop = Lop;
            sv.Khoa = Khoa;
            sv.Email = Email;

            // Xử lý upload ảnh đại diện (Nếu có chọn ảnh mới)
            if (AnhDaiDien != null && AnhDaiDien.Length > 0)
            {
                string folderPath = Path.Combine(_environment.WebRootPath, "images");
                if (!Directory.Exists(folderPath)) Directory.CreateDirectory(folderPath);

                string extension = Path.GetExtension(AnhDaiDien.FileName);
                string newFileName = Guid.NewGuid().ToString() + extension;
                string filePath = Path.Combine(folderPath, newFileName);

                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await AnhDaiDien.CopyToAsync(stream);
                }

                sv.AvatarUrl = "/images/" + newFileName;
            }

            _context.SaveChanges();
            TempData["Success"] = $"Đã cập nhật thông tin cho {sv.HoTen}!";
            return RedirectToAction("Index");
        }

        //Hàm reset password
        [HttpPost]
        public IActionResult ResetPassword(string id)
        {
            var sv = _context.SinhViens.Find(id);
            if (sv == null)
            {
                TempData["Error"] = "Không tìm thấy sinh viên!";
                return RedirectToAction("Index");
            }

            // Reset về 123456
            sv.MatKhau = HashPassword("123456");
            _context.SaveChanges();

            TempData["Success"] = $"Đã reset mật khẩu của {sv.HoTen} về 123456!";
            return RedirectToAction("Index");
        }

        // Hàm mã hóa
        private string HashPassword(string pass)
        {
            using (SHA256 sha = SHA256.Create())
            {
                var bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(pass));
                return string.Concat(bytes.Select(b => b.ToString("x2")));
            }
        }
    }
}