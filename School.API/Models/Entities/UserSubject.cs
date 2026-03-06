namespace School.API.Models.Entities
{
    public class UserSubject
    {
        public int UserId { get; set; }
        public int SubjectId { get; set; }
        public bool IsPrymary { get; set; }
        public User? User { get; set; }
        public Subject? Subject { get; set; }
        public ICollection<Lesson>? Lessons { get; set; }
    }
}
