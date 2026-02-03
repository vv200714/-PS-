using Microsoft.EntityFrameworkCore;
using Nicotin.API.Models;

namespace Nicotin.API.Data;

public class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }
    
    public DbSet<User> Users { get; set; }
    public DbSet<PcConfiguration> PcConfigurations { get; set; }
    public DbSet<Computer> Computers { get; set; }
    public DbSet<Booking> Bookings { get; set; }
    public DbSet<GamingSession> GamingSessions { get; set; }
    public DbSet<Product> Products { get; set; }
    public DbSet<Order> Orders { get; set; }
    public DbSet<OrderItem> OrderItems { get; set; }
    public DbSet<Transaction> Transactions { get; set; }
    public DbSet<Promotion> Promotions { get; set; }
    public DbSet<UserPromotion> UserPromotions { get; set; }
    public DbSet<Tournament> Tournaments { get; set; }
    public DbSet<TournamentParticipant> TournamentParticipants { get; set; }
    public DbSet<Notification> Notifications { get; set; }
    
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        
        // User
        modelBuilder.Entity<User>(entity =>
        {
            entity.HasKey(e => e.UserId);
            entity.HasIndex(e => e.Username).IsUnique();
            entity.HasIndex(e => e.Email).IsUnique();
            entity.HasIndex(e => e.Phone).IsUnique();
            
            entity.Property(e => e.Balance)
                .HasPrecision(10, 2)
                .HasDefaultValue(0);
                
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("GETUTCDATE()");
                
            entity.Property(e => e.UpdatedAt)
                .HasDefaultValueSql("GETUTCDATE()")
                .ValueGeneratedOnAddOrUpdate();
                
            entity.HasMany(e => e.Bookings)
                .WithOne(e => e.User)
                .HasForeignKey(e => e.UserId)
                .OnDelete(DeleteBehavior.Restrict);
                
            entity.HasMany(e => e.GamingSessions)
                .WithOne(e => e.User)
                .HasForeignKey(e => e.UserId)
                .OnDelete(DeleteBehavior.Restrict);
        });
        
        // PcConfiguration
        modelBuilder.Entity<PcConfiguration>(entity =>
        {
            entity.HasKey(e => e.ConfigId);
            entity.Property(e => e.HourlyPrice)
                .HasPrecision(8, 2);
        });
        
        // Computer
        modelBuilder.Entity<Computer>(entity =>
        {
            entity.HasKey(e => e.PcId);
            entity.HasIndex(e => e.Status);
            entity.HasIndex(e => e.Room);
            entity.HasIndex(e => e.IsActive);
            
            entity.HasOne(e => e.Configuration)
                .WithMany(e => e.Computers)
                .HasForeignKey(e => e.ConfigId)
                .OnDelete(DeleteBehavior.Restrict);
                
            entity.HasOne(e => e.CurrentUser)
                .WithMany()
                .HasForeignKey(e => e.CurrentUserId)
                .OnDelete(DeleteBehavior.SetNull);
        });
        
        // Booking
        modelBuilder.Entity<Booking>(entity =>
        {
            entity.HasKey(e => e.BookingId);
            entity.HasIndex(e => e.UserId);
            entity.HasIndex(e => e.PcId);
            entity.HasIndex(e => e.Status);
            entity.HasIndex(e => e.StartTime);
            entity.HasIndex(e => e.EndTime);
            
            entity.Property(e => e.TotalHours)
                .HasPrecision(5, 2);
                
            entity.Property(e => e.TotalPrice)
                .HasPrecision(10, 2);
                
            entity.HasOne(e => e.Computer)
                .WithMany(e => e.Bookings)
                .HasForeignKey(e => e.PcId)
                .OnDelete(DeleteBehavior.Restrict);
        });
        
        // GamingSession
        modelBuilder.Entity<GamingSession>(entity =>
        {
            entity.HasKey(e => e.SessionId);
            entity.HasIndex(e => e.UserId);
            entity.HasIndex(e => e.PcId);
            entity.HasIndex(e => e.Status);
            
            entity.Property(e => e.TotalCost)
                .HasPrecision(10, 2);
        });
        
        // Product
        modelBuilder.Entity<Product>(entity =>
        {
            entity.HasKey(e => e.ProductId);
            entity.HasIndex(e => e.Category);
            entity.HasIndex(e => e.IsAvailable);
            
            entity.Property(e => e.Price)
                .HasPrecision(8, 2);
        });
        
        // Order
        modelBuilder.Entity<Order>(entity =>
        {
            entity.HasKey(e => e.OrderId);
            entity.HasIndex(e => e.UserId);
            entity.HasIndex(e => e.Status);
            
            entity.Property(e => e.TotalAmount)
                .HasPrecision(10, 2);
                
            entity.HasMany(e => e.Items)
                .WithOne(e => e.Order)
                .HasForeignKey(e => e.OrderId)
                .OnDelete(DeleteBehavior.Cascade);
        });
        
        // OrderItem
        modelBuilder.Entity<OrderItem>(entity =>
        {
            entity.HasKey(e => e.OrderItemId);
            
            entity.Property(e => e.UnitPrice)
                .HasPrecision(8, 2);
                
            entity.Property(e => e.Subtotal)
                .HasPrecision(8, 2);
        });
        
        // Transaction
        modelBuilder.Entity<Transaction>(entity =>
        {
            entity.HasKey(e => e.TransactionId);
            entity.HasIndex(e => e.UserId);
            entity.HasIndex(e => e.Type);
            entity.HasIndex(e => e.CreatedAt);
            
            entity.Property(e => e.Amount)
                .HasPrecision(10, 2);
        });
        
        // Promotion
        modelBuilder.Entity<Promotion>(entity =>
        {
            entity.HasKey(e => e.PromotionId);
            entity.HasIndex(e => e.Code).IsUnique();
            entity.HasIndex(e => e.IsActive);
            
            entity.Property(e => e.DiscountValue)
                .HasPrecision(10, 2);
                
            entity.Property(e => e.MinPurchaseAmount)
                .HasPrecision(10, 2);
                
            entity.Property(e => e.MaxDiscount)
                .HasPrecision(10, 2);
        });
        
        // Tournament
        modelBuilder.Entity<Tournament>(entity =>
        {
            entity.HasKey(e => e.TournamentId);
            entity.HasIndex(e => e.Status);
            entity.HasIndex(e => e.StartDate);
            
            entity.Property(e => e.EntryFee)
                .HasPrecision(8, 2);
                
            entity.Property(e => e.PrizePool)
                .HasPrecision(10, 2);
        });
        
        // TournamentParticipant
        modelBuilder.Entity<TournamentParticipant>(entity =>
        {
            entity.HasKey(e => e.ParticipationId);
            entity.HasIndex(e => new { e.TournamentId, e.UserId }).IsUnique();
        });
        
        // Notification
        modelBuilder.Entity<Notification>(entity =>
        {
            entity.HasKey(e => e.NotificationId);
            entity.HasIndex(e => e.UserId);
            entity.HasIndex(e => e.IsRead);
            entity.HasIndex(e => e.CreatedAt);
        });
        
        // Seed Data
        SeedData(modelBuilder);
    }
    
    private void SeedData(ModelBuilder modelBuilder)
    {
        // Seed администратора
        modelBuilder.Entity<User>().HasData(
            new User
            {
                UserId = 1,
                Username = "admin",
                Email = "admin@nicotin.club",
                Phone = "+79999999999",
                FullName = "Администратор Nicotin",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("Admin123!"),
                IsAdmin = true,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            }
        );
        
        // Seed конфигураций компьютеров
        modelBuilder.Entity<PcConfiguration>().HasData(
            new PcConfiguration
            {
                ConfigId = 1,
                Name = "Gaming Pro",
                Cpu = "Intel Core i9-13900K",
                Gpu = "NVIDIA RTX 4090",
                RamGb = 32,
                StorageGb = 2000,
                MonitorSize = "27\" 240Hz",
                Peripherals = "Механическая клавиатура, Игровая мышь, Коврик",
                HourlyPrice = 250,
                IsActive = true
            },
            new PcConfiguration
            {
                ConfigId = 2,
                Name = "Gaming Standard",
                Cpu = "Intel Core i7-13700K",
                Gpu = "NVIDIA RTX 4070 Ti",
                RamGb = 16,
                StorageGb = 1000,
                MonitorSize = "27\" 165Hz",
                Peripherals = "Игровая клавиатура, Игровая мышь",
                HourlyPrice = 180,
                IsActive = true
            },
            new PcConfiguration
            {
                ConfigId = 3,
                Name = "Streaming",
                Cpu = "AMD Ryzen 9 7900X",
                Gpu = "NVIDIA RTX 4080",
                RamGb = 64,
                StorageGb = 2000,
                MonitorSize = "34\" Ultrawide",
                Peripherals = "Студийный микрофон, Веб-камера 4K",
                HourlyPrice = 300,
                IsActive = true
            }
        );
        
        // Seed компьютеров
        var computers = new List<Computer>();
        for (int i = 1; i <= 20; i++)
        {
            computers.Add(new Computer
            {
                PcId = i,
                Name = $"PC-{i:D3}",
                ConfigId = (i % 3) + 1,
                Room = i <= 10 ? "Зал A" : "Зал B",
                SeatNumber = i,
                Status = "available",
                IsActive = true
            });
        }
        modelBuilder.Entity<Computer>().HasData(computers);
        
        // Seed продуктов
        modelBuilder.Entity<Product>().HasData(
            // Напитки
            new Product
            {
                ProductId = 1,
                Name = "Энергетик Red Bull",
                Description = "250мл",
                Category = "drinks",
                Price = 180,
                ImageUrl = "https://nicotin.club/images/redbull.jpg",
                IsAvailable = true,
                PreparationTimeMin = 1
            },
            new Product
            {
                ProductId = 2,
                Name = "Кола 0.5л",
                Description = "Coca-Cola, Pepsi",
                Category = "drinks",
                Price = 120,
                ImageUrl = "https://nicotin.club/images/cola.jpg",
                IsAvailable = true,
                PreparationTimeMin = 1
            },
            new Product
            {
                ProductId = 3,
                Name = "Вода 0.5л",
                Description = "BonAqua",
                Category = "drinks",
                Price = 80,
                ImageUrl = "https://nicotin.club/images/water.jpg",
                IsAvailable = true,
                PreparationTimeMin = 1
            },
            new Product
            {
                ProductId = 4,
                Name = "Кофе",
                Description = "Капучино/Латте",
                Category = "drinks",
                Price = 150,
                ImageUrl = "https://nicotin.club/images/coffee.jpg",
                IsAvailable = true,
                PreparationTimeMin = 5
            },
            
            // Еда
            new Product
            {
                ProductId = 5,
                Name = "Бургер",
                Description = "С говяжьей котлетой, сыром и овощами",
                Category = "food",
                Price = 320,
                ImageUrl = "https://nicotin.club/images/burger.jpg",
                IsAvailable = true,
                PreparationTimeMin = 15
            },
            new Product
            {
                ProductId = 6,
                Name = "Пицца",
                Description = "30см, пепперони/маргарита",
                Category = "food",
                Price = 450,
                ImageUrl = "https://nicotin.club/images/pizza.jpg",
                IsAvailable = true,
                PreparationTimeMin = 20
            },
            new Product
            {
                ProductId = 7,
                Name = "Картофель фри",
                Description = "С сырным соусом",
                Category = "food",
                Price = 180,
                ImageUrl = "https://nicotin.club/images/fries.jpg",
                IsAvailable = true,
                PreparationTimeMin = 10
            },
            
            // Снэки
            new Product
            {
                ProductId = 8,
                Name = "Чипсы Lays",
                Description = "Краб/Сметана с луком",
                Category = "snacks",
                Price = 120,
                ImageUrl = "https://nicotin.club/images/chips.jpg",
                IsAvailable = true,
                PreparationTimeMin = 1
            },
            new Product
            {
                ProductId = 9,
                Name = "Шоколадный батончик",
                Description = "Snickers, Mars, Twix",
                Category = "snacks",
                Price = 90,
                ImageUrl = "https://nicotin.club/images/chocolate.jpg",
                IsAvailable = true,
                PreparationTimeMin = 1
            },
            new Product
            {
                ProductId = 10,
                Name = "Попкорн",
                Description = "Карамельный/Соленый",
                Category = "snacks",
                Price = 150,
                ImageUrl = "https://nicotin.club/images/popcorn.jpg",
                IsAvailable = true,
                PreparationTimeMin = 3
            }
        );
        
        // Seed промокодов
        modelBuilder.Entity<Promotion>().HasData(
            new Promotion
            {
                PromotionId = 1,
                Code = "NICOTIN50",
                Name = "Скидка 50 руб. на первый заказ",
                Description = "Действует на заказы от 300 руб.",
                DiscountType = "fixed",
                DiscountValue = 50,
                MinPurchaseAmount = 300,
                StartDate = DateTime.UtcNow,
                EndDate = DateTime.UtcNow.AddMonths(3),
                UsageLimit = 1000,
                UsedCount = 0,
                IsActive = true
            },
            new Promotion
            {
                PromotionId = 2,
                Code = "WEEKEND20",
                Name = "Скидка 20% на выходные",
                Description = "Действует по субботам и воскресеньям",
                DiscountType = "percentage",
                DiscountValue = 20,
                MaxDiscount = 200,
                StartDate = DateTime.UtcNow,
                EndDate = DateTime.UtcNow.AddMonths(6),
                IsActive = true
            }
        );
        
        // Seed турниров
        modelBuilder.Entity<Tournament>().HasData(
            new Tournament
            {
                TournamentId = 1,
                Name = "Киберспортный чемпионат",
                GameName = "Counter-Strike 2",
                Description = "Еженедельный турнир по CS2 с призовым фондом",
                MaxParticipants = 16,
                EntryFee = 500,
                PrizePool = 5000,
                StartDate = DateTime.UtcNow.AddDays(7),
                EndDate = DateTime.UtcNow.AddDays(7).AddHours(6),
                Status = "upcoming",
                Rules = "5v5, Best of 3 maps, допускаются только зарегистрированные команды",
                CreatedAt = DateTime.UtcNow
            },
            new Tournament
            {
                TournamentId = 2,
                Name = "Кубок Dota 2",
                GameName = "Dota 2",
                Description = "Ежемесячный турнир по Dota 2",
                MaxParticipants = 8,
                EntryFee = 300,
                PrizePool = 3000,
                StartDate = DateTime.UtcNow.AddDays(14),
                EndDate = DateTime.UtcNow.AddDays(14).AddHours(8),
                Status = "upcoming",
                Rules = "5v5, Single Elimination, все герои доступны",
                CreatedAt = DateTime.UtcNow
            },
            new Tournament
            {
                TournamentId = 3,
                Name = "Турнир по Valorant",
                GameName = "Valorant",
                Description = "Бесплатный турнир для всех желающих",
                MaxParticipants = 32,
                EntryFee = 0,
                PrizePool = 2000,
                StartDate = DateTime.UtcNow.AddDays(21),
                EndDate = DateTime.UtcNow.AddDays(21).AddHours(5),
                Status = "upcoming",
                Rules = "5v5, Best of 3, стандартные настройки",
                CreatedAt = DateTime.UtcNow
            }
        );
    }
}