namespace School.API.Models.Entities
{
    public class Schedual
    {
        public int Id { get; set; }
        public int LessonId { get; set; }
        public int DayId { get; set; }
        public int LessonNumber { get; set; }
        public Lesson? Lesson { get; set; }
        public Day? Day { get; set; }
    }
}
