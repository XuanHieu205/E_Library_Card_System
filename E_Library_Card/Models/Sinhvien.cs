using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace E_Library_Card.Models
{
    // [Table("SinhVien")] // Dùng dòng này nếu tên bảng trong SQL khác tên class
    public class SinhVien
    {
        [Key] // Đánh dấu đây là Khóa chính (Primary Key)
        [StringLength(20)] // Độ dài tối đa khớp với VARCHAR(20) trong SQL
        public string MaSV { get; set; } = null!;// Thêm = null! để bảo máy tính: "Tôi biết mình đang làm gì, đừng báo lỗi"

        public string HoTen { get; set; } = null!;
        public string Lop { get; set; } = null!;
        public string Khoa { get; set; } = null!;

        // Cột này để lưu đường dẫn ảnh (nếu chưa có trong DB thì bạn có thể bỏ qua hoặc thêm vào DB)
        public string? AvatarUrl { get; set; }

        // Quan trọng: Cột Mật khẩu (đã mã hóa)
        public string MatKhau { get; set; } = null!;

        [MaxLength(32)]
        public string? SecretKey { get; set; }

        [StringLength(100)]
        public string? Email { get; set; } //thêm cột này vào sau
        public string VaiTro { get; set; } = "SinhVien";//Thêm cột phân quyền, mặc đinh là sinhvien


    }
}