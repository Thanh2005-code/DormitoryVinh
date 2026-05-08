using DormitoryVinh.Models; // Giữ nguyên namespace Models của bạn
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System; // Cần dùng cho Guid.NewGuid()
using System.Linq;
using System.Threading.Tasks;

namespace DormitoryVinh.Controllers
{
    // Đổi Base Route thành "KhuVuc" => URL hiển thị sẽ là: /KhuVuc/
    [Route("KhuVuc")]
    public class ToaNhaController : Controller
    {
        private readonly KtxvinhContext _context;

        public ToaNhaController(KtxvinhContext context)
        {
            _context = context;
        }

        // ===================== 1. DANH SÁCH TÒA NHÀ =====================
        // URL: /KhuVuc
        [Route("")]
        public async Task<IActionResult> Index()
        {
            // Lấy danh sách tòa nhà kèm theo các phòng bên trong để đếm số lượng
            var Buildings = await _context.Buildings
                .Include(t => t.Rooms)
                .OrderBy(t => t.Name)
                .AsNoTracking()
                .ToListAsync();

            return View(Buildings);
        }

        // ===================== 2. CHI TIẾT TÒA NHÀ & DANH SÁCH PHÒNG =====================
        // URL: /KhuVuc/Details/1
        [Route("Details/{id}")]
        public async Task<IActionResult> Details(int? id)
        {
            if (id == null) return NotFound();

            // 1. Tải thông tin Tòa nhà -> kèm theo toàn bộ Phòng thuộc tòa nhà đó
            // Code mới gọn hơn rất nhiều vì quan hệ Tòa Nhà - Phòng là 1-N trực tiếp, 
            // không qua bảng trung gian rườm rà như Sách - Tác giả
            var toaNha = await _context.Buildings
                .Include(t => t.Rooms)
                .AsNoTracking()
                .FirstOrDefaultAsync(m => m.Id == id);

            if (toaNha == null)
            {
                return NotFound();
            }

            // 2. Tải các Tòa nhà khác (Gợi ý khu vực lân cận)
            ViewBag.OtherBuildings = await _context.Buildings
                .Where(t => t.Id != toaNha.Id) // Tránh lặp lại tòa nhà đang xem
                .OrderBy(t => Guid.NewGuid())  // Random ngẫu nhiên
                .Take(4)                       // Lấy 4 khu vực
                .ToListAsync();

            return View(toaNha);
        }
    }
}