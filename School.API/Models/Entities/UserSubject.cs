using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace School.API.Models.Entities
{
    [Table("userSubject")]
    public class UserSubject
    {
        [Key, Column("userId", Order = 0)]
        public int UserId { get; set; }
        [Key, Column("subjectId", Order = 1)]
        public int SubjectId { get; set; }
        [Column("isPrymary")]
        public bool? IsPrymary { get; set; }
        public User User { get; set; }
        public Subject Subject { get; set; }
    }
}
