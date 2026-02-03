using Microsoft.EntityFrameworkCore;

namespace Nicotin.API.Data;

public static class DbInitializer
{
    public static void Initialize(ApplicationDbContext context)
    {
        context.Database.EnsureCreated();
        
        // Применяем миграции
        context.Database.Migrate();
        
        // Проверяем, есть ли данные
        if (!context.Users.Any())
        {
            // Данные уже засеяны через HasData в OnModelCreating
            context.SaveChanges();
        }
    }
}