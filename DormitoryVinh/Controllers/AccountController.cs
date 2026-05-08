using Microsoft.AspNetCore.Mvc;
using DormitoryVinh.Models;
using Microsoft.AspNetCore.Http;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;

namespace DormitoryVinh.Controllers
{
    public class AccountController : Controller
    {
        private readonly KtxvinhContext _context;

        public AccountController(KtxvinhContext context)
        {
            _context = context;
        }

        // ===================== 1. XEM HỒ SƠ SINH VIÊN (GET) =====================
        [HttpGet]
        public async Task<IActionResult> Profile()
        {
            // Lấy StudentId từ Session (đã đổi tên ở AccessController)
            var svId = HttpContext.Session.GetInt32("StudentId");
            if (svId == null) return RedirectToAction("Login", "Access");

            // Tìm sinh viên trong Database, móc nối bảng Contracts (Hợp đồng) và Room (Phòng)
            var student = await _context.Students
                .Include(s => s.Contracts)
                    .ThenInclude(c => c.Room)
                .FirstOrDefaultAsync(s => s.Id == svId);

            if (student == null) return NotFound();

            return View(student);
        }

        // ===================== 2. CẬP NHẬT THÔNG TIN (POST) =====================
        [HttpPost]
        public async Task<IActionResult> Profile(Student model)
        {
            var svId = HttpContext.Session.GetInt32("Id");
            if (svId == null) return RedirectToAction("Login", "Access");

            var student = await _context.Students.FindAsync(svId);
            if (student != null)
            {
                // Cập nhật các trường thông tin chuẩn Tiếng Anh mới nhất
                student.FullName = model.FullName;
                student.Phone = model.Phone;
                student.CitizenId = model.CitizenId;
                student.ClassName = model.ClassName;
                student.DateOfBirth = model.DateOfBirth;
                student.Gender = model.Gender;

                // Tiện tay cho phép sửa luôn Email và Địa chỉ (nếu form có)
                student.Email = model.Email;
                student.Address = model.Address;

                _context.Students.Update(student);
                await _context.SaveChangesAsync();

                // Cập nhật lại Session tên hiển thị (Đã đổi tên Key thành FullName)
                HttpContext.Session.SetString("FullName", student.FullName ?? student.Username);

                TempData["Success"] = "Cập nhật thông tin thành công!";
            }

            // Redirect lại trang Profile để load lại toàn bộ dữ liệu (tránh lỗi null quan hệ)
            return RedirectToAction("Profile");
        }

        // ===================== 3. ĐỔI MẬT KHẨU (POST) =====================
        [HttpPost]
        public async Task<IActionResult> ChangePassword(string currentPassword, string newPassword, string confirmPassword)
        {
            var svId = HttpContext.Session.GetInt32("Id");
            if (svId == null) return RedirectToAction("Login", "Access");

            var student = await _context.Students.FindAsync(svId);
            if (student == null) return NotFound();

            // Kiểm tra mật khẩu cũ (Đã đổi thuộc tính thành Password)
            if (student.Password != currentPassword)
            {
                TempData["Error"] = "Mật khẩu hiện tại không đúng!";
                return RedirectToAction("Profile");
            }

            // Kiểm tra xác nhận mật khẩu mới
            if (newPassword != confirmPassword)
            {
                TempData["Error"] = "Mật khẩu mới và xác nhận không khớp!";
                return RedirectToAction("Profile");
            }

            // Cập nhật mật khẩu mới
            student.Password = newPassword;
            _context.Students.Update(student);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Đổi mật khẩu thành công!";
            return RedirectToAction("Profile");
        }
    }
}