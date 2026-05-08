using Microsoft.AspNetCore.Mvc;
using DormitoryVinh.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Threading.Tasks;

namespace DormitoryVinh.ViewComponents
{
    public class EmptyRoomViewComponent : ViewComponent
    {
        private readonly KtxvinhContext _context;

        public EmptyRoomViewComponent(KtxvinhContext context)
        {
            _context = context;
        }

        public async Task<IViewComponentResult> InvokeAsync()
        {
            // Lấy danh sách 8 phòng còn chỗ, đang hoạt động
            var emptyRooms = await _context.Rooms
                .Include(r => r.Building)
                .Where(r => r.IsActive == true && r.CurrentOccupancy < r.Capacity)
                .OrderBy(r => r.RoomNumber)
                .Take(8) // Chỉ lấy 8 phòng tiêu biểu hiện lên trang chủ
                .ToListAsync();

            return View(emptyRooms);
        }
    }
}