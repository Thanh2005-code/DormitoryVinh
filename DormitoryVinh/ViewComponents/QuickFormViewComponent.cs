using DormitoryVinh.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;

// ĐÃ FIX: Thêm từ khóa namespace bị thiếu
namespace DormitoryVinh.ViewComponents
{
    public class QuickFormViewComponent : ViewComponent
    {
        private readonly KtxvinhContext _context;

        public QuickFormViewComponent(KtxvinhContext context)
        {
            _context = context;
        }

        public async Task<IViewComponentResult> InvokeAsync()
        {
            // 1. Lấy ID phòng từ Session 
            // ĐÃ FIX: Đổi Session Key thành "SelectedRoomId" cho khớp với hệ thống
            var selectedRoomId = HttpContext.Session.GetInt32("SelectedRoomId");

            Room? room = null;

            if (selectedRoomId != null)
            {
                // 2. Kéo thông tin chi tiết phòng để hiện ra góc màn hình
                room = await _context.Rooms
                    .Include(r => r.Building)
                    .FirstOrDefaultAsync(r => r.Id == selectedRoomId);
            }

            // Trả về View với duy nhất 1 đối tượng Room
            return View("Default", room);
        }
    }
}