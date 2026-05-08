using System.Diagnostics;
using DormitoryVinh.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;

namespace DormitoryVinh.Controllers
{
    public class HomeController : Controller
    {
        private readonly KtxvinhContext _context;
        private readonly ILogger<HomeController> _logger;

        public HomeController(KtxvinhContext context, ILogger<HomeController> logger)
        {
            _context = context;
            _logger = logger;
        }

        // =========================================================
        // 1. TRANG CHỦ & BỘ LỌC PHÒNG KTX
        // =========================================================
        public async Task<IActionResult> Index(string keyword, int? toaNhaId, int? sucChua, string sortOrder, decimal? minPrice, decimal? maxPrice)
        {
            // --- 1. DỮ LIỆU ĐỔ RA SIDEBAR ---
            ViewBag.Buildings = await _context.Buildings.Where(b => b.IsActive == true).ToListAsync();

            // --- 2. XỬ LÝ TRUY VẤN LỌC ---
            var query = _context.Rooms
                .Include(p => p.Building)
                .AsQueryable();

            // Lọc theo từ khóa (Số phòng hoặc Tên tòa nhà)
            if (!string.IsNullOrEmpty(keyword))
            {
                string k = keyword.ToLower();
                query = query.Where(p => p.RoomNumber.ToLower().Contains(k) || p.Building.Name.ToLower().Contains(k));
            }

            // FIX LỖI: Lọc theo Tòa nhà (Phải so sánh với BuildingId của Phòng)
            if (toaNhaId.HasValue)
            {
                query = query.Where(p => p.BuildingId == toaNhaId.Value);
            }

            // Lọc theo Sức chứa
            if (sucChua.HasValue)
            {
                query = query.Where(p => p.Capacity == sucChua.Value);
            }

            // Lọc theo Giá phòng
            if (minPrice.HasValue) query = query.Where(p => p.Price >= minPrice.Value);
            if (maxPrice.HasValue) query = query.Where(p => p.Price <= maxPrice.Value);

            // SẮP XẾP
            switch (sortOrder)
            {
                case "price_asc":
                    query = query.OrderBy(p => p.Price);
                    break;
                case "price_desc":
                    query = query.OrderByDescending(p => p.Price);
                    break;
                default:
                    // Mặc định: Hiện các phòng còn nhiều chỗ trống lên trước
                    query = query.OrderByDescending(p => (p.Capacity - (p.CurrentOccupancy)));
                    break;
            }

            // --- 3. GIỮ TRẠNG THÁI FILTER TRÊN GIAO DIỆN ---
            ViewBag.CurrentKeyword = keyword;
            ViewBag.CurrentToaNha = toaNhaId;
            ViewBag.CurrentSucChua = sucChua;
            ViewBag.CurrentSort = sortOrder;
            ViewBag.MinPrice = minPrice;
            ViewBag.MaxPrice = maxPrice;

            var phongs = await query.ToListAsync();
            return View(phongs);
        }

        // =========================================================
        // 2. TRANG GIỚI THIỆU (ABOUT) - FIX LỖI 404 MENU
        // =========================================================
        public IActionResult About()
        {
            return View();
        }

        // =========================================================
        // 3. CÁC TRANG MẶC ĐỊNH KHÁC
        // =========================================================
        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}