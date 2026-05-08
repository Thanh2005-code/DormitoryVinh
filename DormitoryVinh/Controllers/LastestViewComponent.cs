using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using DormitoryVinh.Models; // Sửa lại đúng tên namespace Models của bạn
using System.Linq;
using System.Threading.Tasks;

namespace DormitoryVinh.ViewComponents
{
    // Tên class bắt buộc phải có chữ ViewComponent ở cuối
    public class LastestViewComponent : ViewComponent
    {
        private readonly KtxvinhContext _context; // Đổi KtxDbContext thành tên DbContext của bạn

        public LastestViewComponent(KtxvinhContext context)
        {
            _context = context;
        }

        public async Task<IViewComponentResult> InvokeAsync()
        {
            // Lấy 5 bài tin tức mới nhất từ Database
            var newsList = await _context.News
                                         .Include(n => n.Account) // Lấy thêm tên người đăng
                                         .OrderByDescending(n => n.CreatedDate) // Sắp xếp mới nhất (sửa tên cột ngày tạo cho đúng DB của bạn)
                                         .Take(5)
                                         .ToListAsync();

            return View(newsList);
        }
    }
}