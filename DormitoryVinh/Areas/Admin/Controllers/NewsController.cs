using DormitoryVinh.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DormitoryVinh.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin,TruongBQL,PostManager")]
    public class NewsController : Controller
    {
        private readonly KtxvinhContext _context;
        private readonly IWebHostEnvironment _env;

        public NewsController(KtxvinhContext context, IWebHostEnvironment env)
        {
            _context = context;
            _env = env;
        }

        // ===================== INDEX: DANH SÁCH TIN TỨC =====================
        public async Task<IActionResult> Index()
        {
            var news = await _context.News
                .OrderByDescending(x => x.CreatedDate)
                .ToListAsync();

            return View(news);
        }

        // ===================== CREATE (GET) =====================
        public IActionResult Create()
        {
            return View();
        }

        // ===================== CREATE (POST) =====================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(News news, IFormFile? imageFile)
        {
            // Bỏ qua kiểm tra các trường mà người dùng không nhập trên form (EF Core tự sinh)
            ModelState.Remove("Account");
            ModelState.Remove("NewsComments");

            if (ModelState.IsValid)
            {
                // Xử lý Upload ảnh đại diện
                if (imageFile != null && imageFile.Length > 0)
                {
                    string uploadPath = Path.Combine(_env.WebRootPath, "assets", "images", "news");
                    if (!Directory.Exists(uploadPath)) Directory.CreateDirectory(uploadPath);

                    string fileName = Guid.NewGuid() + Path.GetExtension(imageFile.FileName);
                    string filePath = Path.Combine(uploadPath, fileName);

                    using var stream = new FileStream(filePath, FileMode.Create);
                    await imageFile.CopyToAsync(stream);

                    news.ImageUrl = fileName;
                }

                // Cài đặt các thông số mặc định hệ thống
                news.CreatedDate = DateTime.Now;
                news.ViewsCount = 0;
                news.IsActive = news.IsActive ?? true;
                news.IsFeatured = news.IsFeatured ?? false;

                // Lấy ID của nhân viên đang đăng nhập (Admin) để gán làm người đăng bài
                var accountId = HttpContext.Session.GetInt32("AccountId");
                if (accountId != null)
                {
                    news.AccountId = accountId;
                }

                _context.News.Add(news);
                await _context.SaveChangesAsync();

                TempData["Success"] = "Đăng bản tin thông báo thành công!";
                return RedirectToAction(nameof(Index));
            }

            return View(news);
        }

        // ===================== EDIT (GET) =====================
        public async Task<IActionResult> Edit(int id)
        {
            var news = await _context.News.FindAsync(id);
            if (news == null) return NotFound();

            return View(news);
        }

        // ===================== EDIT (POST) =====================
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, News model, IFormFile? imageFile)
        {
            if (id != model.Id) return NotFound();

            // Bỏ qua kiểm tra các trường navigation property
            ModelState.Remove("Account");
            ModelState.Remove("NewsComments");

            if (ModelState.IsValid)
            {
                var existingNews = await _context.News.FindAsync(id);
                if (existingNews == null) return NotFound();

                // Cập nhật thông tin text
                existingNews.Title = model.Title;
                existingNews.ShortDescription = model.ShortDescription;
                existingNews.ContentDetail = model.ContentDetail;
                existingNews.IsFeatured = model.IsFeatured;
                existingNews.IsActive = model.IsActive;

                // Xử lý Upload ảnh mới và XÓA ẢNH CŨ
                if (imageFile != null && imageFile.Length > 0)
                {
                    string uploadPath = Path.Combine(_env.WebRootPath, "assets", "images", "news");
                    if (!Directory.Exists(uploadPath)) Directory.CreateDirectory(uploadPath);

                    // 1. Tạo và lưu ảnh mới
                    string fileName = Guid.NewGuid() + Path.GetExtension(imageFile.FileName);
                    string filePath = Path.Combine(uploadPath, fileName);
                    using var stream = new FileStream(filePath, FileMode.Create);
                    await imageFile.CopyToAsync(stream);

                    // 2. XÓA ảnh cũ (Nếu có và không phải ảnh mặc định)
                    if (!string.IsNullOrEmpty(existingNews.ImageUrl))
                    {
                        string oldFilePath = Path.Combine(uploadPath, existingNews.ImageUrl);
                        if (System.IO.File.Exists(oldFilePath))
                        {
                            System.IO.File.Delete(oldFilePath);
                        }
                    }

                    // 3. Cập nhật tên file mới vào Database
                    existingNews.ImageUrl = fileName;
                }

                // KHÔNG CẦN DÙNG _context.News.Update(existingNews) NỮA
                await _context.SaveChangesAsync();

                TempData["Success"] = "Cập nhật bản tin thành công!";
                return RedirectToAction(nameof(Index));
            }

            // Trả về lại giao diện với dữ liệu cũ nếu lỗi form
            return View(model);
        }

        // ===================== DELETE (AJAX POST) =====================
        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            var news = await _context.News.FindAsync(id);
            if (news == null)
                return Json(new { success = false, message = "Bản tin không tồn tại!" });

            try
            {
                // XÓA LUÔN ẢNH VẬT LÝ KHI XÓA BÀI VIẾT (Tránh rác rưởi)
                if (!string.IsNullOrEmpty(news.ImageUrl))
                {
                    string oldFilePath = Path.Combine(_env.WebRootPath, "assets", "images", "news", news.ImageUrl);
                    if (System.IO.File.Exists(oldFilePath))
                    {
                        System.IO.File.Delete(oldFilePath);
                    }
                }

                _context.News.Remove(news);
                await _context.SaveChangesAsync();

                return Json(new { success = true, message = "Đã xóa bản tin thành công!" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Lỗi hệ thống: " + ex.Message });
            }
        }
    }
}