namespace E_Library_Card.Services
{
    public interface ITotpGenerator
    {
        /// <summary>
        /// Tạo mã TOTP dựa trên khóa bí mật và mốc thời gian thực
        /// </summary>
        /// <param name="secretKey">Khóa bí mật (dạng mảng byte để chuẩn hóa test NIST)</param>
        /// <param name="unixTime">Mốc thời gian Unix thô tính bằng giây (Hàm lõi sẽ tự động chia lấy chu kỳ 30s)</param>
        /// <param name="digits">Độ dài mã OTP trả về (Mặc định là 6 số)</param>
        /// <returns>Chuỗi mã OTP hoàn chỉnh (Ví dụ: "123456")</returns>
        string GenerateTotp(byte[] secretKey, long unixTime, int digits = 6);
    }
}