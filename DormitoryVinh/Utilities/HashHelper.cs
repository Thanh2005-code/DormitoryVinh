using System.Security.Cryptography;
using System.Text;

namespace DormitoryVinh.Utilities // Hoặc namespace dự án của bạn
{
    public static class HashHelper
    {
        // Hàm mã hóa MD5 đơn giản
        public static string ToMD5(string str)
        {
            using (MD5 md5 = MD5.Create())
            {
                byte[] inputBytes = Encoding.ASCII.GetBytes(str);
                byte[] hashBytes = md5.ComputeHash(inputBytes);

                // Chuyển byte thành chuỗi hex
                StringBuilder sb = new StringBuilder();
                for (int i = 0; i < hashBytes.Length; i++)
                {
                    sb.Append(hashBytes[i].ToString("X2"));
                }
                return sb.ToString(); // Trả về chuỗi đã mã hóa (Vd: 5F4DCC3B5AA765D61D8327DEB882CF99)
            }
        }
    }
}