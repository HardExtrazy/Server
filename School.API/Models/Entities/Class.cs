using System.ComponentModel.DataAnnotations.Schema;

namespace School.API.Models.Entities
{
    public class Class
    {
        public int Id { get; set; }
        public int? Mentor { get; set; }
        public int Number { get; set; }
        public char Letter { get; set; }
        public bool Shift { get; set; }
        public int WorkLoad { get; set; }
        public User? User { get; set; }
        public ICollection<Lesson>? Lessons { get; set; }
        public ICollection<StudyLoads>? StudyLoads { get; set; }

        // Вычисляемое свойство для полного имени класса
        [NotMapped]
        public string FullClassName => $"{Number} {Letter}".Trim();
    }
}
