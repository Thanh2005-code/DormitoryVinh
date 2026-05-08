using DormitoryVinh.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Threading.Tasks;

namespace DormitoryVinh.ViewComponents
{
    public class UtilitiesRoomViewComponent : ViewComponent
    {
        private readonly KtxvinhContext _context;

        public UtilitiesRoomViewComponent(KtxvinhContext context)
        {
            _context = context;
        }

        public async Task<IViewComponentResult> InvokeAsync()
        {
            // Tìm TOP 3 phòng VIP tiêu biểu: Đang hoạt động, Còn trống, Giá cao nhất
            var vipRooms = await _context.Rooms
                .Include(r => r.Building)
                .Where(r => r.IsActive == true && r.CurrentOccupancy < r.Capacity)
                .OrderByDescending(r => r.Price)
                .Take(3) // Lấy 3 phòng (bạn có thể đổi thành 4 hoặc 5 tùy ý)
                .ToListAsync(); // Lệnh này sẽ biến kết quả thành 1 Danh sách (IEnumerable)

            return View(vipRooms);
        }
    }
}