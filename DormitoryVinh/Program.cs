
using AspNetCoreHero.ToastNotification;
using DormitoryVinh.Models;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<KtxvinhContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection"))
           .EnableSensitiveDataLogging()
           .LogTo(Console.WriteLine)
);

builder.Services.AddCors(options => {
    options.AddPolicy("AllowAll", builder => builder.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader());
});
builder.Services.AddDistributedMemoryCache();
// Khu vực đăng ký dịch vụ (Services)
builder.Services.AddSession(options =>
{
    // Cấu hình Session (tùy chọn)
    options.IdleTimeout = TimeSpan.FromMinutes(150); // Thời gian Session hết hạn khi không hoạt động
    options.Cookie.HttpOnly = true; // Cookie chỉ truy cập được qua HTTP
    options.Cookie.IsEssential = true; // Quan trọng để Session hoạt động theo GDPR
});

builder.Services.AddHttpContextAccessor();
builder.Services.AddControllersWithViews().AddNewtonsoftJson().AddRazorRuntimeCompilation();
builder.Services.AddNotyf(config => { config.DurationInSeconds = 10; config.IsDismissable = true; config.Position = NotyfPosition.TopRight; });
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Admin/Access/Login"; // Đường dẫn khi chưa đăng nhập
        options.AccessDeniedPath = "/Admin/Access/Login"; // Đường dẫn khi không có quyền
    });
var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

// Thứ tự chuẩn: Cors -> Session -> Authentication -> Authorization
app.UseCors("AllowAll");
app.UseSession();

app.UseAuthentication(); // THÊM DÒNG NÀY: Cực kỳ quan trọng để nhận diện Login
app.UseAuthorization();

app.MapStaticAssets();

// Map Area trước Default là đúng
app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Home}/{action=Index}/{id?}");

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();