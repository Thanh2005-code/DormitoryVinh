using DormitoryVinh.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Threading.Tasks;

// ĐÃ FIX: Thêm từ khóa 'namespace'
namespace DormitoryVinh.ViewComponents
{
    public class NewRoomViewComponent : ViewComponent
    {
        private readonly KtxvinhContext _context;

        public NewRoomViewComponent(KtxvinhContext context)
        {
            _context = context;
        }

        public async Task<IViewComponentResult> InvokeAsync(int take = 5)
        {
            // Lấy danh sách các phòng CÒN TRỐNG, ưu tiên các phòng mới được cập nhật/thêm mới
            // ĐÃ FIX: Đổi Phongs -> Rooms, ToaNha -> Building và các thuộc tính liên quan sang Tiếng Anh
            var availableRooms = await _context.Rooms
                .Where(r => r.CurrentOccupancy < r.Capacity) // Lọc phòng có người ở < sức chứa
                .Include(r => r.Building) // Kéo theo thông tin Tòa Nhà (Khu A, Khu B...)
                .OrderByDescending(r => r.Id)
                .Take(take) // Lấy 5 phòng hiển thị lên Sidebar
                .ToListAsync();

            return View(availableRooms);
        }
    }
}