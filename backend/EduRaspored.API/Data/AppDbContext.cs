using EduRaspored.API.Models;
using Microsoft.EntityFrameworkCore;

namespace EduRaspored.API.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<User> Users => Set<User>();
    public DbSet<Classroom> Classrooms => Set<Classroom>();
    public DbSet<Reservation> Reservations => Set<Reservation>();
    public DbSet<Subject> Subjects => Set<Subject>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Unique index on email
        modelBuilder.Entity<User>()
            .HasIndex(u => u.Email)
            .IsUnique();

        // Reservation -> Classroom relationship
        modelBuilder.Entity<Reservation>()
            .HasOne(r => r.Classroom)
            .WithMany(c => c.Reservations)
            .HasForeignKey(r => r.ClassroomId)
            .OnDelete(DeleteBehavior.Restrict);

        // Reservation -> User relationship
        modelBuilder.Entity<Reservation>()
            .HasOne(r => r.User)
            .WithMany()
            .HasForeignKey(r => r.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        // Reservation -> Subject relationship (nullable, SetNull on delete)
        modelBuilder.Entity<Reservation>()
            .HasOne(r => r.Subject)
            .WithMany(s => s.Reservations)
            .HasForeignKey(r => r.SubjectId)
            .OnDelete(DeleteBehavior.SetNull);

        // Seed admin user (password: admin123)
        modelBuilder.Entity<User>().HasData(new User
        {
            Id = 1,
            FirstName = "Admin",
            LastName = "Admin",
            Email = "admin@test.local",
            PasswordHash = "$2a$11$fG6U6ltRSiK8VQqdxD9Xn.aRX/2HP2p6sTWYquhN29uRN0PjsCbt2", // admin123
            Role = "admin",
            CreatedAt = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc)
        });

        // Seed subjects
        modelBuilder.Entity<Subject>().HasData(
            new Subject { Id = 1, Name = "Uvod u računarstvo", Code = "UUR" },
            new Subject { Id = 2, Name = "Programiranje I", Code = "PROG1" },
            new Subject { Id = 3, Name = "Programiranje II", Code = "PROG2" },
            new Subject { Id = 4, Name = "Objektno orijentirano programiranje", Code = "OOP" },
            new Subject { Id = 5, Name = "Strukture podataka i algoritmi", Code = "SPA" },
            new Subject { Id = 6, Name = "Baze podataka", Code = "BP" },
            new Subject { Id = 7, Name = "Operacijski sustavi", Code = "OS" },
            new Subject { Id = 8, Name = "Računalne mreže", Code = "RM" },
            new Subject { Id = 9, Name = "Web programiranje", Code = "WEB" },
            new Subject { Id = 10, Name = "Razvoj mobilnih aplikacija", Code = "RMA" },
            new Subject { Id = 11, Name = "Softversko inženjerstvo", Code = "SI" },
            new Subject { Id = 12, Name = "Umjetna inteligencija", Code = "UI" },
            new Subject { Id = 13, Name = "Matematička analiza", Code = "MA" },
            new Subject { Id = 14, Name = "Linearna algebra", Code = "LA" },
            new Subject { Id = 15, Name = "Diskretna matematika", Code = "DM" },
            new Subject { Id = 16, Name = "Vjerojatnost i statistika", Code = "VIS" },
            new Subject { Id = 17, Name = "Arhitektura računala", Code = "AR" },
            new Subject { Id = 18, Name = "Engleski jezik u struci", Code = "ENG" }
        );

        // Seed classrooms
        modelBuilder.Entity<Classroom>().HasData(
            new Classroom
            {
                Id = 1,
                Name = "A101",
                Capacity = 30,
                Description = "Mala predavaonica"
            },
            new Classroom
            {
                Id = 2,
                Name = "A202",
                Capacity = 50,
                Description = "Srednja predavaonica"
            },
            new Classroom
            {
                Id = 3,
                Name = "B101",
                Capacity = 25,
                Description = "Laboratorij"
            },
            new Classroom
            {
                Id = 4,
                Name = "B205",
                Capacity = 40,
                Description = "Velika predavaonica"
            },
            new Classroom
            {
                Id = 5,
                Name = "C301",
                Capacity = 100,
                Description = "Velika dvorana"
            },
            new Classroom
            {
                Id = 6,
                Name = "C102",
                Capacity = 20,
                Description = "Mala ucionica"
            }
        );
    }
}
