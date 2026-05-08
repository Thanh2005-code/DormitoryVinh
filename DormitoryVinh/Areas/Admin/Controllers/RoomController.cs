using DormitoryVinh.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace DormitoryVinh.Areas.Admin.Controllers
{
    [Area("Admin")]
    // Phân quyền: Chỉ Admin, Trưởng BQL và Cán bộ Quản lý Phòng mới được vào
    [Authorize(Roles = "Admin,TruongBQL,QuanLyPhong")]
    public class RoomController : Controller
    {
        private readonly KtxvinhContext _context;
        private readonly IWebHostEnvironment _webHostEnvironment;

        public RoomController(KtxvinhContext context, IWebHostEnvironment webHostEnvironment)
        {
            _context = context;
            _webHostEnvironment = webHostEnvironment;
        }

        // --- 1. INDEX: DANH SÁCH PHÒNG ---
        public async Task<IActionResult> Index()
        {
            // Lấy danh sách phòng kèm theo thông tin Tòa nhà mà nó thuộc về
            var rooms = await _context.Rooms
                .Include(p => p.Building)
                .OrderBy(p => p.Building != null ? p.Building.Name : "") // Tránh lỗi null Name
                .ThenBy(p => p.RoomNumber) // Sắp xếp gọn gàng theo Tòa -> Số phòng
                .ToListAsync();

            return View(rooms);
        }

        // --- 2. CREATE: THÊM PHÒNG (GET) ---
        public IActionResult Create()
        {
            // Dùng BuildingId và hiển thị Name chuẩn tiếng Anh
            ViewBag.BuildingId = new SelectList(_context.Buildings.Where(t => t.IsActive == true), "Id", "Name");
            return View();
        }

        // --- 2. CREATE: THÊM PHÒNG (POST) ---
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Room room, IFormFile? ImageFile)
        {
            // Gỡ bẫy ModelState cho các thuộc tính liên kết
            ModelState.Remove("Building");
            ModelState.Remove("Contracts");
            ModelState.Remove("FavoriteRooms");
            ModelState.Remove("Incidents");
            ModelState.Remove("RoomReviews");

            if (ModelState.IsValid)
            {
                // Kiểm tra trùng số phòng trong CÙNG 1 TÒA NHÀ
                bool isExist = await _context.Rooms.AnyAsync(p => p.RoomNumber == room.RoomNumber && p.BuildingId == room.BuildingId);
                if (isExist)
                {
                    ModelState.AddModelError("RoomNumber", "Số phòng này đã tồn tại trong Tòa nhà đã chọn!");
                    ViewBag.BuildingId = new SelectList(_context.Buildings.Where(t => t.IsActive == true), "Id", "Name", room.BuildingId);
                    return View(room);
                }

                // Xử lý upload ảnh (nếu có)
                if (ImageFile != null && ImageFile.Length > 0)
                {
                    var fileName = Guid.NewGuid().ToString() + Path.GetExtension(ImageFile.FileName);
                    var uploads = Path.Combine(_webHostEnvironment.WebRootPath, "assets", "images", "rooms");

                    if (!Directory.Exists(uploads)) Directory.CreateDirectory(uploads);

                    var filePath = Path.Combine(uploads, fileName);
                    using (var stream = new FileStream(filePath, FileMode.Create))
                    {
                        await ImageFile.CopyToAsync(stream);
                    }
                    room.ImageUrl = fileName;
                }

                // Cài đặt mặc định
                room.CurrentOccupancy = 0; // Mới tạo thì chưa có ai ở
                room.IsActive = true;

                _context.Add(room);
                await _context.SaveChangesAsync();

                TempData["Success"] = "Thêm phòng mới thành công!";
                return RedirectToAction(nameof(Index));
            }

            // Fix lỗi truyền ID nhầm (Dùng BuildingId)
            ViewBag.BuildingId = new SelectList(_context.Buildings.Where(t => t.IsActive == true), "Id", "Name", room.BuildingId);
            return View(room);
        }

        // --- 3. EDIT: SỬA THÔNG TIN PHÒNG (GET) ---
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();

            var room = await _context.Rooms.FindAsync(id);
            if (room == null) return NotFound();

            ViewBag.BuildingId = new SelectList(_context.Buildings.Where(t => t.IsActive == true), "Id", "Name", room.BuildingId);
            return View(room);
        }

        // --- 3. EDIT: SỬA THÔNG TIN PHÒNG (POST) ---
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Room room, IFormFile? ImageFile)
        {
            if (id != room.Id) return NotFound();

            // Gỡ bẫy ModelState
            ModelState.Remove("Building");
            ModelState.Remove("Contracts");
            ModelState.Remove("FavoriteRooms");
            ModelState.Remove("Incidents");
            ModelState.Remove("RoomReviews");

            if (ModelState.IsValid)
            {
                try
                {
                    var existingRoom = await _context.Rooms.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id);
                    if (existingRoom == null) return NotFound();

                    // Kiểm tra xem số phòng mới nhập vào có bị trùng với phòng KHÁC trong cùng tòa nhà không
                    bool isExist = await _context.Rooms.AnyAsync(p => p.RoomNumber == room.RoomNumber && p.BuildingId == room.BuildingId && p.Id != room.Id);
                    if (isExist)
                    {
                        ModelState.AddModelError("RoomNumber", "Số phòng này đã tồn tại trong Tòa nhà đã chọn!");
                        ViewBag.BuildingId = new SelectList(_context.Buildings.Where(t => t.IsActive == true), "Id", "Name", room.BuildingId);
                        return View(room);
                    }

                    // Xử lý ảnh mới VÀ DỌN ẢNH CŨ
                    if (ImageFile != null && ImageFile.Length > 0)
                    {
                        var uploads = Path.Combine(_webHostEnvironment.WebRootPath, "assets", "images", "rooms");
                        if (!Directory.Exists(uploads)) Directory.CreateDirectory(uploads);

                        // Xóa ảnh cũ
                        if (!string.IsNullOrEmpty(existingRoom.ImageUrl))
                        {
                            string oldFilePath = Path.Combine(uploads, existingRoom.ImageUrl);
                            if (System.IO.File.Exists(oldFilePath)) System.IO.File.Delete(oldFilePath);
                        }

                        // Lưu ảnh mới
                        var fileName = Guid.NewGuid().ToString() + Path.GetExtension(ImageFile.FileName);
                        var filePath = Path.Combine(uploads, fileName);
                        using (var stream = new FileStream(filePath, FileMode.Create))
                        {
                            await ImageFile.CopyToAsync(stream);
                        }
                        room.ImageUrl = fileName;
                    }
                    else
                    {
                        room.ImageUrl = existingRoom.ImageUrl; // Giữ ảnh cũ
                    }

                    // Bảo toàn số người đang ở (Không cho sửa bằng tay để tránh sai lệch)
                    room.CurrentOccupancy = existingRoom.CurrentOccupancy;

                    _context.Update(room);
                    await _context.SaveChangesAsync();

                    TempData["Success"] = "Cập nhật thông tin phòng thành công!";
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!_context.Rooms.Any(e => e.Id == id)) return NotFound();
                    else throw;
                }
                return RedirectToAction(nameof(Index));
            }

            ViewBag.BuildingId = new SelectList(_context.Buildings.Where(t => t.IsActive == true), "Id", "Name", room.BuildingId);
            return View(room);
        }

        // --- 4. KHÓA / MỞ KHÓA PHÒNG (Thay thế Xóa cứng) ---
        [HttpPost]
        public async Task<IActionResult> ToggleStatus(int id)
        {
            var room = await _context.Rooms.FindAsync(id);
            if (room == null)
                return Json(new { success = false, message = "Phòng không tồn tại!" });

            // Logic xịn xò của bạn: Không cho phép khóa phòng nếu đang có sinh viên ở
            if (room.IsActive == true && room.CurrentOccupancy > 0)
            {
                return Json(new { success = false, message = "Không thể khóa phòng đang có sinh viên lưu trú!" });
            }

            try
            {
                room.IsActive = !room.IsActive;
                _context.Update(room);
                await _context.SaveChangesAsync();

                string msg = room.IsActive == true ? "Đã mở lại phòng!" : "Đã khóa phòng thành công!";
                return Json(new { success = true, message = msg });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Lỗi hệ thống: " + ex.Message });
            }
        }
    }
}