// School.API/Models/DTOs/TeacherCreateDto.cs
using System.ComponentModel.DataAnnotations;

namespace School.API.Models.DTOs
{
    public class TeacherCreateDto
    {
        [Required]
        [StringLength(50)]
        public string FirstName { get; set; }

        [Required]
        [StringLength(50)]
        public string LastName { get; set; }

        [StringLength(50)]
        public string Surename { get; set; }

        [Required]
        public DateTime DateOfBirth { get; set; } // Клиент присылает DateTime

        [Required]
        public int EducationId { get; set; }

        [Required]
        public int RoleId { get; set; }

        public string? Login { get; set; }
        public string? HashPassword { get; set; }
        public string? Email { get; set; }
        public string? PhoneNumber { get; set; }

        public List<int> SelectedSubjectIds { get; set; } = new List<int>();
    }
}