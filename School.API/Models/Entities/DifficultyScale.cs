namespace School.API.Models.Entities
{
    public class DifficultyScale
    {
        public int Id { get; set; }
        public int SubjectId { get; set; }
        public int Coefficient { get; set; }
        public int GradeMin { get; set; }
        public int GradeMax { get; set; }
        public Subject? Subject { get; set; }
    }
}
