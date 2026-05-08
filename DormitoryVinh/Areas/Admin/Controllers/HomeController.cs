using DormitoryVinh.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DormitoryVinh.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize] // Bảo mật: Bắt buộc đăng nhập mới được xem Dashboard
    public class HomeController : Controller
    {
        private readonly KtxvinhContext _context;

        public HomeController(KtxvinhContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            // 1. LẤY 5 HỢP ĐỒNG MỚI NHẤT (Sắp xếp theo Ngày tạo)
            var latestContracts = await _context.Contracts
                .Include(h => h.Student)
                .Include(h => h.Room)
                .OrderByDescending(h => h.CreatedDate)
                .Take(5)
                .ToListAsync();

            // 2. LẤY 5 SINH VIÊN MỚI TẠO TÀI KHOẢN
            var latestStudents = await _context.Students
                .OrderByDescending(s => s.CreatedDate)
                .Take(5)
                .ToListAsync();

            // 3. LẤY DỮ LIỆU THỐNG KÊ TỔNG QUAN (Đã thêm điều kiện IsActive cho Phòng)
            ViewBag.TongSoPhong = await _context.Rooms.Where(p => p.IsActive == true).CountAsync();
            ViewBag.TongSinhVien = await _context.Students.CountAsync();

            // Đếm số phòng còn trống (Phòng đang mở & Sức chứa > Số người đang ở)
            ViewBag.PhongTrong = await _context.Rooms
                .Where(p => p.IsActive == true && p.CurrentOccupancy < p.Capacity)
                .CountAsync();

            // 4. LẤY DỮ LIỆU SỰ CỐ KTX (Tiện ích siêu VIP cho BQL)
            // Đếm các sự cố có Status = 1 (Chờ xử lý)
            ViewBag.SuCoChoXuLy = await _context.Incidents.Where(i => i.Status == 1).CountAsync();

            // Gửi dữ liệu sang View
            ViewBag.LatestHopDongs = latestContracts;
            ViewBag.LatestSinhViens = latestStudents;

            return View();
        }
    }
}