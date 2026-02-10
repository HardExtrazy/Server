using System.ComponentModel.DataAnnotations.Schema;

namespace School.API.Models.Entities
{
    [Table("subject")]
    public class Subject
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
    }
}
