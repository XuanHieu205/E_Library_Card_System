using E_Library_Card.Models; // Để nhận diện được lớp SinhVien
using Microsoft.EntityFrameworkCore; // Để dùng được DbContext

namespace E_Library_Card.Data
{
    // Class này đóng vai trò là cầu nối giữa Code và SQL Server
    public class ThuVienContext : DbContext
    {
        // Constructor này bắt buộc phải có để nhận cấu hình từ Program.cs
        public ThuVienContext(DbContextOptions<ThuVienContext> options) : base(options) { }

        // Khai báo bảng SinhVien
        // Khi chạy, EF Core sẽ tìm bảng tên là "SinhViens" (hoặc SinhVien) trong SQL để map dữ liệu
        public DbSet<SinhVien> SinhViens { get; set; }
    }
}