using DormitoryVinh.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Linq; // ĐÃ THÊM: Dùng cho Where, OrderBy
using System.Threading.Tasks; // ĐÃ THÊM: Dùng cho Task

namespace DormitoryVinh.ViewComponents
{
    public class MenuTopViewComponent : ViewComponent
    {
        private readonly KtxvinhContext _context;

        public MenuTopViewComponent(KtxvinhContext context)
        {
            _context = context;
        }

        public async Task<IViewComponentResult> InvokeAsync()
        {
            // Lấy các Menu cấp 1 (ParentId == null) dành cho Header (Position == 1)
            var menus = await _context.Menus
                // ĐÃ FIX: Thêm == true để tránh lỗi nếu IsActive là kiểu bool?
                .Where(m => m.IsActive == true && m.Position == 1 && m.ParentId == null)
                .Include(m => m.InverseParent) // Tự động lấy các Menu con để làm Dropdown
                .OrderBy(m => m.DisplayOrder)
                .ToListAsync();

            return View(menus);
        }
    }
}