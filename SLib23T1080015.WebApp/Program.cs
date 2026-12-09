using SLib23T1080015.BusinessLayer;
using SLib23T1080015.DataLayer.Interfaces;
using SLib23T1080015.DataLayer.SQLServer;
using SLib23T1080015.WebApp.Models;
using System.Globalization;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;

// Cấu hình Định dạng Ngày tháng và Ngôn ngữ mặc định sang vi-VN
var cultureInfo = new CultureInfo("vi-VN");

// 1. Định dạng Ngày tháng (dd/MM/yyyy)
cultureInfo.DateTimeFormat.ShortDatePattern = "dd/MM/yyyy";
cultureInfo.DateTimeFormat.LongDatePattern = "dd MMMM yyyy";
cultureInfo.DateTimeFormat.ShortTimePattern = "HH:mm";
cultureInfo.DateTimeFormat.LongTimePattern = "HH:mm:ss";

// 2. Định dạng Số & Giá tiền theo chuẩn Việt Nam
cultureInfo.NumberFormat.CurrencySymbol = "₫";
cultureInfo.NumberFormat.CurrencyGroupSeparator = ".";
cultureInfo.NumberFormat.CurrencyDecimalSeparator = ",";
cultureInfo.NumberFormat.NumberGroupSeparator = ".";
cultureInfo.NumberFormat.NumberDecimalSeparator = ",";

// Áp dụng Culture mặc định cho toàn bộ ứng dụng
var localizationOptions = new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture(cultureInfo),
    SupportedCultures = new List<CultureInfo> { cultureInfo },
    SupportedUICultures = new List<CultureInfo> { cultureInfo }
};

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllersWithViews(options =>
{
    // Cấu hình thông báo tiếng Việt thuần cho Model Binding chuẩn ASP.NET Core (không dùng thư viện ngoài)
    options.ModelBindingMessageProvider.SetValueMustNotBeNullAccessor(_ => "Trường này không được để trống.");
    options.ModelBindingMessageProvider.SetAttemptedValueIsInvalidAccessor((value, field) => $"Giá trị '{value}' không hợp lệ.");
    options.ModelBindingMessageProvider.SetMissingKeyOrValueAccessor(() => "Giá trị bắt buộc bị thiếu.");

    // Tắt tự động thêm [Required] cho non-nullable reference types
    options.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true;
});
builder.Services.AddMemoryCache();
builder.Services.Configure<LibraryProfileOptions>(builder.Configuration.GetSection("LibraryProfile"));

builder.Services.AddScoped(_ => new DbHelper(builder.Configuration));

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.Cookie.Name = "SLib23T1080015.Auth"; // Tên cookie (nên đặt riêng cho project)
        options.Cookie.HttpOnly = true;             // Chống truy cập cookie qua JS (XSS)
        options.Cookie.SameSite = SameSiteMode.Lax; // Phù hợp điều hướng bình thường / login redirect
        options.ExpireTimeSpan = TimeSpan.FromHours(8); // Thời gian sống của phiên đăng nhập
        options.SlidingExpiration = true;           // Tự gia hạn khi người dùng còn hoạt động
        
        // Chưa đăng nhập thì redirect về trang login, nếu không có quyền thì redirect về trang AccessDenied
        options.LoginPath = "/Account/Login";
        options.LogoutPath = "/Account/Logout";
        options.AccessDeniedPath = "/Account/AccessDenied";
    });

// Cấu hình Authorization mặc định: tất cả các Controller/Action đều yêu cầu đăng nhập, trừ khi có [AllowAnonymous]
builder.Services.AddAuthorizationBuilder()
    .SetFallbackPolicy(new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build());

// DataLayer
builder.Services.AddScoped<IAuthorRepository, AuthorRepository>();
builder.Services.AddScoped<ICategoryRepository, CategoryRepository>();
builder.Services.AddScoped<ILanguageRepository, LanguageRepository>();
builder.Services.AddScoped<ILocationRepository, LocationRepository>();
builder.Services.AddScoped<IMemberTypeRepository, MemberTypeRepository>();
builder.Services.AddScoped<IMemberRepository, MemberRepository>();
builder.Services.AddScoped<IPublisherRepository, PublisherRepository>();
builder.Services.AddScoped<IEmployeeRepository, EmployeeRepository>();
builder.Services.AddScoped<IBookRepository, BookRepository>();
builder.Services.AddScoped<IBookCopyRepository, BookCopyRepository>();
builder.Services.AddScoped<IHomeDashboardRepository, HomeDashboardRepository>();
builder.Services.AddScoped<IAcquisitionBatchRepository, AcquisitionBatchRepository>();
builder.Services.AddScoped<ISystemSettingRepository, SystemSettingRepository>();

builder.Services.AddScoped<ILoanRepository, LoanRepository>();

// BusinessLayer
builder.Services.AddScoped<AuthorService>();
builder.Services.AddScoped<CategoryService>();
builder.Services.AddScoped<LanguageService>();
builder.Services.AddScoped<LocationService>();
builder.Services.AddScoped<MemberTypeService>();
builder.Services.AddScoped<MemberService>();
builder.Services.AddScoped<PublisherService>();
builder.Services.AddScoped<EmployeeService>();
builder.Services.AddScoped<BookService>();
builder.Services.AddScoped<BookCopyService>();
builder.Services.AddScoped<HomeDashboardService>();
builder.Services.AddScoped<LoanService>();
builder.Services.AddScoped<SystemSettingService>();

builder.Services.AddScoped<AcquisitionBatchService>();

var app = builder.Build();

app.UseRequestLocalization(localizationOptions);

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

// Authentication trước Authorization
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
