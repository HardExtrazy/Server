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
        public DbSet<Class> Classes { get; set; }
        public DbSet<Lesson> Lesson { get; set; }
        public DbSet<Day> Days { get; set; }
        public DbSet<DifficultyScale> DifficultyScales { get; set; }
        public DbSet<StudyLoads> StudyLoads { get; set; }
        public DbSet<Schedual> Scheduals { get; set; }
        public SchoolDbContext(DbContextOptions<SchoolDbContext> options) : base(options)
        {
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Настройка таблиц

            //User
            modelBuilder.Entity<User>(entity =>
            {
                entity.ToTable("user");
                entity.HasKey(u => u.Id); //Первичный ключ
                entity.Property(u => u.Id).HasColumnName("id").ValueGeneratedOnAdd(); //Автоинкримент
                entity.Property(u => u.Id).HasColumnName("id");
                entity.Property(u => u.Login).HasColumnName("login").HasMaxLength(50);
                entity.Property(u => u.HashPassword).HasColumnName("hashPassword").HasMaxLength(255);
                entity.Property(u => u.FirstName).HasColumnName("firstName").IsRequired().HasMaxLength(50);
                entity.Property(u => u.LastName).HasColumnName("lastName").IsRequired().HasMaxLength(50);
                entity.Property(u => u.Surename).HasColumnName("surename").HasMaxLength(50);
                entity.Property(u => u.Email).HasColumnName("email").HasMaxLength(255);
                entity.Property(u => u.PhoneNumber).HasColumnName("phoneNumber").HasMaxLength(20);
                entity.Property(u => u.DateOfBirth).HasColumnName("dateOfBirth").IsRequired();
                entity.Property(u => u.EducationId).HasColumnName("educationId").IsRequired();
                entity.Property(u => u.RoleId).HasColumnName("roleId").IsRequired();
                // Внешние ключи
                entity.HasOne(u => u.Education).WithMany().HasForeignKey(u => u.EducationId).OnDelete(DeleteBehavior.Restrict); //Нельзя удалить образование с пользователями;
                entity.HasOne(u => u.Role).WithMany().HasForeignKey(u => u.RoleId).OnDelete(DeleteBehavior.Restrict); //Нельзя удалить роли с пользователями
            });

            //Role
            modelBuilder.Entity<Role>(entity =>
            {
                entity.ToTable("role");
                entity.HasKey(r => r.Id); //Первичный ключ
                entity.Property(r => r.Id).HasColumnName("id").ValueGeneratedOnAdd(); //Автоинкримент
                entity.Property(r => r.Id).HasColumnName("id");
                entity.Property(r => r.Name).HasColumnName("name").IsRequired();
            });

            //Education
            modelBuilder.Entity<Education>(entity =>
            {
                entity.ToTable("education");
                entity.HasKey(ed => ed.Id); //Первичный ключ
                entity.Property(ed => ed.Id).HasColumnName("id").ValueGeneratedOnAdd(); //Автоинкримент
                entity.Property(ed => ed.Id).HasColumnName("id");
                entity.Property(ed => ed.Name).HasColumnName("name").IsRequired();
            });

            //Subject
            modelBuilder.Entity<Subject>(entity =>
            {
                entity.ToTable("subject");
                entity.HasKey(s => s.Id); //Первичный ключ
                entity.Property(s => s.Id).HasColumnName("id").ValueGeneratedOnAdd(); //Автоинкримент
                entity.Property(s => s.Id).HasColumnName("id");
                entity.Property(s => s.Name).HasColumnName("name").IsRequired();
            });

            //UserSubject
            modelBuilder.Entity<UserSubject>(entity =>
            {
                entity.ToTable("userSubject");
                entity.HasKey(us => new { us.UserId, us.SubjectId }); //Составной первичный ключ
                entity.Property(us => us.UserId).HasColumnName("userId");
                entity.Property(us => us.SubjectId).HasColumnName("subjectId").IsRequired();
                entity.Property(us => us.IsPrymary).HasColumnName("isPrymary").IsRequired();
                //Внешние ключи
                entity.HasOne(us => us.User).WithMany(u => u.UserSubjects).HasForeignKey(us => us.UserId).OnDelete(DeleteBehavior.Cascade);
                entity.HasOne(us => us.Subject).WithMany(s => s.UserSubjects).HasForeignKey(us => us.SubjectId).OnDelete(DeleteBehavior.Cascade);
            });

            //class
            modelBuilder.Entity<Class>(entity =>
            {
                entity.ToTable("class");
                entity.HasKey(cl => cl.Id); //Первичный ключ
                entity.Property(cl => cl.Id).HasColumnName("id").ValueGeneratedOnAdd(); //Автоинкримент
                entity.Property(cl => cl.Id).HasColumnName("id");
                entity.Property(cl => cl.Mentor).HasColumnName("mentor");
                entity.Property(cl => cl.Number).HasColumnName("number").IsRequired();
                entity.Property(cl => cl.Letter).HasColumnName("latter").IsRequired();
                entity.Property(cl => cl.Shift).HasColumnName("isFirstShift").IsRequired();
                entity.Property(cl => cl.WorkLoad).HasColumnName("workLoad").IsRequired();
                //Внешние ключи
                entity.HasOne(cl => cl.User).WithMany().HasForeignKey(cl => cl.Mentor).OnDelete(DeleteBehavior.Cascade);
            });

            //lesson
            modelBuilder.Entity<Lesson>(entity =>
            {
                entity.ToTable("lesson");
                entity.HasKey(l => l.Id); //Первичный ключ
                entity.Property(l => l.Id).HasColumnName("id").ValueGeneratedOnAdd(); //Автоинкримент
                entity.Property(l => l.Id).HasColumnName("id");
                entity.Property(l => l.UserId).HasColumnName("userId");
                entity.Property(l => l.SubjectId).HasColumnName("subjectId").IsRequired();
                entity.Property(l => l.ClassId).HasColumnName("classId").IsRequired();
                entity.Property(cl => cl.SubgroupNumber).HasColumnName("subgroupNumber");

                //Внешние ключи
                entity.HasOne(l => l.UserSubject).WithMany(us => us.Lessons).HasForeignKey(l => new { l.UserId, l.SubjectId }).OnDelete(DeleteBehavior.Cascade); //состовной внешний ключ
                entity.HasOne(l => l.Class).WithMany(cl => cl.Lessons).HasForeignKey(l => l.ClassId).OnDelete(DeleteBehavior.Cascade);
            });

            //day
            modelBuilder.Entity<Day>(entity =>
            {
                entity.ToTable("day");
                entity.HasKey(d => d.Id); //Первичный ключ
                entity.Property(d => d.Id).HasColumnName("id").ValueGeneratedOnAdd(); //Автоинкримент
                entity.Property(d => d.Id).HasColumnName("id");
                entity.Property(d => d.Name).HasColumnName("name");             
            });

            //DifficultyScale
            modelBuilder.Entity<DifficultyScale>(entity =>
            {
                entity.ToTable("difficultyScale");
                entity.HasKey(ds => ds.Id); //Первичный ключ
                entity.Property(ds => ds.Id).HasColumnName("id").ValueGeneratedOnAdd(); //Автоинкримент
                entity.Property(ds => ds.Id).HasColumnName("id");
                entity.Property(ds => ds.SubjectId).HasColumnName("subjectId");
                entity.Property(ds => ds.Coefficient).HasColumnName("coefficient").IsRequired();
                entity.Property(ds => ds.GradeMin).HasColumnName("gradeMin").IsRequired();
                entity.Property(ds => ds.GradeMax).HasColumnName("gradeMax").IsRequired();

                //Внешние ключи
                entity.HasOne(ds => ds.Subject).WithMany(s => s.DifficultyScales).HasForeignKey(ds => ds.SubjectId).OnDelete(DeleteBehavior.Cascade);
            });

            //StudyLoads
            modelBuilder.Entity<StudyLoads>(entity =>
            {
                entity.ToTable("studyLoads");
                entity.HasKey(sl => sl.Id); //Первичный ключ
                entity.Property(sl => sl.Id).HasColumnName("id").ValueGeneratedOnAdd(); //Автоинкримент
                entity.Property(sl => sl.Id).HasColumnName("id");
                entity.Property(sl => sl.ClassId).HasColumnName("classId");
                entity.Property(sl => sl.SubjectId).HasColumnName("subjectId").IsRequired();
                entity.Property(sl => sl.CountHours).HasColumnName("countHours").IsRequired();

                //Внешние ключи
                entity.HasOne(sl => sl.Class).WithMany(c => c.StudyLoads).HasForeignKey(sl => sl.ClassId).OnDelete(DeleteBehavior.Cascade);
                entity.HasOne(sl => sl.Subject).WithMany(s => s.StudyLoads).HasForeignKey(sl => sl.SubjectId).OnDelete(DeleteBehavior.Cascade);
            });

            //Schedual
            modelBuilder.Entity<Schedual>(entity =>
            {
                entity.ToTable("schedual");
                entity.HasKey(sch => sch.Id); //Первичный ключ
                entity.Property(sch => sch.Id).HasColumnName("id").ValueGeneratedOnAdd(); //Автоинкримент
                entity.Property(sch => sch.Id).HasColumnName("id");
                entity.Property(sch => sch.LessonId).HasColumnName("lessonId");
                entity.Property(sch => sch.DayId).HasColumnName("dayId").IsRequired();
                entity.Property(sch => sch.LessonNumber).HasColumnName("lessonNumber").IsRequired();

                //Внешние ключи
                entity.HasOne(sch => sch.Lesson).WithMany(l => l.Scheduals).HasForeignKey(sch => sch.LessonId).OnDelete(DeleteBehavior.Cascade);
                entity.HasOne(sch => sch.Day).WithMany(d => d.Scheduals).HasForeignKey(sch => sch.DayId).OnDelete(DeleteBehavior.Cascade);
            });
        }
    }
}
