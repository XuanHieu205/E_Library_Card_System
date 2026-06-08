using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using E_Library_Card.Data;
using QRCoder;
using System;
using System.Linq;
using E_Library_Card.Services;
using E_Library_Card.Helpers;

namespace E_Library_Card.Controllers
{
    [Authorize]
    public class CardController : Controller
    {
        private readonly ThuVienContext _context;

        // Đổi từ TotpSha1Service sang Interface ITotpGenerator
        private readonly ITotpGenerator _totpService;

        // Truyền interface vào Constructor để .NET tự động Inject (bơm) dịch vụ vào
        public CardController(ThuVienContext context, ITotpGenerator totpService)
        {
            _context = context;
            _totpService = totpService; // Không dùng "new" nữa
        }

        public IActionResult MyCard()
        {
            var maSV = User.FindFirst("MaSV")?.Value;
            if (string.IsNullOrEmpty(maSV)) return RedirectToAction("Login", "Account");

            var sinhVien = _context.SinhViens.FirstOrDefault(s => s.MaSV == maSV);
            if (sinhVien == null) return NotFound();

            return View(sinhVien);
        }

        [HttpGet]
        public IActionResult GetQrImage()
        {
            var maSV = User.FindFirst("MaSV")?.Value;
            var sinhVien = _context.SinhViens.FirstOrDefault(s => s.MaSV == maSV);

            if (sinhVien == null) return BadRequest();

            if (string.IsNullOrEmpty(sinhVien.SecretKey))
            {
                sinhVien.SecretKey = SecurityHelper.GenerateBase32Secret(16);
                _context.SaveChanges();
            }

            byte[] secretKeyBytes = Base32Decode(sinhVien.SecretKey);
            long currentUnixTime = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            long timeStep = currentUnixTime / 30;

            string totpCode = _totpService.GenerateTotp(secretKeyBytes, timeStep, 6);
            string noiDungQR = $"{sinhVien.MaSV}|{totpCode}";

            using (var qrGenerator = new QRCodeGenerator())
            {
                var qrCodeData = qrGenerator.CreateQrCode(noiDungQR, QRCodeGenerator.ECCLevel.Q);
                using (var qrCode = new PngByteQRCode(qrCodeData))
                {
                    byte[] qrCodeImage = qrCode.GetGraphic(20);
                    return File(qrCodeImage, "image/png");
                }
            }
        }

        [HttpGet]
        public IActionResult SetupAuthenticator()
        {
            var maSV = User.FindFirst("MaSV")?.Value;
            var sinhVien = _context.SinhViens.FirstOrDefault(s => s.MaSV == maSV);

            if (sinhVien == null) return RedirectToAction("Login", "Account");

            // Tạo SecretKey nếu chưa có
            if (string.IsNullOrEmpty(sinhVien.SecretKey))
            {
                sinhVien.SecretKey = SecurityHelper.GenerateBase32Secret(16);
                _context.SaveChanges();
            }

            string issuer = "E-Library_Card";
            string secretKeyBase32 = sinhVien.SecretKey;

            // Render URI chuẩn cho Google Authenticator
            string qrCodeUri = string.Format(
                "otpauth://totp/{0}:{1}?secret={2}&issuer={0}&algorithm=SHA1&digits=6&period=30",
                Uri.EscapeDataString(issuer),
                Uri.EscapeDataString(sinhVien.MaSV),
                secretKeyBase32
            );

            using (var qrGenerator = new QRCodeGenerator())
            {
                var qrCodeData = qrGenerator.CreateQrCode(qrCodeUri, QRCodeGenerator.ECCLevel.Q);
                using (var qrCode = new PngByteQRCode(qrCodeData))
                {
                    byte[] qrCodeImage = qrCode.GetGraphic(20);
                    ViewBag.QrCodeImage = $"data:image/png;base64,{Convert.ToBase64String(qrCodeImage)}";
                }
            }

            ViewBag.ManualSetupKey = secretKeyBase32;

            return View(sinhVien);
        }

        [HttpPost]
        [ValidateAntiForgeryToken] // Bảo mật form, chống tấn công CSRF
        public IActionResult ConfirmAuthenticator(string code)
        {
            var maSV = User.FindFirst("MaSV")?.Value;
            if (string.IsNullOrEmpty(maSV)) return RedirectToAction("Login", "Account");

            var sinhVien = _context.SinhViens.FirstOrDefault(s => s.MaSV == maSV);
            if (sinhVien == null || string.IsNullOrEmpty(sinhVien.SecretKey))
                return RedirectToAction("SetupAuthenticator");

            code = code?.Replace(" ", "").Trim();

            if (string.IsNullOrEmpty(code))
            {
                TempData["Error"] = "Vui lòng nhập mã xác nhận.";
                return RedirectToAction("SetupAuthenticator");
            }

            // Giải mã khóa lấy từ CSDL (Hàm Base32Decode đã được fix lỗi triệt để)
            byte[] secretKeyBytes = Base32Decode(sinhVien.SecretKey);
            long currentUnixTime = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            long timeStep = currentUnixTime / 30;

            bool isValid = false;

            // Kiểm tra mã với độ trễ ±30 giây (Rất chuẩn xác!)
            for (long i = -1; i <= 1; i++)
            {
                string generatedCode = _totpService.GenerateTotp(secretKeyBytes, timeStep + i, 6);
                if (generatedCode == code)
                {
                    isValid = true;
                    break;
                }
            }

            if (isValid)
            {
                TempData["Success"] = "Liên kết thiết bị thành công!";
                return RedirectToAction("MyCard");
            }
            else
            {
                TempData["Error"] = "Mã xác nhận không đúng hoặc đã hết hạn! Hãy thử lại.";
                return RedirectToAction("SetupAuthenticator");
            }
        }

        // ĐÃ FIX LỖI TRAN SỐ (OVERFLOW) TẠI ĐÂY
        private byte[] Base32Decode(string base32)
        {
            if (string.IsNullOrEmpty(base32)) return new byte[0];

            string alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";
            var output = new System.Collections.Generic.List<byte>();
            int bits = 0;
            int current = 0;

            foreach (char c in base32.ToUpper().Replace(" ", "").Replace("=", ""))
            {
                int index = alphabet.IndexOf(c);
                if (index < 0) continue;

                current = (current << 5) | index;
                bits += 5;

                if (bits >= 8)
                {
                    bits -= 8;
                    output.Add((byte)(current >> bits));

                    // DÒNG QUAN TRỌNG NHẤT: Xóa các bit đã dùng để current không bị phình to
                    current &= (1 << bits) - 1;
                }
            }
            return output.ToArray();
        }
    }
}