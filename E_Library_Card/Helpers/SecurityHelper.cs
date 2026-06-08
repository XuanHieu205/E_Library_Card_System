using System.Security.Cryptography;

namespace E_Library_Card.Helpers
{
    public static class SecurityHelper
    {
        // Hàm sinh khóa Base32 ngẫu nhiên (Alphabet gồm A-Z và 2-7)
        public static string GenerateBase32Secret(int length = 16)
        {
            // Tập ký tự chuẩn Base32 do Google Authenticator yêu cầu
            const string base32Chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";

            char[] secret = new char[length];
            byte[] randomBytes = new byte[length];

            // Dùng bộ sinh số ngẫu nhiên cấp độ mật mã học (Cryptographically Secure)
            using (var rng = RandomNumberGenerator.Create())
            {
                rng.GetBytes(randomBytes);
            }

            for (int i = 0; i < length; i++)
            {
                // Ánh xạ byte ngẫu nhiên vào tập ký tự Base32
                secret[i] = base32Chars[randomBytes[i] % base32Chars.Length];
            }

            return new string(secret);
        }
    }
}