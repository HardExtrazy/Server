using System.ComponentModel.DataAnnotations.Schema;

namespace School.API.Models.Entities
{
    public class User
    {
        public int Id { get; set; }
        public string? Login { get; set; } // Может быть null для учителей
        public string? HashPassword { get; set; } // Может быть null для учителей
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string? Surename { get; set; } // Может быть null для учителей
        public string? Email { get; set; } // Может быть null для учителей
        public string? PhoneNumber { get; set; } // Может быть null для учителей
        public DateOnly DateOfBirth { get; set; }
        public int EducationId { get; set; }
        public Education? Education { get; set; }
        public int RoleId { get; set; }
        public Role? Role { get; set; }
        public ICollection<UserSubject>? UserSubjects { get; set; }

        // Вычисляемое свойство для полного имени
        [NotMapped]
        public string FullName => $"{LastName} {FirstName} {Surename}".Trim();
    }
}
