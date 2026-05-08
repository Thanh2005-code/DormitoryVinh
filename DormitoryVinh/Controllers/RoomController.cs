using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using DormitoryVinh.Models; // Giữ nguyên namespace
using System.Linq;
using System.Threading.Tasks;

namespace DormitoryVinh.Controllers
{
    [Route("Phong")]
    public class RoomController : Controller
    {
        private readonly KtxvinhContext _context;

        public RoomController(KtxvinhContext context)
        {
            _context = context;
        }

        // ===================== 1. XEM CHI TIẾT PHÒNG =====================
        [Route("Details/{id:int}")]
        public async Task<IActionResult> Details(int id)
        {
            var phong = await _context.Rooms
                .Include(p => p.Building) // Lấy thông tin Khu nhà
                                        // Nếu sau này bạn có bảng PhongImages (Ảnh phòng), hãy Include ở đây
                .FirstOrDefaultAsync(p => p.Id == id);

            if (phong == null) return NotFound();

            // Tính năng "Related Products" biến thành "Gợi ý phòng lân cận"
            var phongLienQuan = await _context.Rooms
                .Include(p => p.Building)
                .Where(p => p.Id == phong.Id && p.Id != id) // Cùng dãy nhà nhưng khác phòng hiện tại
                .Take(4) // Gợi ý 4 phòng
                .ToListAsync();

            ViewBag.PhongLienQuan = phongLienQuan;

            return View(phong);
        }

        // ===================== 2. LỌC PHÒNG THEO DÃY NHÀ (Thay cho ByCategory) =====================
        [Route("KhuVuc/{id:int}")]
        public async Task<IActionResult> TheoKhuVuc(int id)
        {
            var phongs = await _context.Rooms
                .Include(p => p.Building)
                .Where(p => p.Id == id)
                .ToListAsync();

            var toaNha = await _context.Buildings.FindAsync(id);
            ViewBag.CategoryName = toaNha != null ? $"Danh sách phòng thuộc {toaNha.Name}" : "Khu vực không xác định";
            ViewBag.ToaNhaId = id;

            // Dùng lại View Index của thư mục Home để tái sử dụng giao diện
            return View("~/Views/Home/Index.cshtml", phongs);
        }

        // ===================== 3. TÌM KIẾM PHÒNG (Nâng cấp từ code cũ) =====================
        [HttpGet("Search")]
        public async Task<IActionResult> Search(string keyword)
        {
            if (string.IsNullOrEmpty(keyword))
            {
                return RedirectToAction("Index", "Home");
            }

            var phongs = await _context.Rooms
                .Include(p => p.Building)
                .Where(p =>
                    p.RoomNumber.Contains(keyword) || // Tìm theo Số phòng (VD: "101")
                    p.Building.Name.Contains(keyword) // Tìm theo Dãy nhà (VD: "Khu A")
                )
                .OrderBy(p => p.Building.Name).ThenBy(p => p.RoomNumber)
                .ToListAsync();

            ViewBag.Keyword = keyword;
            ViewBag.CategoryName = $"Kết quả tìm kiếm cho: '{keyword}'";
            ViewBag.IsFiltering = true;

            // Dùng lại View Index của thư mục Home
            return View("~/Views/Home/Index.cshtml", phongs);
        }
    }
}