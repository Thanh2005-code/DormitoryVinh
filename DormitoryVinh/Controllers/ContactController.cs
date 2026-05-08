using DormitoryVinh.Models;
using Microsoft.AspNetCore.Mvc;
using System;
using System.Threading.Tasks;

namespace DormitoryVinh.Controllers
{
    public class ContactController : Controller
    {
        private readonly KtxvinhContext _context;

        public ContactController(KtxvinhContext context)
        {
            _context = context;
        }

        // ===================== 1. HIỂN THỊ TRANG LIÊN HỆ =====================
        [HttpGet]
        public IActionResult Index()
        {
            return View();
        }

        // ===================== 2. XỬ LÝ KHI BẤM NÚT GỬI =====================
        [HttpPost]
        public async Task<IActionResult> Index(Contact model)
        {
            if (ModelState.IsValid)
            {
                // Cài đặt thông số mặc định trước khi lưu vào CSDL
                model.CreatedDate = DateTime.Now;
                model.IsRead = false; // Đánh dấu là BQL chưa đọc

                _context.Contacts.Add(model);
                await _context.SaveChangesAsync();

                // Gửi thông báo thành công ra ngoài màn hình
                TempData["SuccessMessage"] = "Gửi thông tin liên hệ thành công! Ban Quản Lý KTX sẽ sớm liên lạc lại với bạn.";

                // Trả về lại trang Liên hệ cho mới mẻ
                return RedirectToAction("Index");
            }

            // Nếu người dùng nhập thiếu thông tin
            TempData["ErrorMessage"] = "Vui lòng điền đầy đủ và chính xác các thông tin!";
            return View(model);
        }
    }
}