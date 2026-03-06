namespace School.API.Models.Entities
{
    public class StudyLoads
    {
        public int Id { get; set; }
        public int ClassId { get; set; }
        public int SubjectId { get; set; }
        public int CountHours { get; set; }
        public Class? Class { get; set; }
        public Subject? Subject { get; set; }
    }
}
