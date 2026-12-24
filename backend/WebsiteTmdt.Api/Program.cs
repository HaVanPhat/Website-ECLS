using Microsoft.EntityFrameworkCore;
using WebsiteTmdt.Api.Data;
using WebsiteTmdt.Api.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

// Đăng ký DbContext để controller và service nhận được qua constructor.
// Địa chỉ database lấy từ cấu hình, nhờ vậy đổi sang cloud không phải sửa code.
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// Scoped: mỗi request có một bản service riêng, cùng vòng đời với DbContext mà nó dùng.
builder.Services.AddScoped<CategoryService>();
builder.Services.AddScoped<ProductService>();

builder.Services.AddControllers();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();

    // Trang /swagger để xem và bấm thử API ngay trên trình duyệt.
    app.UseSwaggerUI(options => options.SwaggerEndpoint("/openapi/v1.json", "WebsiteTmdt API"));

    // Lúc khởi động chưa có request nào, nên phải tự tạo scope để lấy DbContext.
    using var scope = app.Services.CreateScope();
    await SampleDataSeeder.SeedAsync(scope.ServiceProvider.GetRequiredService<AppDbContext>());
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
