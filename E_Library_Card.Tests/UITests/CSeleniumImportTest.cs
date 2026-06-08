
using Xunit;
using Xunit.Abstractions;
using OpenQA.Selenium;
using OpenQA.Selenium.Chrome;
using System;
using System.Threading;
using System.Collections.Generic;
using System.IO;
using OfficeOpenXml;
using Microsoft.EntityFrameworkCore;
using E_Library_Card.Data;
using System.Linq;
using System.Diagnostics;

namespace E_Library_Card.Tests.UITests
{
    public class SeleniumImportTest : IDisposable
    {
        private readonly IWebDriver _driver;
        private readonly ITestOutputHelper _testOutput;
        private readonly string _baseUrl = "https://localhost:7145"; // Đảm bảo cổng này khớp với máy bạn

        // BIẾN ĐIỀU KHIỂN TỰ ĐỘNG
        private static bool _isLogReset = false;
        private static int _testCounter = 0;
        private const int _totalTests = 2; // Số kịch bản test (TC_01, TC_02)

        public SeleniumImportTest(ITestOutputHelper testOutput)
        {
            _testOutput = testOutput;

            var options = new ChromeOptions();
            // Bỏ comment dòng dưới nếu muốn chạy ngầm (ẩn trình duyệt)
            // options.AddArgument("--headless=new"); 
            options.AddArgument("--window-size=1920,1080");

            _driver = new ChromeDriver(options);
            _driver.Manage().Timeouts().ImplicitWait = TimeSpan.FromSeconds(10);
            if (!options.Arguments.Contains("--headless=new")) _driver.Manage().Window.Maximize();

            ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
        }

        private void LoginAsAdmin()
        {
            _driver.Navigate().GoToUrl($"{_baseUrl}/Account/Login");
            _driver.FindElement(By.Name("maSV")).SendKeys("ADMIN");
            _driver.FindElement(By.Name("matKhau")).SendKeys("123456");
            _driver.FindElement(By.CssSelector("button[type='submit']")).Click();
            Thread.Sleep(1000);
        }

        private void ExportLogToFile(string testName, string status, string detail)
        {
            string reportPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "TestReport.txt");

            // Tự động xóa log cũ, tạo header mới cho đợt chạy mới
            if (!_isLogReset)
            {
                File.WriteAllText(reportPath, $"=== BÁO CÁO TEST TỰ ĐỘNG - {DateTime.Now:dd/MM/yyyy HH:mm:ss} ===\n\n");
                _isLogReset = true;
            }

            string logLine = $"[{DateTime.Now:HH:mm:ss}] | {status.PadRight(6)} | {testName.PadRight(10)} | {detail}\n";
            File.AppendAllText(reportPath, logLine);
        }

        public static IEnumerable<object[]> GetTestDataFromExcel()
        {
            var testCases = new List<object[]>();
            string excelPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "TestData", "KichBanTest_Import.xlsx");

            using (var package = new ExcelPackage(new FileInfo(excelPath)))
            {
                var sheet = package.Workbook.Worksheets[0];
                for (int row = 2; row <= sheet.Dimension.Rows; row++)
                {
                    testCases.Add(new object[] {
                        sheet.Cells[row, 1].Value?.ToString() ?? "",
                        sheet.Cells[row, 2].Value?.ToString() ?? "",
                        sheet.Cells[row, 3].Value?.ToString() ?? "",
                        sheet.Cells[row, 4].Value?.ToString() ?? ""
                    });
                }
            }
            return testCases;
        }

        [Theory]
        [MemberData(nameof(GetTestDataFromExcel))]
        public void Test_AutoImportExcel_DataDriven(string tcID, string moTa, string filePath, string expectedMessage)
        {
            try
            {
                LoginAsAdmin();
                _driver.Navigate().GoToUrl($"{_baseUrl}/Admin/Index");
                var fileInput = _driver.FindElement(By.Id("fileExcel"));

                if (!string.IsNullOrWhiteSpace(filePath))
                {
                    string fullPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "TestData", filePath);
                    fileInput.SendKeys(fullPath);
                }

                _driver.FindElement(By.Id("btn-submit-excel")).Click();
                Thread.Sleep(1000);

                string resultMsg;
                string logDetail;

                // TH1: Bỏ trống file Excel (Kiểm tra chặn lỗi)
                if (string.IsNullOrWhiteSpace(filePath))
                {
                    resultMsg = fileInput.GetAttribute("validationMessage");
                    // Chuyển đổi thông báo tiếng Anh sang tiếng Việt nếu cần cho mượt log
                    if (resultMsg == "Please select a file.") resultMsg = "Vui lòng chọn một tệp.";

                    Assert.Contains(expectedMessage, fileInput.GetAttribute("validationMessage"));
                    logDetail = $"Kết quả: {resultMsg}";
                }
                // TH2: Có nạp file (Phân tích chi tiết dữ liệu)
                else
                {
                    resultMsg = _driver.FindElement(By.CssSelector(".alert")).Text;
                    Assert.Contains(expectedMessage, resultMsg);

                    // Quét sâu vào file Excel để tìm lỗi
                    var phanTich = PhanTichDuLieuExcel(filePath);
                    int tongSinhVien = phanTich.NapDayDu.Count + phanTich.ThieuPhu.Count + phanTich.BiLoai.Count;

                    logDetail = $"Server báo: {resultMsg}";

                    if (tongSinhVien > 0)
                    {
                        var listChiTiet = new List<string>();

                        if (phanTich.NapDayDu.Any())
                            listChiTiet.Add($"Nạp đủ ({phanTich.NapDayDu.Count}): {string.Join(", ", phanTich.NapDayDu)}") ;

                        if (phanTich.ThieuPhu.Any())
                            listChiTiet.Add($"Thiếu phụ ({phanTich.ThieuPhu.Count}): {string.Join(", ", phanTich.ThieuPhu)}");

                        if (phanTich.BiLoai.Any())
                            listChiTiet.Add($"Bị loại ({phanTich.BiLoai.Count}): {string.Join(", ", phanTich.BiLoai)}");

                        logDetail += $"|| Chi tiết File: " + string.Join(" || ", listChiTiet);
                    }
                }

                ExportLogToFile(tcID, "PASSED", logDetail);
            }
            catch (Exception ex)
            {
                ExportLogToFile(tcID, "FAILED", ex.Message.Replace("\n", " "));
                throw;
            }
        }

        // =====================================================================
        // MÁY QUÉT EXCEL: BÓC TÁCH CHÍNH XÁC TỪNG TRƯỜNG THÔNG TIN
        // =====================================================================
        private (List<string> NapDayDu, List<string> ThieuPhu, List<string> BiLoai) PhanTichDuLieuExcel(string fileName)
        {
            var dayDu = new List<string>();
            var thieuPhu = new List<string>();
            var biLoai = new List<string>();

            if (string.IsNullOrWhiteSpace(fileName)) return (dayDu, thieuPhu, biLoai);

            string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "TestData", fileName);
            if (!File.Exists(path)) return (dayDu, thieuPhu, biLoai);

            using (var package = new ExcelPackage(new FileInfo(path)))
            {
                var sheet = package.Workbook.Worksheets[0];

                for (int row = 2; row <= sheet.Dimension.Rows; row++)
                {
                    string maSV = sheet.Cells[row, 1].Value?.ToString() ?? "";
                    string hoTen = sheet.Cells[row, 2].Value?.ToString() ?? "";
                    string lop = sheet.Cells[row, 3].Value?.ToString() ?? "";
                    string khoa = sheet.Cells[row, 4].Value?.ToString() ?? "";
                    string email = sheet.Cells[row, 5].Value?.ToString() ?? "";

                    // Bỏ qua dòng trống hoàn toàn ở cuối file
                    if (string.IsNullOrWhiteSpace(maSV) && string.IsNullOrWhiteSpace(hoTen) && string.IsNullOrWhiteSpace(lop))
                        continue;

                    // 1. NHÓM BỊ LOẠI (Thiếu Mã hoặc Tên)
                    if (string.IsNullOrWhiteSpace(maSV) || string.IsNullOrWhiteSpace(hoTen))
                    {
                        var loi = new List<string>();
                        if (string.IsNullOrWhiteSpace(maSV)) loi.Add("Mã SV");
                        if (string.IsNullOrWhiteSpace(hoTen)) loi.Add("Tên");

                        string dinhDanh = !string.IsNullOrWhiteSpace(hoTen) ? hoTen : !string.IsNullOrWhiteSpace(maSV) ? maSV : $"Dòng {row}";
                        biLoai.Add($"{dinhDanh} (Thiếu: {string.Join(", ", loi)})");
                    }
                    // 2. NHÓM HỢP LỆ (Đã qua vòng Mã/Tên)
                    else
                    {
                        var thieu = new List<string>();
                        if (string.IsNullOrWhiteSpace(lop)) thieu.Add("Lớp");
                        if (string.IsNullOrWhiteSpace(khoa)) thieu.Add("Khoa");
                        if (string.IsNullOrWhiteSpace(email)) thieu.Add("Email");

                        // 2A: Thiếu thông tin phụ
                        if (thieu.Any())
                        {
                            thieuPhu.Add($"{hoTen} (Thiếu: {string.Join(", ", thieu)})");
                        }
                        // 2B: Đầy đủ 100%
                        else
                        {
                            dayDu.Add(hoTen);
                        }
                    }
                }
            }
            return (dayDu, thieuPhu, biLoai);
        }

        public void Dispose()
        {
            _driver.Quit();
            _testCounter++;

            // Mở Notepad khi chạy xong bài cuối cùng
            if (_testCounter >= _totalTests)
            {
                // Dọn rác DB (Nhớ cập nhật chuỗi kết nối của bạn vào đây)
                try
                {
                    string conn = "Data Source=(localdb)\\MSSQLLocalDB;Initial Catalog=ThuVienDB;Integrated Security=True;TrustServerCertificate=True";
                    var options = new DbContextOptionsBuilder<ThuVienContext>().UseSqlServer(conn).Options;
                    using (var db = new ThuVienContext(options))
                    {
                        var junk = db.SinhViens.Where(s => s.MaSV.StartsWith("VALID") || s.MaSV.StartsWith("MISS")).ToList();
                        db.SinhViens.RemoveRange(junk);
                        db.SaveChanges();
                    }
                }
                catch { /* Im lặng bỏ qua nếu lỗi DB */ }

                // Bật file Log
                string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "TestReport.txt");
                if (File.Exists(path))
                {
                    Process.Start(new ProcessStartInfo { FileName = path, UseShellExecute = true });
                }
            }
        }
    }
}
