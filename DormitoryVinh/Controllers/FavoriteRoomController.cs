using Microsoft.AspNetCore.Mvc;
using DormitoryVinh.Models; // Giữ nguyên namespace
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Http;
using System.Linq;
using System.Threading.Tasks;
using System;

namespace DormitoryVinh.Controllers
{
    public class PhongYeuThichController : Controller
    {
        private readonly KtxvinhContext _context;

        public PhongYeuThichController(KtxvinhContext context)
        {
            _context = context;
        }

        // =========================================================
        // 1. TRANG XEM DANH SÁCH PHÒNG ĐÃ LƯU (THÊM MỚI)
        // =========================================================
        // Bổ sung thêm hàm Index để sinh viên có chỗ xem lại các phòng đã thả tim
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var svId = HttpContext.Session.GetInt32("SinhVienId");
            if (svId == null) return RedirectToAction("Login", "Access");

            // Kéo danh sách phòng yêu thích, kèm thông tin Phòng và Tòa Nhà
            var danhSachLuu = await _context.FavoriteRooms
                .Include(w => w.Room)
                    .ThenInclude(p => p.Building)
                .Where(w => w.Id == svId)
                .OrderByDescending(w => w.CreatedDate)
                .ToListAsync();

            return View(danhSachLuu); // Lát nữa có thể tạo View Views/PhongYeuThich/Index.cshtml
        }

        // =========================================================
        // 2. THÊM / XÓA PHÒNG KHỎI DANH SÁCH YÊU THÍCH (Dùng cho AJAX)
        // =========================================================
        [HttpPost]
        public async Task<IActionResult> ToggleWishlist(int phongId)
        {
            try
            {
                var svId = HttpContext.Session.GetInt32("SinhVienId");
                if (svId == null)
                {
                    return Json(new { status = false, message = "Bạn cần đăng nhập để lưu phòng!" });
                }

                // Kiểm tra xem phòng này đã được thả tim chưa
                var existingItem = await _context.FavoriteRooms
                    .FirstOrDefaultAsync(w => w.Id == svId && w.Id == phongId);

                bool isAdded = false;

                if (existingItem != null)
                {
                    // Nếu có rồi -> Hủy lưu (Bỏ tim)
                    _context.FavoriteRooms.Remove(existingItem);
                    isAdded = false;
                }
                else
                {
                    // Nếu chưa có -> Thêm vào danh sách (Thả tim)
                    var newItem = new FavoriteRoom
                    {
                        Id = svId.Value,
                        RoomId = phongId,
                        CreatedDate = DateTime.Now
                    };
                    _context.FavoriteRooms.Add(newItem);
                    isAdded = true;
                }

                await _context.SaveChangesAsync();

                // Đếm lại tổng số phòng đang lưu để cập nhật số hiển thị trên biểu tượng trái tim ở góc màn hình
                var count = await _context.FavoriteRooms.CountAsync(w => w.Id == svId);

                return Json(new
                {
                    status = true,
                    isAdded = isAdded,
                    newCount = count,
                    message = isAdded ? "Đã lưu phòng vào danh sách quan tâm!" : "Đã bỏ lưu phòng!"
                });
            }
            catch (Exception)
            {
                return Json(new { status = false, message = "Lỗi hệ thống khi lưu phòng!" });
            }
        }
    }
}