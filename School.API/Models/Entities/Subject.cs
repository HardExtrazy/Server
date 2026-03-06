namespace School.API.Models.Entities
{
    public class Subject
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public ICollection<UserSubject>? UserSubjects { get; set; }
        public ICollection<DifficultyScale>? DifficultyScales { get; set; }
        public ICollection<StudyLoads>? StudyLoads { get; set; }
    }
}
