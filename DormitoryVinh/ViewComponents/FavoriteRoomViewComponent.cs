using DormitoryVinh.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Http;
using System.Linq;
using System.Threading.Tasks;

namespace DormitoryVinh.ViewComponents
{
    public class FavoriteRoomViewComponent : ViewComponent
    {
        private readonly KtxvinhContext _context;

        public FavoriteRoomViewComponent(KtxvinhContext context)
        {
            _context = context;
        }

        public async Task<IViewComponentResult> InvokeAsync()
        {
            // ĐÃ FIX: Đổi Session Key thành "StudentId" cho đồng bộ với toàn hệ thống
            var studentId = HttpContext.Session.GetInt32("StudentId");
            int totalSaved = 0;

            if (studentId != null)
            {
                // Đếm tổng số phòng mà sinh viên này đã "Thả tim" (Lưu)
                // ĐÃ FIX LOGIC CHÍ MẠNG: Đổi w.Id thành w.StudentId
                // ĐÃ FIX TYPO: FavoriteRoomS -> FavoriteRooms
                totalSaved = await _context.FavoriteRooms
                                    .Where(w => w.StudentId == studentId)
                                    .CountAsync();
            }

            // Trả về số lượng để in ra cái "bong bóng đỏ" trên biểu tượng trái tim
            return View(totalSaved);
        }
    }
}