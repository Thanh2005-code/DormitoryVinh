using DormitoryVinh.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;

namespace DormitoryVinh.Controllers
{
    public class IncidentController : Controller
    {
        private readonly KtxvinhContext _context;

        public IncidentController(KtxvinhContext context)
        {
            _context = context;
        }

        // =========================================================
        // 1. HIỂN THỊ TRANG BÁO HỎNG
        // =========================================================
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var svId = HttpContext.Session.GetInt32("StudentId");
            if (svId == null) return RedirectToAction("Login", "Access");

            // Kéo thông tin sinh viên + Hợp đồng đang ở + Danh sách báo hỏng cũ để hiển thị
            var student = await _context.Students
                .Include(s => s.Contracts)
                    .ThenInclude(c => c.Room)
                        .ThenInclude(r => r.Building)
                .Include(s => s.Incidents.OrderByDescending(i => i.CreatedDate)) // Lấy thêm lịch sử báo hỏng
                .FirstOrDefaultAsync(s => s.Id == svId);

            return View(student);
        }

        // =========================================================
        // 2. XỬ LÝ FORM GỬI SỰ CỐ TỪ SINH VIÊN (CÓ CHỦ ĐỀ)
        // =========================================================
        [HttpPost]
        public async Task<IActionResult> Index(string subject, string title, string description)
        {
            var svId = HttpContext.Session.GetInt32("StudentId");
            if (svId == null) return RedirectToAction("Login", "Access");

            // Kiểm tra thiếu thông tin (Bao gồm cả Chủ đề)
            if (string.IsNullOrEmpty(subject) || string.IsNullOrEmpty(title) || string.IsNullOrEmpty(description))
            {
                TempData["ErrorMessage"] = "Vui lòng chọn nhóm sự cố và nhập đầy đủ Tiêu đề, Mô tả!";
                return RedirectToAction("Index");
            }

            try
            {
                // Tìm hợp đồng nội trú đang hoạt động (Status == 2)
                var activeContract = await _context.Contracts
                    .Where(c => c.StudentId == svId && c.Status == 2)
                    .OrderByDescending(c => c.StartDate)
                    .FirstOrDefaultAsync();

                if (activeContract == null)
                {
                    TempData["ErrorMessage"] = "Bạn chưa có hợp đồng nội trú chính thức nên không thể báo hỏng thiết bị!";
                    return RedirectToAction("Index");
                }

                // Lưu sự cố vào cơ sở dữ liệu
                var incident = new Incident
                {
                    StudentId = svId.Value,
                    RoomId = activeContract.RoomId,
                    Subject = subject, // ĐÃ THÊM: Lưu nhóm sự cố (Điện/Nước...)
                    Title = title,
                    Description = description,
                    CreatedDate = DateTime.Now,
                    Status = 1 // 1 = Chờ tiếp nhận, 2 = Đang xử lý, 3 = Đã hoàn thành
                };

                _context.Incidents.Add(incident);
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = "Gửi yêu cầu báo hỏng thành công! Kỹ thuật viên sẽ kiểm tra nhóm sự cố [" + subject + "] sớm nhất.";
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = "Lỗi hệ thống: " + ex.Message;
            }

            return RedirectToAction("Index");
        }
    }
}