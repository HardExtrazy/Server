using Microsoft.EntityFrameworkCore;
using School.API.Models.Entities;

namespace School.API.Data
{
    public class SchoolDbContext : DbContext
    {
        public DbSet<User> Users { get; set; }
        public DbSet<Role> Roles { get; set; }
        public DbSet<Education> Educations { get; set; }
        public DbSet<UserSubject> UserSubjects { get; set; }
        public DbSet<Subject> Subjects { get; set; }
        public SchoolDbContext(DbContextOptions<SchoolDbContext> options) : base(options)
        {
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Настройка таблиц
            modelBuilder.Entity<User>().ToTable("user");
            modelBuilder.Entity<User>().Property(u => u.Id).HasColumnName("id");
            modelBuilder.Entity<User>().Property(u => u.Login).HasColumnName("login");
            modelBuilder.Entity<User>().Property(u => u.HashPassword).HasColumnName("hashPassword");
            modelBuilder.Entity<User>().Property(u => u.FirstName).HasColumnName("firstName");
            modelBuilder.Entity<User>().Property(u => u.LastName).HasColumnName("lastName");
            modelBuilder.Entity<User>().Property(u => u.Surename).HasColumnName("surename");
            modelBuilder.Entity<User>().Property(u => u.Email).HasColumnName("email");
            modelBuilder.Entity<User>().Property(u => u.PhoneNumber).HasColumnName("phoneNumber");
            modelBuilder.Entity<User>().Property(u => u.DateOfBirth).HasColumnName("dateOfBirth");
            modelBuilder.Entity<User>().Property(u => u.EducationId).HasColumnName("educationId");
            modelBuilder.Entity<User>().Property(u => u.RoleId).HasColumnName("roleId");

            modelBuilder.Entity<Role>().ToTable("role");

            modelBuilder.Entity<Education>().ToTable("education");

            modelBuilder.Entity<UserSubject>().ToTable("userSubject");
            modelBuilder.Entity<UserSubject>().Property(us => us.UserId).HasColumnName("userId");
            modelBuilder.Entity<UserSubject>().Property(us => us.SubjectId).HasColumnName("subjectId");
            modelBuilder.Entity<UserSubject>().Property(us => us.IsPrymary).HasColumnName("isPrymary");

            modelBuilder.Entity<Subject>().ToTable("subject");
            modelBuilder.Entity<Subject>().Property(s => s.Id).HasColumnName("id");
            modelBuilder.Entity<Subject>().Property(s => s.Name).HasColumnName("name");

            // Уникальный индекс для логина 
            modelBuilder.Entity<User>()
                .HasIndex(u => u.Login)
                .IsUnique()
                .HasFilter("\"login\" IS NOT NULL");

            // Внешние ключи
            modelBuilder.Entity<User>()
                .HasOne(u => u.Education)
                .WithMany()
                .HasForeignKey(u => u.EducationId);

            modelBuilder.Entity<User>()
                .HasOne(u => u.Role)
                .WithMany()
                .HasForeignKey(u => u.RoleId);

            // Настройка для таблицы UserSubject
            modelBuilder.Entity<UserSubject>(entity =>
            {
                entity.ToTable("userSubject");
                entity.HasKey(us => new { us.UserId, us.SubjectId }); // Составной ключ

                entity.Property(us => us.UserId).HasColumnName("userId");
                entity.Property(us => us.SubjectId).HasColumnName("subjectId");
                entity.Property(us => us.IsPrymary).HasColumnName("isPrymary");

                // Связи
                entity.HasOne(us => us.User)
                      .WithMany()
                      .HasForeignKey(us => us.UserId)
                      .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(us => us.Subject)
                      .WithMany()
                      .HasForeignKey(us => us.SubjectId)
                      .OnDelete(DeleteBehavior.Cascade);
            });

            // Настройка для таблицы Subject
            modelBuilder.Entity<Subject>(entity =>
            {
                entity.ToTable("subject");
                entity.HasKey(s => s.Id);

                entity.Property(s => s.Id).HasColumnName("id");
                entity.Property(s => s.Name).HasColumnName("name");
            });
        }
    }
}
