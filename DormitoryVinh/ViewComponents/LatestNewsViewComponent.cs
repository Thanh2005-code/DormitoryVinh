using DormitoryVinh.Models; // Giữ nguyên namespace
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Threading.Tasks;

namespace DormitoryVinh.ViewComponents
{
    public class LatestNewsViewComponent : ViewComponent
    {
        private readonly KtxvinhContext _context;

        public LatestNewsViewComponent(KtxvinhContext context)
        {
            _context = context;
        }

        public async Task<IViewComponentResult> InvokeAsync(int take = 5)
        {
            // Lấy danh sách các thông báo mới nhất từ Ban quản lý KTX
            var thongBaoList = await _context.News
                .Include(t => t.Account) // Load thông tin nhân viên đăng bài
                .OrderByDescending(t => t.CreatedDate)
                .Take(take) // Mặc định lấy 5 thông báo mới nhất
                .ToListAsync();

            // Sẽ tìm view ở Views/Shared/Components/ThongBaoMoi/Default.cshtml
            return View(thongBaoList);
        }
    }
}