using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace BookStore.Web.Models.Ef;

// Lab 6 C: migracje + rola Admin + konto administratora (wywoływane przy starcie aplikacji)
public static class DbSeeder
{
    public static async Task InitializeAsync(IServiceProvider sp)
    {
        var db = sp.GetRequiredService<BookDbContext>();
        var roles = sp.GetRequiredService<RoleManager<IdentityRole>>();
        var users = sp.GetRequiredService<UserManager<IdentityUser>>();
        var config = sp.GetRequiredService<IConfiguration>();

        await db.Database.MigrateAsync();

        if (!await roles.RoleExistsAsync("Admin")) await roles.CreateAsync(new IdentityRole("Admin"));
        if (!await roles.RoleExistsAsync("Editor")) await roles.CreateAsync(new IdentityRole("Editor"));   // Lab 6 zadanie 2

        var admin = await users.FindByEmailAsync("admin@bookstore.local");
        if (admin is null)
        {
            admin = new IdentityUser { UserName = "admin@bookstore.local", Email = "admin@bookstore.local", EmailConfirmed = true };
            await users.CreateAsync(admin, config["Seed:AdminPassword"]!);        // hasło z konfiguracji
        }

        // warunki, żeby kolejne uruchomienia nie dublowały roli/roszczenia
        if (!await users.IsInRoleAsync(admin, "Admin"))
            await users.AddToRoleAsync(admin, "Admin");
        if (!(await users.GetClaimsAsync(admin)).Any(c => c.Type == "permission" && c.Value == "books.delete"))
            await users.AddClaimAsync(admin, new Claim("permission", "books.delete"));   // roszczenie – część D
    }
}
