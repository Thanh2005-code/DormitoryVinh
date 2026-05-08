using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using DormitoryVinh.Models;
using Microsoft.AspNetCore.Authorization;

namespace DormitoryVinh.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin,TruongBQL,QuanLyPhong")]
    public class BuildingsController : Controller
    {
        private readonly KtxvinhContext _context;
        private readonly IWebHostEnvironment _webHostEnvironment;

        public BuildingsController(KtxvinhContext context, IWebHostEnvironment webHostEnvironment)
        {
            _context = context;
            _webHostEnvironment = webHostEnvironment;
        }

        // --- 1. INDEX: Danh sách Tòa nhà ---
        public async Task<IActionResult> Index()
        {
            var buildings = await _context.Buildings
                                          .Include(t => t.Rooms) // Kéo theo danh sách phòng để đếm số lượng
                                          .ToListAsync();
            return View(buildings);
        }

        // --- 2. CREATE (GET) - Đã bổ sung hàm bị thiếu ---
        public IActionResult Create()
        {
            return View();
        }

        // --- 2. CREATE (POST) ---
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Building building, IFormFile? ImageFile)
        {
            // Bỏ qua kiểm tra danh sách Phòng vì lúc tạo tòa nhà chưa có phòng nào
            ModelState.Remove("Rooms");

            if (ModelState.IsValid)
            {
                if (ImageFile != null && ImageFile.Length > 0)
                {
                    string uploadPath = Path.Combine(_webHostEnvironment.WebRootPath, "assets", "images", "buildings");
                    if (!Directory.Exists(uploadPath)) Directory.CreateDirectory(uploadPath);

                    string fileName = Guid.NewGuid().ToString() + Path.GetExtension(ImageFile.FileName);
                    using var fileStream = new FileStream(Path.Combine(uploadPath, fileName), FileMode.Create);
                    await ImageFile.CopyToAsync(fileStream);

                    building.ImageUrl = fileName;
                }

                building.IsActive = true;

                _context.Add(building);
                await _context.SaveChangesAsync();

                TempData["Success"] = "Thêm tòa nhà mới thành công!";
                return RedirectToAction(nameof(Index));
            }
            return View(building);
        }

        // --- 3. EDIT (GET) ---
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();

            var building = await _context.Buildings.FindAsync(id);
            if (building == null) return NotFound();

            return View(building);
        }

        // --- 3. EDIT (POST) ---
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Building model, IFormFile? ImageFile)
        {
            if (id != model.Id) return NotFound();

            ModelState.Remove("Rooms");

            if (ModelState.IsValid)
            {
                var existingBuilding = await _context.Buildings.AsNoTracking().FirstOrDefaultAsync(t => t.Id == id);
                if (existingBuilding == null) return NotFound();

                // Cập nhật text
                existingBuilding.Name = model.Name;
                existingBuilding.Description = model.Description; // Cập nhật thêm các trường nếu có
                existingBuilding.IsActive = model.IsActive;

                // Xử lý upload ảnh mới VÀ DỌN ẢNH CŨ
                if (ImageFile != null && ImageFile.Length > 0)
                {
                    string uploadPath = Path.Combine(_webHostEnvironment.WebRootPath, "assets", "images", "buildings");
                    if (!Directory.Exists(uploadPath)) Directory.CreateDirectory(uploadPath);

                    // Xóa ảnh cũ
                    if (!string.IsNullOrEmpty(existingBuilding.ImageUrl))
                    {
                        string oldFilePath = Path.Combine(uploadPath, existingBuilding.ImageUrl);
                        if (System.IO.File.Exists(oldFilePath)) System.IO.File.Delete(oldFilePath);
                    }

                    // Lưu ảnh mới
                    string fileName = Guid.NewGuid().ToString() + Path.GetExtension(ImageFile.FileName);
                    using var fileStream = new FileStream(Path.Combine(uploadPath, fileName), FileMode.Create);
                    await ImageFile.CopyToAsync(fileStream);

                    existingBuilding.ImageUrl = fileName;
                }

                _context.Update(existingBuilding);
                await _context.SaveChangesAsync();

                TempData["Success"] = "Cập nhật thông tin tòa nhà thành công!";
                return RedirectToAction(nameof(Index));
            }
            return View(model);
        }

        // --- 4. TOGGLE STATUS: Khóa/Mở Tòa nhà ---
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleStatus(int id)
        {
            var building = await _context.Buildings.FindAsync(id);
            if (building != null)
            {
                building.IsActive = !building.IsActive;
                _context.Buildings.Update(building);
                await _context.SaveChangesAsync();

                TempData["Success"] = building.IsActive ? "Đã mở lại hoạt động tòa nhà!" : "Đã tạm ngưng hoạt động tòa nhà!";
            }
            return RedirectToAction(nameof(Index));
        }
    }
}