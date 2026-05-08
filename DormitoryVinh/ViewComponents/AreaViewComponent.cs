using DormitoryVinh.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Threading.Tasks;

namespace DormitoryVinh.ViewComponents
{
    public class AreaViewComponent : ViewComponent
    {
        private readonly KtxvinhContext _context;

        public AreaViewComponent(KtxvinhContext context)
        {
            _context = context;
        }

        public async Task<IViewComponentResult> InvokeAsync()
        {
            // Lấy toàn bộ danh sách Tòa Nhà (Khu A, Khu B...)
            // Kèm theo danh sách các Phòng bên trong để đếm số phòng còn chỗ trống
            var buildings = await _context.Buildings
                .Include(b => b.Rooms)
                .ToListAsync();

            return View(buildings);
        }
    }
}