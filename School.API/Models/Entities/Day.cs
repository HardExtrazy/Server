namespace School.API.Models.Entities
{
    public class Day
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public ICollection<Schedual>? Scheduals { get; set; }
    }
}
