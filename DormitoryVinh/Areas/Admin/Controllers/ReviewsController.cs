using DormitoryVinh.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Threading.Tasks; // Bổ sung thư viện Task

namespace DormitoryVinh.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin,TruongBQL,ReviewManager")]
    public class ReviewsController : Controller
    {
        private readonly KtxvinhContext _context;

        public ReviewsController(KtxvinhContext context)
        {
            _context = context;
        }

        // GET: Admin/Reviews
        // Nâng cấp lên Async
        public async Task<IActionResult> Index()
        {
            // Truyền thẳng danh sách Đánh giá phòng sang View
            var roomReviews = await _context.RoomReviews
                .Include(r => r.Room)
                .Include(r => r.Student) // BỔ SUNG: Kéo thêm thông tin Sinh viên đã đánh giá
                .OrderByDescending(x => x.CreatedDate)
                .ToListAsync(); // Dùng ToListAsync()

            return View(roomReviews);
        }

        // ==========================
        // QUẢN LÝ ĐÁNH GIÁ PHÒNG KTX
        // ==========================

        [HttpPost]
        public async Task<IActionResult> ToggleRoomReview(int id)
        {
            var review = await _context.RoomReviews.FindAsync(id); // Dùng FindAsync()
            if (review == null) return NotFound();

            review.IsActive = !review.IsActive; // Đảo trạng thái Ẩn/Hiện
            await _context.SaveChangesAsync(); // Dùng SaveChangesAsync()

            TempData["Success"] = "Đã thay đổi trạng thái hiển thị của đánh giá!";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public async Task<IActionResult> DeleteRoomReview(int id)
        {
            var review = await _context.RoomReviews.FindAsync(id);
            if (review == null) return NotFound();

            _context.RoomReviews.Remove(review);
            await _context.SaveChangesAsync();

            TempData["Success"] = "Đã xóa vĩnh viễn đánh giá phòng!";
            return RedirectToAction(nameof(Index));
        }
    }
}