using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using ElsewedyQRCodeApp.Data;
using ElsewedyQRCodeApp.Models;
using ElsewedyQRCodeApp.Services;

var builder = WebApplication.CreateBuilder(args);

// 1. Add MVC Controllers & Views
builder.Services.AddControllersWithViews();

// 2. Register SQLite Database Context
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection") ?? "Data Source=elsewedy_external.db"));

// 3. Register QR Code Service
builder.Services.AddScoped<IQRCodeService, QRCodeService>();

// 4. Register Cookie Authentication with Roles
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Account/Login";
        options.AccessDeniedPath = "/Account/AccessDenied";
    });

var app = builder.Build();

// Apply any pending EF Core migrations and seed the initial administrator account.
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.Migrate();

    if (!await db.Users.AnyAsync(u => u.Role == "Admin"))
    {
        var adminUsername = builder.Configuration["AdminSeed:Username"] ?? "admin@elsewedy.com";
        var adminPassword = builder.Configuration["AdminSeed:Password"]
            ?? throw new InvalidOperationException(
                "No administrator account exists yet and no seed password was configured. " +
                "Set AdminSeed:Password (e.g. via appsettings.json or the ASPNETCORE_AdminSeed__Password " +
                "environment variable) and restart the app.");

        db.Users.Add(new User
        {
            Username = adminUsername,
            PasswordHash = PasswordHasher.Hash(adminPassword),
            Role = "Admin"
        });
        await db.SaveChangesAsync();
    }
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

// 5. IMPORTANT: Authentication must go right before Authorization
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Employees}/{action=Index}/{id?}");

app.Run();