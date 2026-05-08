using DormitoryVinh.Models; // Giữ nguyên namespace
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Threading.Tasks;

namespace DormitoryVinh.Controllers
{
    [Route("ThongBao")]
    public class NewsController : Controller
    {
        private readonly KtxvinhContext _context;

        public NewsController(KtxvinhContext context)
        {
            _context = context;
        }
  
        [HttpGet("")]
        public async Task<IActionResult> Index()
        {
            
            var thongBaos = await _context.News
                .Include(n => n.Account) // Lấy thông tin tài khoản người đăng
                .OrderByDescending(n => n.CreatedDate)
                .ToListAsync();

            return View(thongBaos);
        }

     
        [HttpGet("Details/{id}")]
        public async Task<IActionResult> Details(int id)
        {
            var thongBao = await _context.News
                .Include(n => n.Account)
                .FirstOrDefaultAsync(n => n.Id == id);

            if (thongBao == null)
            {
                return NotFound();
            }

            return View(thongBao);
        }
    }
}