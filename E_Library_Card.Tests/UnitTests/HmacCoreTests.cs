using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using Xunit;

namespace E_Library_Card.Tests
{
    public class HmacCoreTests
    {
        // 1. Hàm hỗ trợ: Chuyển đổi chuỗi Hex thành mảng Byte (ĐÃ GIA CỐ MÀNG LỌC)
        private static byte[] StringToByteArray(string hex)
        {
            // Dùng Regex giữ lại ĐÚNG các ký tự Hex (0-9, a-f, A-F), gọt sạch mọi rác ẩn
            hex = Regex.Replace(hex ?? "", "[^a-fA-F0-9]", "").Trim();

            int NumberChars = hex.Length;
            byte[] bytes = new byte[NumberChars / 2];
            for (int i = 0; i < NumberChars; i += 2)
            {
                bytes[i / 2] = Convert.ToByte(hex.Substring(i, 2), 16);
            }
            return bytes;
        }

        // 2. Hàm hỗ trợ: Chuyển đổi mảng Byte kết quả thành chuỗi Hex để so sánh
        private static string ByteArrayToHexString(byte[] bytes)
        {
            return BitConverter.ToString(bytes).Replace("-", "").ToLower();
        }

        // 3. Hàm đọc dữ liệu từ file CSV
        public static IEnumerable<object[]> GetHmacData(int expectedHashColumnIndex)
        {
            var filePath = Path.Combine("TestData", "RFC4231_HMAC_Data.csv");
            var lines = File.ReadAllLines(filePath);

            foreach (var line in lines)
            {
                if (string.IsNullOrWhiteSpace(line) || line.StartsWith("TestName")) continue;

                var columns = line.Split(',');

                // BẮT BUỘC TRIM() ĐỂ CẮT KHOẢNG TRẮNG VÔ HÌNH
                string testName = columns[0].Trim();
                string hexKey = columns[1].Trim();
                string hexData = columns[2].Trim();
                string expectedHash = columns[expectedHashColumnIndex].Trim().ToLower();

                yield return new object[] { testName, hexKey, hexData, expectedHash };
            }
        }

        // 4. Bài Test chạy tự động 7 mốc dữ liệu cho SHA-256
        [Theory]
        [MemberData(nameof(GetHmacData), parameters: 3)] // Cột 3 là ExpectedSha256
        public void Test_HMAC_SHA256_FromCSV(string testName, string hexKey, string hexData, string expectedHash)
        {
            byte[] key = StringToByteArray(hexKey);
            byte[] data = StringToByteArray(hexData);

            using (var hmac = new HMACSHA256(key))
            {
                byte[] hashResult = hmac.ComputeHash(data);
                string actualHash = ByteArrayToHexString(hashResult);

                // --- ĐOẠN FIX LỖI TEST CASE 5 (TRUNCATION) ---
                if (actualHash.Length > expectedHash.Length)
                {
                    actualHash = actualHash.Substring(0, expectedHash.Length);
                }

                Assert.Equal(expectedHash, actualHash);
            }
        }

        // 5. Bài Test chạy tự động 7 mốc dữ liệu cho SHA-512
        [Theory]
        [MemberData(nameof(GetHmacData), parameters: 4)] // Cột 4 là ExpectedSha512
        public void Test_HMAC_SHA512_FromCSV(string testName, string hexKey, string hexData, string expectedHash)
        {
            byte[] key = StringToByteArray(hexKey);
            byte[] data = StringToByteArray(hexData);

            using (var hmac = new HMACSHA512(key))
            {
                byte[] hashResult = hmac.ComputeHash(data);
                string actualHash = ByteArrayToHexString(hashResult);

                // --- ĐOẠN FIX LỖI TEST CASE 5 (TRUNCATION) ---
                if (actualHash.Length > expectedHash.Length)
                {
                    actualHash = actualHash.Substring(0, expectedHash.Length);
                }

                Assert.Equal(expectedHash, actualHash);
            }
        }
    }
}