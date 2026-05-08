using DormitoryVinh.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Http;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace DormitoryVinh.ViewComponents
{
    public class MiniFavoriteRoomViewComponent : ViewComponent
    {
        private readonly KtxvinhContext _context;

        public MiniFavoriteRoomViewComponent(KtxvinhContext context)
        {
            _context = context;
        }

        // isCount = false (mặc định là lấy danh sách chi tiết)
        public async Task<IViewComponentResult> InvokeAsync(bool isCount = false)
        {
            // ĐÃ FIX: Đổi Session Key thành "StudentId"
            var studentId = HttpContext.Session.GetInt32("StudentId");

            // ==============================================================
            // TRƯỜNG HỢP 1: CHỈ LẤY SỐ LƯỢNG (Cho bong bóng đỏ trên icon)
            // ==============================================================
            if (isCount)
            {
                int count = 0;
                if (studentId != null)
                {
                    // ĐÃ FIX: Sửa lỗi chính tả FavoriteRooms và logic So sánh StudentId
                    count = await _context.FavoriteRooms
                        .Where(x => x.StudentId == studentId)
                        .CountAsync();
                }
                // Trả về View riêng tên là "Count.cshtml"
                return View("Count", count);
            }

            // ==============================================================
            // TRƯỜNG HỢP 2: LẤY DANH SÁCH CHI TIẾT (Cho Dropdown sổ xuống)
            // ==============================================================
            List<FavoriteRoom> favoriteRooms;

            if (studentId == null)
            {
                // ĐÃ FIX LỖI CÚ PHÁP: Trả về List<FavoriteRoom> rỗng thay vì List<float>
                favoriteRooms = new List<FavoriteRoom>();
            }
            else
            {
                favoriteRooms = await _context.FavoriteRooms
                    .Where(x => x.StudentId == studentId)
                    .Include(x => x.Room)
                        .ThenInclude(p => p.Building) // Lấy thêm tên Khu nhà để hiển thị
                    .OrderByDescending(x => x.CreatedDate)
                    .ToListAsync();
            }

            // Trả về View "Default.cshtml"
            return View("Default", favoriteRooms);
        }
    }
}