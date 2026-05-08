using DormitoryVinh.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography; // Thêm thư viện để dùng MD5
using System.Text; // Thêm thư viện để xử lý chuỗi
using System.Threading.Tasks;

namespace DormitoryVinh.Controllers
{
    public class AccessController : Controller
    {
        private readonly KtxvinhContext _context;

        public AccessController(KtxvinhContext context)
        {
            _context = context;
        }

        // ===================== 1. ĐĂNG NHẬP (Dành cho Sinh Viên) =====================
        [HttpGet]
        [AllowAnonymous]
        public IActionResult Login(string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;

            if (HttpContext.Session.GetString("Username") != null)
            {
                return RedirectToAction("Index", "Home");
            }
            return View();
        }

        [HttpPost]
        [AllowAnonymous]
        public async Task<IActionResult> Login(Student model, string? returnUrl = null)
        {
            // 1. Lọc dữ liệu đầu vào
            string inputUsername = model.Username?.Trim().ToLower() ?? "";
            string inputPassword = model.Password?.Trim() ?? "";

            // 2. MÃ HÓA MẬT KHẨU NGƯỜI DÙNG NHẬP VÀO SANG MD5 TRƯỚC KHI TÌM KIẾM
            string passHash = GetMD5(inputPassword);

            // 3. Tìm sinh viên khớp Username và khớp Mật Khẩu ĐÃ MÃ HÓA
            var user = await _context.Students
                .FirstOrDefaultAsync(x =>
                    (x.Username.ToLower() == inputUsername || x.Email.ToLower() == inputUsername)
                    && x.Password == passHash); // So sánh với passHash

            if (user != null)
            {
                HttpContext.Session.SetInt32("StudentId", user.Id);
                HttpContext.Session.SetString("Username", user.Username);
                HttpContext.Session.SetString("FullName", string.IsNullOrEmpty(user.FullName) ? "Sinh viên ẩn danh" : user.FullName);

                if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                {
                    return Redirect(returnUrl);
                }
                return RedirectToAction("Index", "Home");
            }

            ViewBag.Error = "Tài khoản hoặc mật khẩu không chính xác!";
            return View(model);
        }

        // ===================== 2. ĐĂNG KÝ =====================
        [HttpGet]
        public IActionResult Register()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Register(Student model)
        {
            if (ModelState.IsValid)
            {
                model.Username = model.Username?.Trim().ToLower() ?? "";

                if (!string.IsNullOrEmpty(model.Email))
                {
                    model.Email = model.Email.Trim().ToLower();
                }

                var checkUser = await _context.Students.FirstOrDefaultAsync(x => x.Username == model.Username);

                if (checkUser != null)
                {
                    ViewBag.Error = "Tên đăng nhập này đã tồn tại trong hệ thống!";
                    return View(model);
                }

                // MÃ HÓA MẬT KHẨU SANG MD5 TRƯỚC KHI LƯU VÀO SQL
                model.Password = GetMD5(model.Password);

                model.CreatedDate = System.DateTime.Now;

                _context.Add(model);
                await _context.SaveChangesAsync();

                TempData["Message"] = "Đăng ký tài khoản thành công! Vui lòng đăng nhập.";
                return RedirectToAction("Login", "Access");
            }
            return View(model);
        }

        // ===================== 3. ĐĂNG XUẤT =====================
        public IActionResult Logout()
        {
            HttpContext.Session.Clear();
            return RedirectToAction("Login", "Access");
        }

        // ===================== 4. QUÊN MẬT KHẨU =====================
        [HttpGet]
        public IActionResult ForgotPassword()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> ForgotPassword(string username)
        {
            string inputUsername = username?.Trim().ToLower() ?? "";
            var user = await _context.Students.FirstOrDefaultAsync(u => u.Username.ToLower() == inputUsername || u.Email.ToLower() == inputUsername);

            if (user == null)
            {
                ViewBag.Error = "Tài khoản không tồn tại trong hệ thống KTX!";
                return View();
            }

            // RESET MẬT KHẨU VỀ "123456" NHƯNG PHẢI LƯU DƯỚI DẠNG MD5
            user.Password = GetMD5("123456");

            _context.Update(user);
            await _context.SaveChangesAsync();

            TempData["Message"] = "Mật khẩu đã được cấp lại là '123456'. Vui lòng đăng nhập và đổi lại ngay.";
            return RedirectToAction("Login");
        }

        // ===================== HÀM BĂM MẬT KHẨU MD5 =====================
        public static string GetMD5(string str)
        {
            if (string.IsNullOrEmpty(str)) return "";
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