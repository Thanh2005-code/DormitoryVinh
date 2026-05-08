using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using DormitoryVinh.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace DormitoryVinh.Areas.Admin.Controllers
{
    [Area("Admin")]
    // Mở rộng quyền: Admin hệ thống và Trưởng BQL mới được quản lý nhân sự
    [Authorize(Roles = "Admin,TruongBQL")]
    public class AccountController : Controller
    {
        private readonly KtxvinhContext _context;

        public AccountController(KtxvinhContext context)
        {
            _context = context;
        }

        // --- HÀM HỖ TRỢ: Lấy danh sách chức vụ KTX TỪ DATABASE ---
        private void PrepareRoleViewBag(int? selectedRoleId = null)
        {
            // Lấy thẳng danh sách Role từ DB, loại bỏ Role Sinh Viên (Giả sử SinhVien có Tên là "SinhVien" hoặc "Customer")
            var roles = _context.Roles
                .Where(r => r.RoleName != "SinhVien" && r.RoleName != "Customer")
                .ToList();

            // Value là Id (số nguyên), Text là Tên quyền hiển thị
            ViewBag.RoleList = new SelectList(roles, "Id", "RoleName", selectedRoleId);
        }

        // 1. DANH SÁCH TÀI KHOẢN CÁN BỘ BQL
        public async Task<IActionResult> Index()
        {
            // Kết nối bảng Role để lấy Tên chức vụ, và lọc bỏ Sinh Viên
            var accounts = await _context.Accounts
                .Include(a => a.Role)
                .Where(a => a.Role != null && a.Role.RoleName != "SinhVien" && a.Role.RoleName != "Customer")
                .ToListAsync();

            return View(accounts);
        }

        // 2. THÊM MỚI CÁN BỘ (GET)
        public IActionResult Create()
        {
            PrepareRoleViewBag();
            return View();
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Account account)
        {
            // Gỡ bỏ kiểm tra validation cho navigation property
            ModelState.Remove("Role");

            if (ModelState.IsValid)
            {
                // Kiểm tra tên đăng nhập tồn tại
                if (await _context.Accounts.AnyAsync(a => a.Username == account.Username))
                {
                    ModelState.AddModelError("Username", "Tên đăng nhập này đã tồn tại.");
                    PrepareRoleViewBag(account.RoleId);
                    return View(account);
                }

                account.CreatedDate = DateTime.Now;
                // Sửa thành Password và thêm MD5
                account.Password = AccessController.GetMD5(account.Password ?? "123456");
                account.IsActive = true;

                _context.Add(account);
                await _context.SaveChangesAsync();
                TempData["Success"] = "Thêm cán bộ mới thành công!";
                return RedirectToAction(nameof(Index));
            }
            PrepareRoleViewBag(account.RoleId);
            return View(account);
        }
        public async Task<IActionResult> Edit(int? id)
        {
            if (id == null) return NotFound();

            var account = await _context.Accounts.FindAsync(id);
            if (account == null) return NotFound();

            // Xóa Password trước khi gửi sang View để bảo mật
            account.Password = "";
            PrepareRoleViewBag(account.RoleId);
            return View(account);
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, Account account, string? NewPassword)
        {
            if (id != account.Id) return NotFound();

            ModelState.Remove("Role");
            ModelState.Remove("Password"); // Bỏ qua validate Password vì nếu đổi mk mới dùng NewPassword

            if (ModelState.IsValid)
            {
                try
                {
                    var existingAccount = await _context.Accounts.AsNoTracking().FirstOrDefaultAsync(a => a.Id == id);
                    if (existingAccount == null) return NotFound();

                    // Xử lý mật khẩu
                    if (!string.IsNullOrEmpty(NewPassword))
                    {
                        account.Password = AccessController.GetMD5(NewPassword);
                    }
                    else
                    {
                        account.Password = existingAccount.Password;
                    }

                    // Bảo toàn ngày tạo gốc
                    account.CreatedDate = existingAccount.CreatedDate;

                    _context.Update(account);
                    await _context.SaveChangesAsync();
                    TempData["Success"] = "Cập nhật thông tin cán bộ thành công!";
                    return RedirectToAction(nameof(Index));
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!AccountExists(account.Id)) return NotFound();
                    else throw;
                }
            }

            PrepareRoleViewBag(account.RoleId);
            return View(account);
        }

        [HttpPost]
        public async Task<IActionResult> LockAccount(int id)
        {
            var account = await _context.Accounts.FindAsync(id);
            if (account == null) return NotFound();

            // Không cho phép tự khóa chính mình
            var currentUserName = User.Identity?.Name;
            if (currentUserName == account.Username)
            {
                TempData["Error"] = "Bạn không thể tự khóa tài khoản của chính mình!";
                return RedirectToAction(nameof(Index));
            }

            // Đảo ngược trạng thái
            account.IsActive = !account.IsActive;

            _context.Update(account);
            await _context.SaveChangesAsync();

            TempData["Success"] = account.IsActive == true ? "Đã mở khóa tài khoản cán bộ." : "Đã khóa tài khoản thành công.";

            return RedirectToAction(nameof(Index));
        }

        private bool AccountExists(int id)
        {
            return _context.Accounts.Any(e => e.Id == id);
        }
    }
}