using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using DormitoryVinh.Models; // Giữ nguyên namespace Models của bạn
using System.Linq;
using System.Threading.Tasks;

namespace DormitoryVinh.Controllers
{
    // Đặt Route gốc cho Controller này là "Phong"
    // Khi gõ localhost/Phong nó sẽ vào đây
    [Route("Phong")]
    public class PhongController : Controller
    {
        private readonly KtxvinhContext _context;

        public PhongController(KtxvinhContext context)
        {
            _context = context;
        }

        // =========================================================
        // 1. XEM DANH SÁCH PHÒNG THEO LOẠI (SỨC CHỨA)
        // =========================================================
        // URL: localhost/Phong/Loai/4 (Xem phòng 4 người)
        // Hoặc: localhost/Phong (Xem tất cả)
        [HttpGet("Loai/{sucChua?}")]
        [HttpGet("")]
        public async Task<IActionResult> Index(int? sucChua)
        {
            // Kéo dữ liệu Phòng và thông tin Tòa Nhà tương ứng
            var phongs = _context.Rooms
                .Include(p => p.Building)
                .AsQueryable();

            if (sucChua.HasValue)
            {
                // Lọc phòng theo sức chứa (Ví dụ: Phòng 4 giường, 6 giường)
                phongs = phongs.Where(p => p.Capacity == sucChua.Value);
                ViewBag.CategoryName = $"Phòng Tiêu Chuẩn {sucChua.Value} Người";
            }
            else
            {
                ViewBag.CategoryName = "Tất cả phòng nội trú";
            }

            // Có thể tái sử dụng View của Home/Index để hiển thị cho đẹp
            return View("~/Views/Home/Index.cshtml", await phongs.ToListAsync());
        }

        // =========================================================
        // 2. XEM CHI TIẾT 1 CĂN PHÒNG
        // =========================================================
        // URL: localhost/Phong/Details/5
        [HttpGet("Details/{id}")]
        public async Task<IActionResult> Details(int id)
        {
            // Lấy chi tiết 1 phòng cụ thể
            var phong = await _context.Rooms
                .Include(p => p.Building)
                .FirstOrDefaultAsync(p => p.Id == id);

            if (phong == null) return NotFound();

            // Lấy danh sách các phòng khác CÙNG DÃY NHÀ để gợi ý thêm cho sinh viên
            ViewBag.PhongLienQuan = await _context.Rooms
                .Include(p => p.Building)
                .Where(p => p.Id == phong.Id && p.Id != phong.Id)
                .Take(4) // Gợi ý 4 phòng lân cận
                .ToListAsync();

            return View(phong); // Lát nữa sẽ tạo file Views/Phong/Details.cshtml
        }
    }
}