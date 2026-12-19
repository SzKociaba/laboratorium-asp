using BookStore.Web.Filters;
using BookStore.Web.Gravity.Data;
using BookStore.Web.Middleware;
using BookStore.Web.Models;
using BookStore.Web.Models.Ef;
using BookStore.Web.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace BookStore.Web;

public class Program
{
    public static async Task Main(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);

        // Add services to the container.
        // Lab 3 E: filtr wyjątku zarejestrowany globalnie (dla wszystkich kontrolerów)
        builder.Services.AddControllersWithViews(o =>
        {
            o.Filters.Add<GlobalExceptionFilter>();
            // Lab 6 F1: token antyforgery sprawdzany globalnie dla POST/PUT/DELETE
            o.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
        });

        // Lab 3 D: licznik żądań – jedna instancja na całą aplikację
        builder.Services.AddSingleton<RequestStats>();
        // Lab 3 E: filtr akcji pobierany z DI przez [ServiceFilter(typeof(LogActionFilter))]
        builder.Services.AddScoped<LogActionFilter>();
        // Lab 4: Dodajemy DbContext
        builder.Services.AddDbContext<BookDbContext>(o =>
            o.UseSqlite(builder.Configuration.GetConnectionString("Default")));
        builder.Services.AddScoped<IBookService, EfBookService>();     // jedna instancja na żądanie
        // Lab 5 B4: kontekst bazy gravity (Database First, bez migracji)
        builder.Services.AddDbContext<GravityContext>(o =>
        {
            o.UseSqlite(builder.Configuration.GetConnectionString("Gravity"));
            // Lab 5 F: ładowanie leniwe tylko do porównania (przełącznik w appsettings.json)
            if (builder.Configuration.GetValue<bool>("EfLazyLoading"))
                o.UseLazyLoadingProxies();
        });
        // Lab 5 H: raport ADO.NET
        builder.Services.AddScoped<PublisherReportRepository>();

        // Lab 6 A: ASP.NET Core Identity (użytkownicy i role w BookDbContext)
        builder.Services.AddIdentity<IdentityUser, IdentityRole>(o =>
        {
            o.Password.RequiredLength = 8;
            o.Password.RequireDigit = true;
            o.Password.RequireUppercase = true;
            o.Password.RequireNonAlphanumeric = false;
            o.User.RequireUniqueEmail = true;
            o.Lockout.MaxFailedAccessAttempts = 5;
        })
        .AddEntityFrameworkStores<BookDbContext>()
        .AddDefaultTokenProviders();

        builder.Services.ConfigureApplicationCookie(o =>
        {
            o.LoginPath = "/Account/Login";
            o.AccessDeniedPath = "/Account/AccessDenied";
        });

        // Lab 6 D: polityki autoryzacji – rola i roszczenie
        builder.Services.AddAuthorization(o =>
        {
            o.AddPolicy("AdminOnly",      p => p.RequireRole("Admin"));
            o.AddPolicy("CanDeleteBooks", p => p.RequireClaim("permission", "books.delete"));
            o.AddPolicy("CanEdit",        p => p.RequireRole("Admin", "Editor"));   // Lab 6 zadanie 2: Admin lub Editor
        });

        var app = builder.Build();

        // Lab 4 zadanie 3 + Lab 6 C: migracje, rola Admin i konto administratora przy starcie
        using (var scope = app.Services.CreateScope())
        {
            await DbSeeder.InitializeAsync(scope.ServiceProvider);
        }

        // Configure the HTTP request pipeline.
        // Lab 3 D: własne middleware na początku potoku – mierzy wszystkie żądania
        app.UseMiddleware<RequestTimingMiddleware>();

        if (!app.Environment.IsDevelopment())
        {
            app.UseExceptionHandler("/Home/Error");
            // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
            app.UseHsts();
        }

        // Lab 3 F: własne strony dla odpowiedzi 4xx/5xx bez treści (np. 404)
        app.UseStatusCodePagesWithReExecute("/Home/HttpStatus", "?code={0}");

        app.UseHttpsRedirection();
        app.UseRouting();

        app.UseAuthentication();   // Lab 6 A: kto to jest? (przed autoryzacją)
        app.UseAuthorization();

        app.MapStaticAssets();

        // Lab 3 A: trasy konwencjonalne – od najbardziej szczegółowej do najbardziej ogólnej
        app.MapControllerRoute("books-by-year", "books/year/{year:int:min(1450)}",
            new { controller = "Book", action = "ByYear" });                    // ograniczenie int + min
        app.MapControllerRoute("books-by-isbn", "books/isbn/{isbn:regex(^\\d{{13}}$)}",
            new { controller = "Book", action = "ByIsbn" });                    // regex: dokładnie 13 cyfr
        app.MapControllerRoute("docs", "docs/{*path}",
            new { controller = "Home", action = "Docs" });                      // catch-all

        // Lab 3 – zadanie 1: miesiąc tylko ilustruje ograniczenie range(1,12)
        app.MapControllerRoute("archive", "archive/{year:int}/{month:int:range(1,12)}",
            new { controller = "Book", action = "Archive" });

        // Lab 5 D4: obszar Gravity z domyślnym kontrolerem Books – przed ogólną trasą obszarów
        app.MapAreaControllerRoute("gravity-area", "Gravity", "Gravity/{controller=Books}/{action=Index}/{id?}");
        // Lab 3 C: trasa obszarów – przed trasą default
        app.MapControllerRoute("admin-area", "{area:exists}/{controller=Dashboard}/{action=Index}/{id?}");

        app.MapControllerRoute(
            name: "default",
            pattern: "{controller=Home}/{action=Index}/{id?}")                  // segmenty opcjonalne
            .WithStaticAssets();

        app.Run();
    }
}
