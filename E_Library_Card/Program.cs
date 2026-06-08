using E_Library_Card.Data;
using E_Library_Card.Services; // BẮT BUỘC THÊM DÒNG NÀY ĐỂ NHẬN DIỆN DỊCH VỤ
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using OfficeOpenXml;

var builder = WebApplication.CreateBuilder(args);

// ====================================================
// 1. CẤU HÌNH DỊCH VỤ (SERVICES)
// ====================================================

// A. Kết nối Database
builder.Services.AddDbContext<ThuVienContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// B. Cấu hình xác thực (Authentication)
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.AccessDeniedPath = "/Account/Login";
        options.ExpireTimeSpan = TimeSpan.FromMinutes(60);
        options.SlidingExpiration = true;
    });

// C. Thêm MVC Controller
builder.Services.AddControllersWithViews();

// D. Cấu hình EPPlus (Excel) để không bị báo lỗi License
ExcelPackage.LicenseContext = LicenseContext.NonCommercial;

// E. ĐĂNG KÝ DỊCH VỤ TOTP 
builder.Services.AddScoped<ITotpGenerator, TotpSha1Service>();

var app = builder.Build();

// ====================================================
// 2. CẤU HÌNH PIPELINE (MIDDLEWARE)
// ====================================================

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Account}/{action=Login}/{id?}");

app.Run();