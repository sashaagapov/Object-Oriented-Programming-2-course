using AutoPartsWarehouse.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;

var builder = WebApplication.CreateBuilder(args);

// Реєструємо сервіси: MVC, SQLite через EF Core, Identity і cookie-автентифікацію.
builder.Services.AddControllersWithViews();
builder.Services.AddDbContext<WarehouseContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("WarehouseContext")));
// Правила облікових записів: пароль від 10 символів, унікальна пошта, блокування на 15 хвилин після 5 невдалих входів.
builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
    {
        options.Password.RequiredLength = 10;
        options.User.RequireUniqueEmail = true;
        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
        options.Lockout.MaxFailedAccessAttempts = 5;
    })
    .AddEntityFrameworkStores<WarehouseContext>()
    .AddDefaultTokenProviders();
// Штамп безпеки перевіряється на кожному запиті, тож зміна ролі чи блокування діють негайно.
builder.Services.Configure<SecurityStampValidatorOptions>(options => options.ValidationInterval = TimeSpan.Zero);
// Куди перенаправляти неавторизованого користувача й користувача без потрібної ролі.
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/AccessDenied";
});

var app = builder.Build();
// Під час запуску застосовуємо міграції; демонстраційні дані додаємо лише в нову базу.
using (var scope = app.Services.CreateScope())
{
    var context = scope.ServiceProvider.GetRequiredService<WarehouseContext>();

    var isNewDatabase = !context.Database.GetAppliedMigrations().Any();
    context.Database.Migrate();
    if (isNewDatabase) SeedData.Initialize(context);
}

// Створюємо ролі, а в режимі розробки — і тестових користувачів.
await IdentitySeed.InitializeAsync(app.Services, app.Environment, app.Configuration);

// Конвеєр обробки запитів: помилки, статичні файли, маршрутизація, автентифікація й авторизація.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
}
app.UseStaticFiles();

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

// Типовий маршрут: початкова сторінка — список запчастин.
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=AutoParts}/{action=Index}/{id?}");

app.Run();

// Робить неявний клас Program видимим для WebApplicationFactory<Program> у тестовому проєкті.
public partial class Program { }
