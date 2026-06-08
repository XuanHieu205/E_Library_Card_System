using Xunit;
using Xunit.Abstractions;
using OpenQA.Selenium;
using OpenQA.Selenium.Chrome;
using System;
using System.Threading;
using System.Collections.Generic;
using System.IO;
using OfficeOpenXml;

namespace E_Library_Card.Tests
{
    public class SeleniumImportTest : IDisposable
    {
        private readonly IWebDriver _driver;
        private readonly ITestOutputHelper _testOutput;
        private readonly string _baseUrl = "https://localhost:7145"; // Đảm bảo cổng này đúng

        public

      SeleniumImportTest(ITestOutputHelper testOutput)
        {
            _testOutput = testOutput;
            _driver = new ChromeDriver();
            _driver.Manage().Timeouts().ImplicitWait = TimeSpan.FromSeconds(10);
            _driver.Manage().Window.Maximize();
            ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
        }

        // =====================================================================
        // HÀM TIỀN ĐIỀU KIỆN: TỰ ĐỘNG ĐĂNG NHẬP
        // =====================================================================
        private void LoginAsAdmin()
        {
            _driver.Navigate().GoToUrl($"{_baseUrl}/Account/Login");
            _driver.FindElement(By.Name("maSV")).SendKeys("ADMIN");
            _driver.FindElement(By.Name("matKhau")).SendKeys("123456");
            _driver.FindElement(By.CssSelector("button[type='submit']")).Click();
            Thread.Sleep(2000);
        }

        // =====================================================================
        // ĐỌC DỮ LIỆU TỪ EXCEL KỊCH BẢN
        // =====================================================================
        public static IEnumerable<object[]> GetTestDataFromExcel()
        {
            var testCases = new List<object[]>();
            // Đường dẫn file kịch bản. HÃY ĐẢM BẢO FILE NÀY TỒN TẠI.
            string excelPath = @"D:\Trinh Xuan Hieu EPU\HK2_nam3\Kiem thu phan mem\Đồ án cuối kì\E_Library_Card\E_Library_Card.Tests\TestData/KichBanTest_Import.xlsx";

            FileInfo fileInfo = new FileInfo(excelPath);
            if (!fileInfo.Exists) throw new Exception($"Không tìm thấy file kịch bản tại: {excelPath}");

            using (var package = new ExcelPackage(fileInfo))
            {
                var sheet = package.Workbook.Worksheets[0];
                int rowCount = sheet.Dimension.Rows;

                for (int row = 2; row <= rowCount; row++)
                {
                    string tcID = sheet.Cells[row, 1].Value?.ToString() ?? "";
                    string moTa = sheet.Cells[row, 2].Value?.ToString() ?? "";
                    string filePath = sheet.Cells[row, 3].Value?.ToString() ?? "";
                    string expected = sheet.Cells[row, 4].Value?.ToString() ?? "";

                    if (!string.IsNullOrEmpty(tcID))
                    {
                        testCases.Add(new object[] { tcID, moTa, filePath, expected });
                    }
                }
            }
            return testCases;
        }

        // =====================================================================
        // BÀI TEST 1: CHỨC NĂNG NHẬP EXCEL (TÍCH HỢP DATA-DRIVEN VÀ BẮT LỖI KÉP)
        // =====================================================================
        [Theory]
        [MemberData(nameof(GetTestDataFromExcel))]
        public void Test_AutoImportExcel_DataDriven(string tcID, string moTa, string filePath, string expectedMessage)
        {
            _testOutput.WriteLine($"--- ĐANG CHẠY KỊCH BẢN: {tcID} - {moTa} ---");

            LoginAsAdmin();

            _driver.Navigate().GoToUrl($"{_baseUrl}/Admin/Index");
            var fileExcelInput = _driver.FindElement(By.Id("fileExcel"));

            if (!string.IsNullOrEmpty(filePath))
            {
                fileExcelInput.SendKeys(filePath);
            }
            Thread.Sleep(1000);

            var btnUploadExcel = _driver.FindElement(By.Id("btn-submit-excel"));
            btnUploadExcel.Click();

            Thread.Sleep(1000);

            // Bắt lỗi kép: Trình duyệt chặn vs. Server trả về
            if (string.IsNullOrEmpty(filePath))
            {
                string browserWarning = fileExcelInput.GetAttribute("validationMessage");
                Assert.Contains(expectedMessage, browserWarning);
                _testOutput.WriteLine($"=> KẾT QUẢ: PASSED - Trình duyệt chặn đúng: '{browserWarning}'");
            }
            else
            {
                var alertBox = _driver.FindElement(By.CssSelector(".alert"));
                Assert.Contains(expectedMessage, alertBox.Text);
                _testOutput.WriteLine($"=> KẾT QUẢ: PASSED - Server thông báo đúng: '{alertBox.Text}'");
            }
            Thread.Sleep(2000);
        }

        // =====================================================================
        // BÀI TEST 2: KIỂM TRA CHI TIẾT DỮ LIỆU ĐÃ NẠP TRÊN GIAO DIỆN
        // =====================================================================
        [Fact]
        public void Test_VerifyImportedDataDetails_OnUI()
        {
            _testOutput.WriteLine("--- ĐANG CHẠY BÀI TEST: XÁC MINH CHI TIẾT DỮ LIỆU UI ---");

            LoginAsAdmin();
            _driver.Navigate().GoToUrl($"{_baseUrl}/Admin/Index");

            // 1. Nạp file mồi để DB có sinh viên VALID02 (Người bị thiếu Lớp, Khoa, Email)
            var fileExcelInput = _driver.FindElement(By.Id("fileExcel"));
            // ĐƯỜNG DẪN TỚI FILE MỒI (File chứa 4 người)
            fileExcelInput.SendKeys(@"D:\Trinh Xuan Hieu EPU\HK2_nam3\Kiem thu phan mem\Đồ án cuối kì\E_Library_Card\E_Library_Card.Tests\TestData\Test_DataValidation.xlsx");
            _driver.FindElement(By.Id("btn-submit-excel")).Click();
            Thread.Sleep(2000);

            // 2. Tìm kiếm sinh viên VALID02
            var searchBox = _driver.FindElement(By.Name("tuKhoa"));
            searchBox.SendKeys("VALID02");

            var btnFilter = _driver.FindElement(By.XPath("//form[.//input[@name='tuKhoa']]//button[@type='submit']"));
            btnFilter.Click();
            Thread.Sleep(1000);

            // 3. Đọc dữ liệu từ bảng
            var firstRow = _driver.FindElement(By.CssSelector("table tbody tr"));
            var cells = firstRow.FindElements(By.TagName("td"));

            // 4. Assert: Kiểm tra xem Controller có tự điền "Chưa cập nhật" cho các trường bị thiếu không
            Assert.Equal("VALID02", cells[1].Text.Trim());
            Assert.Equal("Trần Vắn Lỗi", cells[2].Text.Trim());
            Assert.Equal("Chưa cập nhật", cells[3].Text.Trim()); // Mong đợi Lớp bị trống sẽ thành "Chưa cập nhật"
            Assert.Equal("Chưa cập nhật", cells[4].Text.Trim()); // Mong đợi Khoa bị trống sẽ thành "Chưa cập nhật"

            // Email là trường hợp đặc biệt. Trong Controller bạn gán ?? "Chưa cập nhật", 
            // nhưng ngoài View bạn lại code: if(!string.IsNullOrEmpty(Email)) { in Email } else { in "-Trống-" }
            // Do đó chữ "Chưa cập nhật" không rỗng -> View sẽ in ra "Chưa cập nhật".
            Assert.Equal("Chưa cập nhật", cells[5].Text.Trim());

            _testOutput.WriteLine("=> KẾT QUẢ: PASSED - Dữ liệu hiển thị trên lưới khớp 100% với xử lý thiếu dữ liệu!");
            Thread.Sleep(3000);
        }

        public void Dispose()
        {
            _driver.Quit();
        }
    }
}