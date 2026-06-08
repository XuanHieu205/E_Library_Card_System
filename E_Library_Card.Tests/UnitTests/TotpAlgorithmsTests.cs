namespace E_Library_Card.Services
{
    public interface ITotpGenerator
    {
        /// <summary>
        /// Tạo mã TOTP dựa trên khóa bí mật và thời gian
        /// </summary>
        /// <param name="secretKey">Khóa bí mật (dạng mảng byte để chuẩn hóa test NIST)</param>
        /// <param name="timeStep">Bước thời gian (Ví dụ: Unix Time / 30 hoặc 60)</param>
        /// <param name="digits">Độ dài mã OTP trả về (Mặc định là 6 số)</param>
        /// <returns>Chuỗi mã OTP (Ví dụ: "123456")</returns>
        string GenerateTotp(byte[] secretKey, long timeStep, int digits = 6);
    }
}