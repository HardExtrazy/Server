using System.ComponentModel.DataAnnotations;

namespace School.API.Models.DTOs
{
    public class ClassCreateDto
    {
        [Required]
        public int Number { get; set; }

        [Required]
        [StringLength(1)]
        public string Letter { get; set; }

        public int? MentorId { get; set; }

        [Required]
        public bool IsFirstShift { get; set; }

        [Required]
        public int WorkLoad { get; set; }
    }
}