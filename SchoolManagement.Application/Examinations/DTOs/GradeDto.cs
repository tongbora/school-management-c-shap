
namespace SchoolManagement.Application.Examinations.DTOs;

public sealed record GradeDto(
    int GradeId,
    int EnrollmentId,
    string StudentName,
    int ClassSubjectId,
    string ClassName,
    string SubjectName,
    int ExamId,
    string ExamName,
    int AcademicYearId,
    decimal Score,
    decimal MaxScore,
    decimal Percentage,
    string? Remark
)
{
    public string LetterGrade => Percentage >= 90 ? "A" : Percentage >= 80 ? "B" : Percentage >= 70 ? "C" : Percentage >= 60 ? "D" : Percentage >= 50 ? "E" : "F";
    public decimal GPA => LetterGrade switch { "A"=>4m,"B"=>3m,"C"=>2m,"D"=>1.5m,"E"=>1m,_=>0m };
}
