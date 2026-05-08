using DormitoryVinh.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Threading.Tasks;

namespace DormitoryVinh.ViewComponents
{
    public class CollectionCountViewComponent : ViewComponent
    {
        private readonly KtxvinhContext _context;

        public CollectionCountViewComponent(KtxvinhContext context)
        {
            _context = context;
        }

        public async Task<IViewComponentResult> InvokeAsync()
        {
            // 1. Tổng số phòng trong KTX
            var tongSoPhong = await _context.Rooms.CountAsync();

            // 2. Tổng sức chứa (Tổng số giường)
            var tongSoGiuong = await _context.Rooms.SumAsync(p => (int?)p.Capacity) ?? 0;

            // 3. Số sinh viên đang nội trú (Số người đang ở)
            var svDangO = await _context.Rooms.SumAsync(p => (int?)p.CurrentOccupancy) ?? 0;

            // 4. Số giường còn trống
            var giuongTrong = tongSoGiuong - svDangO;

            // Đóng gói gửi sang View
            ViewBag.TongSoPhong = tongSoPhong;
            ViewBag.TongSoGiuong = tongSoGiuong;
            ViewBag.SvDangO = svDangO;
            ViewBag.GiuongTrong = giuongTrong;

            return View();
        }
    }
}