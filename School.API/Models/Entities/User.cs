using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Data;

namespace School.API.Models.Entities
{
    [Table("user")]
    public class User
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        [Column("id")]
        public int Id { get; set; }

        [MaxLength(50)]
        [Column("login")]
        public string? Login { get; set; } // Может быть null для учителей

        [MaxLength(255)]
        [Column("hashPassword")]
        public string? HashPassword { get; set; } // Может быть null для учителей

        [Required]
        [MaxLength(50)]
        [Column("firstName")]
        public string FirstName { get; set; } = string.Empty;

        [Required]
        [MaxLength(50)]
        [Column("lastName")]
        public string LastName { get; set; } = string.Empty;

        [MaxLength(50)]
        [Column("surename")]
        public string? Surename { get; set; } // Может быть null для учителей

        [MaxLength(255)]
        [Column("email")]
        public string? Email { get; set; } // Может быть null для учителей

        [MaxLength(20)]
        [Column("phoneNumber")]
        public string? PhoneNumber { get; set; } // Может быть null для учителей

        [Column("dateOfBirth")]
        public DateOnly? DateOfBirth { get; set; }

        [Column("educationid")]
        public int? EducationId { get; set; }
        [ForeignKey("EducationId")]
        public Education? Education { get; set; }

        [Column("roleid")]
        public int? RoleId { get; set; }
        [ForeignKey("RoleId")]
        public Role? Role { get; set; }

        // Вычисляемое свойство для полного имени
        [NotMapped]
        public string FullName => $"{LastName} {FirstName} {Surename}".Trim();
    }
}
