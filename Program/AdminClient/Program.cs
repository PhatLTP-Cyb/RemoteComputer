using AdminClient.Services; // Có thể xóa dòng này nếu không dùng namespace này nữa

var builder = WebApplication.CreateBuilder(args);

// 1. Thêm dịch vụ MVC (Controller + Views)
builder.Services.AddControllersWithViews();

// --- QUAN TRỌNG: ĐÃ XÓA CÁC DỊCH VỤ GÂY LỖI ---
// Đã xóa: builder.Services.AddSingleton<SocketServerService>();
// Đã xóa: builder.Services.AddHostedService<SocketServerService>();
// ------------------------------------------------

var app = builder.Build();

// 2. Cấu hình HTTP Pipeline
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // Tắt HSTS để tránh lỗi chứng chỉ khi chạy localhost
    // app.UseHsts(); 
}

// Tắt chuyển hướng HTTPS để dễ test trong mạng LAN
// app.UseHttpsRedirection(); 

app.UseStaticFiles();

app.UseRouting();

app.UseAuthorization();

// 3. Định tuyến Controller
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

// 4. Chạy Web Server (Mặc định sẽ chạy cổng 5000 hoặc random 5xxx)
app.Run();