using Microsoft.EntityFrameworkCore;
using SchoolManagement.Infrastructure.Persistence;
using SchoolManagement.Infrastructure.Security;

namespace SchoolManagement.Infrastructure.Services;
public sealed record ReportOption(int Id, string Name);
public sealed record TeacherLinkRow(int TeacherId, string Teacher, string Account);
public sealed record StudentResultRow(string Code, string Student, string Class, string Exam, int Recorded, int Expected, decimal? Average, string Grade, decimal? GPA, string Result, int? Rank);
public sealed class AcademicReportingService(IDbContextFactory<SchoolDbContext> factory, SchoolPermissionGuard guard)
{
    public async Task<List<ReportOption>> TeachersAsync()
    {
        await guard.RequireAdministratorAsync(); await using var db = await factory.CreateDbContextAsync();
        return await db.Teachers.OrderBy(t=>t.FullName).Select(t=>new ReportOption(t.TeacherId,t.FullName+" ("+t.TeacherCode+")")).ToListAsync();
    }
    public async Task<List<ReportOption>> AccountsAsync()
    {
        await guard.RequireAdministratorAsync(); await using var db = await factory.CreateDbContextAsync();
        return await db.Users.Where(u=>u.IsActive && u.Roles.Any(r=>r.IsActive && r.RoleName=="Teacher") && !u.Roles.Any(r=>r.IsActive && r.RoleName=="Administrator"))
            .OrderBy(u=>u.Username).Select(u=>new ReportOption(u.UserId,u.FullName+" ("+u.Username+")")).ToListAsync();
    }
    public async Task<List<TeacherLinkRow>> LinksAsync()
    {
        await guard.RequireAdministratorAsync(); await using var db = await factory.CreateDbContextAsync();
        return await db.Teachers.OrderBy(t=>t.FullName).Select(t=>new TeacherLinkRow(t.TeacherId,t.FullName,db.Users.Where(u=>u.UserId==t.UserId).Select(u=>u.Username).FirstOrDefault()??"Not linked")).ToListAsync();
    }
    public async Task LinkAsync(int teacherId,int? userId)
    {
        await guard.RequireAdministratorAsync(); await using var db = await factory.CreateDbContextAsync();
        var teacher=await db.Teachers.SingleAsync(t=>t.TeacherId==teacherId);
        if(userId.HasValue && !await db.Users.AnyAsync(u=>u.UserId==userId && u.IsActive && u.Roles.Any(r=>r.IsActive && r.RoleName=="Teacher") && !u.Roles.Any(r=>r.IsActive && r.RoleName=="Administrator"))) throw new InvalidOperationException("Choose an active Teacher account.");
        if(userId.HasValue && await db.Teachers.AnyAsync(t=>t.UserId==userId && t.TeacherId!=teacherId)) throw new InvalidOperationException("Account is already linked to another teacher.");
        teacher.UserId=userId; await db.SaveChangesAsync();
    }
    public async Task<List<ReportOption>> ClassesAsync()
    {
        await guard.RequireAnyAsync("grades.view","grades.manage"); await using var db=await guard.CreateScopedAsync(resultsRead:true);
        return await db.Classes.OrderBy(c=>c.ClassName).Select(c=>new ReportOption(c.ClassId,c.ClassName+" ("+c.AcademicYear.YearName+")")).ToListAsync();
    }
    public async Task<List<ReportOption>> ExamsAsync(int classId)
    {
        await guard.RequireAnyAsync("grades.view","grades.manage"); await using var db=await guard.CreateScopedAsync(resultsRead:true);
        var year=await db.Classes.Where(c=>c.ClassId==classId).Select(c=>(int?)c.AcademicYearId).SingleOrDefaultAsync();
        return await db.Exams.Where(e=>e.AcademicYearId==year).OrderBy(e=>e.ExamName).Select(e=>new ReportOption(e.ExamId,e.ExamName)).ToListAsync();
    }
    private static (string Grade,decimal Points) Band(decimal n) => n>=90?("A",4m):n>=80?("B",3m):n>=70?("C",2m):n>=60?("D",1.5m):n>=50?("E",1m):("F",0m);
    public async Task<List<StudentResultRow>> ResultsAsync(int classId,int examId)
    {
        await guard.RequireAnyAsync("grades.view","grades.manage"); await using var db=await guard.CreateScopedAsync(resultsRead:true);
        var cls=await db.Classes.SingleOrDefaultAsync(c=>c.ClassId==classId)??throw new UnauthorizedAccessException("Class unavailable.");
        var exam=await db.Exams.SingleOrDefaultAsync(e=>e.ExamId==examId && e.AcademicYearId==cls.AcademicYearId)??throw new InvalidOperationException("Select an examination for this class.");
        var subjects=await db.ClassSubjects.Where(s=>s.ClassId==classId && s.AcademicYearId==cls.AcademicYearId && s.Subject.IsActive).Select(s=>s.ClassSubjectId).ToListAsync();
        var roster=await db.Enrollments.Where(e=>e.ClassId==classId && e.AcademicYearId==cls.AcademicYearId && (e.Status=="Active" || e.Status=="Completed")).Select(e=>new {e.EnrollmentId,e.Student.StudentCode,e.Student.FullName}).ToListAsync();
        var ids=roster.Select(e=>e.EnrollmentId).ToArray();
        var grades=await db.Grades.Where(g=>g.ExamId==examId && g.AcademicYearId==cls.AcademicYearId && ids.Contains(g.EnrollmentId) && subjects.Contains(g.ClassSubjectId) && g.MaxScore>0).Select(g=>new {g.EnrollmentId,g.ClassSubjectId,g.Score,g.MaxScore}).ToListAsync();
        var rows=new List<StudentResultRow>();
        foreach(var student in roster)
        {
            var marks=grades.Where(g=>g.EnrollmentId==student.EnrollmentId).GroupBy(g=>g.ClassSubjectId).Select(g=>g.First()).Select(g=>g.Score/g.MaxScore*100m).ToArray();
            bool complete=subjects.Count>0 && marks.Length==subjects.Count;
            decimal? avg=complete?Math.Round(marks.Average(),2,MidpointRounding.AwayFromZero):null;
            decimal? gpa=complete?Math.Round(marks.Average(m=>Band(Math.Round(m,2,MidpointRounding.AwayFromZero)).Points),2,MidpointRounding.AwayFromZero):null;
            rows.Add(new(student.StudentCode,student.FullName,cls.ClassName,exam.ExamName,marks.Length,subjects.Count,avg,avg.HasValue?Band(avg.Value).Grade:"—",gpa,avg.HasValue?(avg>=50?"Pass":"Fail"):"Incomplete",null));
        }
        return rows.OrderByDescending(r=>r.Average).ThenBy(r=>r.Student).Select(r=>r with {Rank=r.Average.HasValue?1+rows.Count(x=>x.Average.HasValue && x.Average>r.Average):null}).ToList();
    }
}
