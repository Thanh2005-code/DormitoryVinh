using DormitoryVinh.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Threading.Tasks;

namespace DormitoryVinh.ViewComponents
{
    public class CommonRoomViewComponent : ViewComponent
    {
        private readonly KtxvinhContext _context;

        public CommonRoomViewComponent(KtxvinhContext context)
        {
            _context = context;
        }

        public async Task<IViewComponentResult> InvokeAsync(int take = 8)
        {
            // ĐÃ FIX LOGIC: Thêm r.IsActive == true để không hiển thị phòng đang bị Admin khóa/bảo trì
            var popularRooms = await _context.Rooms
                .Include(r => r.Building)
                .Where(r => r.IsActive == true && r.CurrentOccupancy < r.Capacity && r.CurrentOccupancy > 0)
                .OrderByDescending(r => r.CurrentOccupancy) // Xếp phòng nào đang đông người nhất lên trước
                .Take(take) // Lấy ra 8 phòng để làm một cái Grid lớn giữa trang chủ
                .ToListAsync();

            // Phương án dự phòng: Nếu KTX chưa có ai ở, thì lấy phòng trống đang hoạt động
            if (!popularRooms.Any())
            {
                popularRooms = await _context.Rooms
                    .Include(r => r.Building)
                    .Where(r => r.IsActive == true && r.CurrentOccupancy < r.Capacity)
                    .OrderByDescending(r => r.Id)
                    .Take(take)
                    .ToListAsync();
            }

            return View(popularRooms);
        }
    }
}