using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using DormitoryVinh.Models;
using System.Security.Cryptography;
using System.Text;

namespace DormitoryVinh.Areas.Admin.Controllers
{
    [Area("Admin")]
    public class AccessController : Controller
    {
        private readonly KtxvinhContext _context;

        public AccessController(KtxvinhContext context)
        {
            _context = context;
        }

        // 1. Trang Đăng nhập Admin (GET)
        [HttpGet]
        public IActionResult Login(string? returnUrl)
        {
            // Nếu đã đăng nhập Admin rồi thì đá về trang chủ Admin
            if (User.Identity != null && User.Identity.IsAuthenticated)
            {
                return RedirectToAction("Index", "Home", new { area = "Admin" });
            }

            ViewBag.ReturnUrl = returnUrl;
            return View();
        }

        // 2. Xử lý Đăng nhập (POST)
        [HttpPost]
        public async Task<IActionResult> Login(string username, string password, string? returnUrl)
        {
            if (string.IsNullOrEmpty(username) || string.IsNullOrEmpty(password))
            {
                TempData["Error"] = "Vui lòng nhập tài khoản và mật khẩu!";
                return View();
            }

            // Mã hóa mật khẩu MD5 để so sánh với Database
            string passHash = GetMD5(password);

            // Tìm account kèm theo bảng Role để lấy Tên quyền (RoleName)
            var account = await _context.Accounts
                .Include(a => a.Role)
                .FirstOrDefaultAsync(a => a.Username == username && a.Password == passHash); // Đổi PasswordHash thành Password nếu DB bạn lưu thế

            if (account != null)
            {
                if (account.IsActive == false)
                {
                    TempData["Error"] = "Tài khoản này đã bị khóa!";
                    return View();
                }

                // --- BẢO MẬT: CHẶN TÀI KHOẢN SINH VIÊN VÀO ADMIN ---
                // Giả sử RoleId của Sinh Viên là 3
                if (account.RoleId == 3) 
                {
                    TempData["Error"] = "Sinh viên không có quyền truy cập trang Quản trị Ban Quản Lý!";
                    return View();
                }

                // 1. Tạo danh sách quyền (Claims)
                // LƯU Ý: Phải dùng .ToString() hoặc gọi tên quyền ra vì Claim chỉ nhận kiểu string
                string roleName = account.Role != null ? account.Role.RoleName : "Staff";

                var claims = new List<Claim>
                {
                    new Claim(ClaimTypes.Name, account.Username),
                    new Claim("AccountId", account.Id.ToString()), // Dùng account.Id thay vì AccountId
                    new Claim(ClaimTypes.Role, roleName) // Gán Tên Quyền bằng chữ
                };

                var claimsIdentity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
                var claimsPrincipal = new ClaimsPrincipal(claimsIdentity);

                // 3. Ghi Cookie
                await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, claimsPrincipal);

                // 4. --- PHÂN LUỒNG CHUYỂN HƯỚNG THEO QUYỀN KTX ---

                if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                {
                    return Redirect(returnUrl);
                }

                // Chuyển hướng theo chức vụ (RoleName) trong Ban Quản Lý KTX
                switch (roleName)
                {
                    case "Admin":
                    case "TruongBQL": 
                        return RedirectToAction("Index", "Home", new { area = "Admin" });

                    case "QuanLyHopDong": 
                        return RedirectToAction("Index", "Contract", new { area = "Admin" }); // Trả về Controller Contract

                    case "QuanLyPhong": 
                        return RedirectToAction("Index", "Room", new { area = "Admin" }); // Trả về Controller Room

                    case "QuanLyTinTuc": 
                        return RedirectToAction("Index", "News", new { area = "Admin" }); 

                    default:
                        return RedirectToAction("Index", "Home", new { area = "Admin" });
                }
            }

            // Đăng nhập thất bại
            TempData["Error"] = "Tài khoản hoặc mật khẩu không đúng!";
            return View();
        }

        // 3. Đăng xuất Admin
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return RedirectToAction("Login", "Access", new { area = "Admin" });
        }

        // --- HÀM MD5 ---
        public static string GetMD5(string str)
        {
            using (MD5 md5 = MD5.Create())
            {
                byte[] fromData = Encoding.UTF8.GetBytes(str);
                byte[] targetData = md5.ComputeHash(fromData);

                StringBuilder byte2String = new StringBuilder();
                for (int i = 0; i < targetData.Length; i++)
                {
                    byte2String.Append(targetData[i].ToString("x2"));
                }
                return byte2String.ToString();
            }
        }
    }
}