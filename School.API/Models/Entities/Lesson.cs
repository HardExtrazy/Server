namespace School.API.Models.Entities
{
    public class Lesson
    {
        public int Id { get; set; }
        public int ClassId { get; set; }
        public int UserId { get; set; }
        public int SubjectId { get; set; }
        public int SubgroupNumber { get; set; }
        public Class? Class { get; set; }
        public UserSubject? UserSubject { get; set; }
        public ICollection<Schedual>? Scheduals { get; set; }
    }
}
