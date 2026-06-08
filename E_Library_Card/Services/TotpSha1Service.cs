using System;
using System.Security.Cryptography;

namespace E_Library_Card.Services
{
    public class TotpSha1Service : ITotpGenerator
    {
        // Chu kỳ thời gian chuẩn của TOTP (Google Authenticator / RFC 6238) là 30 giây
        private const int TIME_STEP_SECONDS = 30;

        public string GenerateTotp(byte[] secretKey, long unixTime, int digits = 6)
        {
            // 1. CHUẨN HÓA THỜI GIAN THEO CÔNG THỨC RFC 6238
            long timeStepCounter = unixTime / TIME_STEP_SECONDS;

            // 2. Ép kiểu chu kỳ thời gian thành mảng byte (Chuẩn RFC yêu cầu hệ cơ số Big-Endian)
            byte[] timeBytes = BitConverter.GetBytes(timeStepCounter);
            if (BitConverter.IsLittleEndian)
            {
                Array.Reverse(timeBytes); // Đảo ngược byte nếu hệ thống đang dùng Little-Endian
            }

            // 3. Băm dữ liệu bằng HMAC-SHA1
            byte[] hash;
            using (var hmac = new HMACSHA1(secretKey))
            {
                hash = hmac.ComputeHash(timeBytes);
            }

            // 4. THUẬT TOÁN DYNAMIC TRUNCATION (CẮT NGẮN ĐỘNG)
            int offset = hash[hash.Length - 1] & 0x0F;

            int binary =
                ((hash[offset] & 0x7F) << 24) |
                ((hash[offset + 1] & 0xFF) << 16) |
                ((hash[offset + 2] & 0xFF) << 8) |
                (hash[offset + 3] & 0xFF);

            // 5. Chia lấy phần dư để ra số lượng chữ số mong muốn
            int otp = binary % (int)Math.Pow(10, digits);

            // 6. Định dạng thành chuỗi string 
            return otp.ToString(new string('0', digits));
        }
    }
}