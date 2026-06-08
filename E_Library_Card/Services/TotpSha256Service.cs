using System;
using System.Security.Cryptography;

namespace E_Library_Card.Services
{
    public class TotpSha256Service : ITotpGenerator
    {
        public string GenerateTotp(byte[] secretKey, long unixTime, int digits = 6)
        {
            byte[] timeBytes = BitConverter.GetBytes(unixTime);
            if (BitConverter.IsLittleEndian) Array.Reverse(timeBytes);

            byte[] hash;
            // CHỈ KHÁC NHAU DÒNG NÀY: Sử dụng HMACSHA256
            using (var hmac = new HMACSHA256(secretKey))
            {
                hash = hmac.ComputeHash(timeBytes); // Trả về 32 bytes
            }

            int offset = hash[hash.Length - 1] & 0x0F;
            int binary =
                ((hash[offset] & 0x7F) << 24) |
                ((hash[offset + 1] & 0xFF) << 16) |
                ((hash[offset + 2] & 0xFF) << 8) |
                (hash[offset + 3] & 0xFF);

            int otp = binary % (int)Math.Pow(10, digits);
            return otp.ToString(new string('0', digits));
        }
    }
}