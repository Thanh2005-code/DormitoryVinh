using DormitoryVinh.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace DormitoryVinh.Areas.Admin.Controllers
{
    [Area("Admin")]
    // Phân quyền: Chỉ Admin, Trưởng BQL và Cán bộ Quản lý Hợp đồng mới được vào
    [Authorize(Roles = "Admin,TruongBQL,QuanLyHopDong")]
    public class ContractController : Controller
    {
        private readonly KtxvinhContext _context;

        public ContractController(KtxvinhContext context)
        {
            _context = context;
        }

        // --- 1. DANH SÁCH HỢP ĐỒNG / ĐƠN ĐĂNG KÝ ---
        public async Task<IActionResult> Index()
        {
            var hopDongs = await _context.Contracts
                .Include(h => h.Student)
                .Include(h => h.Room)
                .OrderByDescending(h => h.CreatedDate) // Xếp theo ngày tạo mới nhất lên đầu
                .ToListAsync();

            return View(hopDongs);
        }

        // --- 2. TẠO MỚI HỢP ĐỒNG (GET) ---
        [HttpGet]
        public IActionResult Create()
        {
            ViewBag.SinhViens = new SelectList(_context.Students.ToList(), "Id", "FullName");

            // Lọc các phòng chưa đầy và dùng đúng thuộc tính RoomNumber
            var phongTrong = _context.Rooms.Where(p => p.IsActive == true && p.CurrentOccupancy < p.Capacity).ToList();
            ViewBag.Phongs = new SelectList(phongTrong, "Id", "RoomNumber");

            return View();
        }

        // --- 2. TẠO MỚI HỢP ĐỒNG (POST) ---
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Contract hopDong)
        {
            // Gỡ bẫy ModelState cho các thuộc tính liên kết
            ModelState.Remove("Student");
            ModelState.Remove("Room");
            ModelState.Remove("ContractCode");

            if (ModelState.IsValid)
            {
                // 1. Sinh mã hợp đồng tự động (VD: HD001)
                var lastHopDong = await _context.Contracts.OrderByDescending(h => h.Id).FirstOrDefaultAsync();
                int nextNumber = (lastHopDong != null) ? lastHopDong.Id + 1 : 1;
                hopDong.ContractCode = "HD" + nextNumber.ToString("D3");

                // 2. Thiết lập các thông số mặc định
                hopDong.CreatedDate = DateTime.Now;
                hopDong.Status = 1; // 0: Chờ duyệt, 1: Đang có hiệu lực, 2: Đã thanh lý

                // 3. Tăng số người đang ở của Phòng lên 1 (DÙNG ĐÚNG RoomId)
                var phong = await _context.Rooms.FindAsync(hopDong.RoomId);
                if (phong != null)
                {
                    phong.CurrentOccupancy += 1;
                    _context.Rooms.Update(phong);
                }

                // 4. Lưu Hợp đồng
                _context.Contracts.Add(hopDong);
                await _context.SaveChangesAsync();

                TempData["Success"] = "Tạo hợp đồng nội trú thành công!";
                return RedirectToAction(nameof(Index));
            }

            // Nếu lỗi, load lại Dropdown VÀ BẮT ĐÚNG GIÁ TRỊ CŨ
            ViewBag.SinhViens = new SelectList(_context.Students.ToList(), "Id", "FullName", hopDong.StudentId);
            ViewBag.Phongs = new SelectList(_context.Rooms.Where(p => p.CurrentOccupancy < p.Capacity).ToList(), "Id", "RoomNumber", hopDong.RoomId);

            return View(hopDong);
        }

        // --- 3. CẬP NHẬT HỢP ĐỒNG (GET) ---
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();

            var hopDong = await _context.Contracts
                .Include(h => h.Student)
                .Include(h => h.Room)
                .FirstOrDefaultAsync(h => h.Id == id);

            if (hopDong == null) return NotFound();

            // Bắt đúng RoomId để dropdown hiện đúng phòng đang ở
            ViewBag.Phongs = new SelectList(_context.Rooms.ToList(), "Id", "RoomNumber", hopDong.RoomId);

            return View(hopDong);
        }

        // --- 3. CẬP NHẬT HỢP ĐỒNG (POST) ---
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Contract hopDong)
        {
            if (id != hopDong.Id) return NotFound();

            ModelState.Remove("Student");
            ModelState.Remove("Room");

            if (ModelState.IsValid)
            {
                var existingHopDong = await _context.Contracts.FirstOrDefaultAsync(h => h.Id == id);
                if (existingHopDong == null) return NotFound();

                // Lưu lại trạng thái CŨ để tí nữa so sánh
                int oldStatus = existingHopDong.Status;

                // Cập nhật thông tin
                existingHopDong.StartDate = hopDong.StartDate;
                existingHopDong.EndDate = hopDong.EndDate;
                existingHopDong.Status = hopDong.Status;
                existingHopDong.Note = hopDong.Note;

                // LOGIC CHUẨN: Nếu chuyển từ "Đang ở" (1) sang "Thanh lý" (2) thì mới giảm số người
                if (oldStatus == 1 && hopDong.Status == 2)
                {
                    var phong = await _context.Rooms.FindAsync(existingHopDong.RoomId); // DÙNG RoomId
                    if (phong != null && phong.CurrentOccupancy > 0)
                    {
                        phong.CurrentOccupancy -= 1;
                        _context.Rooms.Update(phong);
                    }
                }

                await _context.SaveChangesAsync();
                TempData["Success"] = "Cập nhật hợp đồng thành công!";

                return RedirectToAction(nameof(Index));
            }

            ViewBag.Phongs = new SelectList(_context.Rooms.ToList(), "Id", "RoomNumber", hopDong.RoomId);
            return View(hopDong);
        }

        // --- 4. THANH LÝ / XÓA HỢP ĐỒNG (AJAX) ---
        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            var hopDong = await _context.Contracts.FindAsync(id);
            if (hopDong == null)
                return Json(new { success = false, message = "Hợp đồng không tồn tại!" });

            try
            {
                // Giảm số người trong phòng (Nếu hợp đồng đang có hiệu lực)
                if (hopDong.Status == 1)
                {
                    var phong = await _context.Rooms.FindAsync(hopDong.RoomId); // DÙNG RoomId
                    if (phong != null && phong.CurrentOccupancy > 0)
                    {
                        phong.CurrentOccupancy -= 1;
                        _context.Rooms.Update(phong);
                    }
                }

                _context.Contracts.Remove(hopDong);
                await _context.SaveChangesAsync();

                return Json(new { success = true, message = "Đã thanh lý/xóa hợp đồng thành công!" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Có lỗi xảy ra: " + ex.Message });
            }
        }
    }
}