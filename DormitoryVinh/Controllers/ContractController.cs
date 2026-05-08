using DormitoryVinh.Models; // Giữ nguyên namespace
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Threading.Tasks;

namespace DormitoryVinh.Controllers
{
    public class HopDongController : Controller
    {
        private readonly KtxvinhContext _context;

        public HopDongController(KtxvinhContext context)
        {
            _context = context;
        }

        // =========================================================
        // 1. LỊCH SỬ THUÊ PHÒNG (Thay thế cho Lịch sử đơn hàng)
        // =========================================================
        public async Task<IActionResult> History()
        {
            var svId = HttpContext.Session.GetInt32("SinhVienId");
            if (svId == null) return RedirectToAction("Login", "Access");

            // Lấy danh sách tất cả các hợp đồng/lượt đăng ký phòng của sinh viên này
            var hopDongs = await _context.Contracts
                .Where(x => x.Id == svId)
                .Include(h => h.Room)           // Kéo thông tin Phòng
                    .ThenInclude(p => p.Building)  // Kéo luôn thông tin Tòa nhà (Khu A, Khu B...)
                .OrderByDescending(x => x.StartDate)
                .ToListAsync();

            return View(hopDongs); // Lát nữa sẽ tạo View Views/HopDong/History.cshtml
        }

        // =========================================================
        // 2. CHI TIẾT HỢP ĐỒNG & HÓA ĐƠN THÁNG (Thay cho Chi tiết đơn hàng)
        // =========================================================
        public async Task<IActionResult> Details(int id)
        {
            var svId = HttpContext.Session.GetInt32("SinhVienId");
            if (svId == null) return RedirectToAction("Login", "Access");

            // 1. Lấy thông tin chi tiết của Hợp đồng đó
            var hopDong = await _context.Contracts
                .Include(h => h.Student) // Lấy thông tin sinh viên đứng tên
                .Include(h => h.Room)
                    .ThenInclude(p => p.Building)
                .FirstOrDefaultAsync(h => h.Id == id && h.Id == svId);

            if (hopDong == null) return NotFound();

            // 2. MỞ RỘNG: Lấy thêm danh sách Hóa Đơn (Tiền phòng, điện, nước) của phòng này
            // Tính năng này thay thế cho OrderDetails, giúp sinh viên xem các tháng đã đóng tiền chưa
            ViewBag.DanhSachHoaDon = await _context.Contracts
                .Where(hd => hd.Id == hopDong.Id)
                .OrderByDescending(hd => hd.CreatedDate)
                .ToListAsync();

            return View(hopDong); // Lát nữa sẽ tạo View Views/HopDong/Details.cshtml
        }
    }
}