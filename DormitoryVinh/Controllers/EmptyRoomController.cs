using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using DormitoryVinh.Models; // Giữ nguyên namespace Models của bạn
using System.Linq;
using System.Threading.Tasks;

namespace DormitoryVinh.Controllers
{
    // Đường dẫn trên trình duyệt sẽ là: localhost/phong-trong
    [Route("phong-trong")]
    [Route("PhongTrong")]
    public class PhongTrongController : Controller
    {
        // LƯU Ý: Nếu Context của bạn tên khác, hãy đổi chữ KtxvinhContext lại nhé
        private readonly KtxvinhContext _context;

        public PhongTrongController(KtxvinhContext context)
        {
            _context = context;
        }

        [HttpGet("")]
        public async Task<IActionResult> Index()
        {
            // Lấy danh sách phòng kèm theo thông tin Khu/Tòa nhà
            var phongQuery = _context.Rooms
                .Include(p => p.Building)
                .AsQueryable();

            // 1. LỌC: Chỉ lấy những phòng CÒN TRỐNG (Số người đang ở < Sức chứa)
            phongQuery = phongQuery
                .Where(p => p.CurrentOccupancy < p.Capacity)
            // 2. SẮP XẾP: Phòng nào còn trống nhiều chỗ nhất thì đẩy lên đầu tiên
                .OrderByDescending(p => (p.Capacity - p.CurrentOccupancy));

            // 3. GIỚI HẠN: Lấy Top 20 phòng để gợi ý cho sinh viên
            var result = await phongQuery.Take(20).ToListAsync();

            // 4. Đặt tiêu đề hiển thị trên giao diện
            ViewBag.CategoryName = "Các Phòng Đang Trống Chỗ";
            ViewBag.IsFiltering = true; // Bật cờ này để View Index biết là đang lọc danh sách

            // 5. Trả về View danh sách
            // Thay vì trả về Genre/Index (Thể loại sách), chúng ta tái sử dụng luôn 
            // cái giao diện Home/Index tuyệt đẹp mà chúng ta vừa sửa lúc nãy!
            return View("~/Views/Home/Index.cshtml", result);
        }
    }
}