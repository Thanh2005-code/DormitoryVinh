using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using DormitoryVinh.Models; // Giữ nguyên namespace của bạn
using Microsoft.AspNetCore.Http;
using System;
using System.Threading.Tasks;

namespace DormitoryVinh.Controllers
{
    public class DangKyController : Controller
    {
        private readonly KtxvinhContext _context;

        public DangKyController(KtxvinhContext context)
        {
            _context = context;
        }

        // ===================================================================
        // 1. CHỌN PHÒNG (Thay thế cho AddToCart) - Gọi bằng AJAX từ Trang chủ
        // ===================================================================
        [HttpPost]
        public async Task<IActionResult> ChonPhong(int phongId, int soThang = 5) // Mặc định ở 1 kỳ (5 tháng)
        {
            try
            {
                // 1. Kiểm tra đăng nhập
                var svId = HttpContext.Session.GetInt32("SinhVienId");
                if (svId == null)
                {
                    return Json(new { status = false, message = "Bạn cần đăng nhập để đăng ký phòng!", url = "/Access/Login" });
                }

                // 2. Kiểm tra sinh viên này đã có phòng (hoặc đang có đơn chờ duyệt) chưa?
                bool hasRoom = await _context.Contracts
                    .AnyAsync(c => c.StudentId == svId && (c.Status == 1 || c.Status == 2));

                if (hasRoom)
                {
                    return Json(new { status = false, message = "Bạn đã đăng ký phòng hoặc đang nội trú tại KTX rồi, không thể đăng ký thêm!" });
                }

                // 3. Kiểm tra phòng có tồn tại và còn chỗ không?
                var phong = await _context.Rooms.FindAsync(phongId);
                if (phong == null) return Json(new { status = false, message = "Phòng không tồn tại!" });
                if (phong.CurrentOccupancy >= phong.Capacity) return Json(new { status = false, message = "Rất tiếc, phòng này đã hết chỗ!" });

                // 4. Lưu ID Phòng và Số tháng vào Session (Không cần bảng ShoppingCart nữa)
                HttpContext.Session.SetInt32("SelectedPhongId", phongId);
                HttpContext.Session.SetInt32("SoThangDangKy", soThang);

                return Json(new { status = true, message = "Đã chọn phòng! Đang chuyển đến trang làm hợp đồng...", redirectUrl = "/DangKy/Index" });
            }
            catch (Exception ex)
            {
                return Json(new { status = false, message = "Lỗi hệ thống: " + ex.Message });
            }
        }

        // ===================================================================
        // 2. XEM LẠI PHÒNG ĐÃ CHỌN (Thay thế cho trang Giỏ hàng - Cart Index)
        // ===================================================================
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var svId = HttpContext.Session.GetInt32("SinhVienId");
            if (svId == null) return RedirectToAction("Login", "Access");

            var phongId = HttpContext.Session.GetInt32("SelectedPhongId");
            if (phongId == null)
            {
                TempData["Message"] = "Bạn chưa chọn phòng nào để đăng ký.";
                return RedirectToAction("Index", "Home");
            }

            // Lấy thông tin phòng lên để hiển thị
            var phong = await _context.Rooms
                .Include(p => p.Building)
                .FirstOrDefaultAsync(p => p.Id == phongId);

            int soThang = HttpContext.Session.GetInt32("SoThangDangKy") ?? 5;

            // Tính tiền
            ViewBag.SoThang = soThang;
            ViewBag.TienPhong1Thang = phong?.Price;
            ViewBag.TongTien = phong?.Price * soThang;

            return View(phong); // Lát nữa chúng ta sẽ tạo file Views/DangKy/Index.cshtml
        }

        // ===================================================================
        // 3. CẬP NHẬT SỐ THÁNG THUÊ (Thay thế cho UpdateCart)
        // ===================================================================
        [HttpPost]
        public IActionResult CapNhatThoiGian(int soThangMoi)
        {
            if (soThangMoi < 1 || soThangMoi > 12)
            {
                return Json(new { status = false, message = "Số tháng đăng ký phải từ 1 đến 12 tháng." });
            }

            HttpContext.Session.SetInt32("SoThangDangKy", soThangMoi);
            return Json(new { status = true, message = "Đã cập nhật thời gian thuê!" });
        }

        // ===================================================================
        // 4. HỦY CHỌN PHÒNG (Thay thế cho RemoveFromCart)
        // ===================================================================
        [HttpPost]
        public IActionResult HuyChon()
        {
            HttpContext.Session.Remove("SelectedPhongId");
            HttpContext.Session.Remove("SoThangDangKy");
            return Json(new { status = true, message = "Đã hủy đăng ký phòng." });
        }

        // ===================================================================
        // 5. CHUYỂN SANG TRANG XÁC NHẬN (Thay thế cho phần đầu của Checkout)
        // ===================================================================
        [HttpGet]
        public IActionResult Checkout()
        {
            var svId = HttpContext.Session.GetInt32("SinhVienId");
            var phongId = HttpContext.Session.GetInt32("SelectedPhongId");

            if (svId == null) return RedirectToAction("Login", "Access");
            if (phongId == null) return RedirectToAction("Index");

            // Chỉ đơn giản là chuyển hướng sang CheckoutController để xử lý tạo Hợp đồng
            return RedirectToAction("Index", "Checkout");
        }
    }
}