namespace School.API.Models.DTOs
{
    public class AssignedLessonDto
    {
        public string ClassName { get; set; }           // Например: "5А"
        public string SubjectName { get; set; }         // Название предмета
        public string TeacherName { get; set; }          // ФИО учителя
        public int Hours { get; set; }                    // Количество часов
        public int? SubgroupNumber { get; set; }          // 1 или 2 для подгрупп, null для обычных
        public bool IsPrimary { get; set; }               // Основной ли предмет для учителя
    }
}
