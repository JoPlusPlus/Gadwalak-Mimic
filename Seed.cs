using System.Diagnostics;
using System.Text.RegularExpressions;
using ClosedXML.Excel;
using EFCore.BulkExtensions;
using GadwalakMimic.Data;
using GadwalakMimic.Entities;
using Microsoft.EntityFrameworkCore;
namespace GadwalakMimic;

public class Seed
{
    async private static Task Students(GadwalakDbContext db, List<Student> studnetsList)
    {
        if (await db.Students.AnyAsync() == true) return;
        // Setup Excel Files
        string folderPath = System.IO.Path.Combine(AppContext.BaseDirectory, "excel/Students");
        string[]? excelFiles = Directory.GetFiles(folderPath, "*.xlsx");

        // DataStructurs for students
        HashSet<string> students = new HashSet<string>();

        // seed Students
        foreach (var filePath in excelFiles)
        {

            using var workbook = new XLWorkbook(filePath);

            var worksheetStudents = workbook.Worksheet("Students");

            int lastRow = worksheetStudents.LastRowUsed()?.RowNumber() ?? 0;

            for (int rowNumber = 2; rowNumber <= lastRow; rowNumber++)
            {
                var row = worksheetStudents.Row(rowNumber);

                string studentNumber = row.Cell(4).GetString();
                string studentName = row.Cell(5).GetString();
                int level = int.Parse(row.Cell(6).GetString()[5].ToString());
                string studentDep = Regex.Replace(row.Cell(7).GetString(), @"[^a-zA-Z0-9]", "");

                if (string.IsNullOrEmpty(studentDep)) studentDep = "General";

                if (!students.Contains(studentNumber))
                {
                    students.Add(studentNumber);
                    studnetsList.Add(new Student(studentName, studentNumber, level, studentDep));
                }
            }
        }
        var stopwatch = Stopwatch.StartNew();
        await db.BulkInsertAsync(studnetsList);
        stopwatch.Stop();
        Console.WriteLine($"From (Seed.Students) => Inserted {studnetsList.Count} student in {stopwatch.ElapsedMilliseconds} ms.");

    }

    async private static Task Courses(GadwalakDbContext db, List<Course> coursesList)
    {

        if (await db.Courses.AnyAsync() == true) return;

        // DataStructurs for Courses
        HashSet<string> courses = new HashSet<string>();

        using var workbookStudents = new XLWorkbook(System.IO.Path.Combine(AppContext.BaseDirectory, "excel/Courses.xlsx"));
        var worksheet = workbookStudents.Worksheet("Courses");

        // seed Courses
        foreach (var row in worksheet.RowsUsed().Skip(1))
        {
            var courseCode = Regex.Replace(row.Cell(3).GetString(), @"[^a-zA-Z0-9]", "");
            var courseName = row.Cell(1).GetString();

            if (!courses.Contains(courseCode))
            {
                courses.Add(courseCode);
                coursesList.Add(new Course(courseName, courseCode));
            }
        }
        
        var stopwatch = Stopwatch.StartNew();
        await db.BulkInsertAsync(coursesList);
        stopwatch.Stop();
        Console.WriteLine($"From (Seed.Courses) => Inserted {coursesList.Count} course in {stopwatch.ElapsedMilliseconds} ms.");
    }
    async private static Task Enrollments(GadwalakDbContext db, List<ExamEnrollment> enrollmentsList)
    {
        if (await db.ExamEnrollments.AnyAsync() == true) return;

        string folderPath = System.IO.Path.Combine(AppContext.BaseDirectory, "excel/Students");
        string[]? excelFiles = Directory.GetFiles(folderPath, "*.xlsx");

        // Data Structures
        // studentNumber,CourseCode
        HashSet<(string, string)> enrollments = new HashSet<(string, string)>();

        var StudentDic = await db.Students
            .ToDictionaryAsync(student => student.StudentNumber, student => student.Id);

        var CourseDic = await db.Courses
            .ToDictionaryAsync(course => course.Code, course => course.Id);

        // Read the data (to get the inserted student,course ids)
        foreach (var filePath in excelFiles)
        {
            using var workbook = new XLWorkbook(filePath);

            var worksheet = workbook.Worksheet("Students");

            int lastRow = worksheet.LastRowUsed()?.RowNumber() ?? 0;

            for (int rowNumber = 2; rowNumber <= lastRow; rowNumber++)
            {
                var row = worksheet.Row(rowNumber);

                string courseCode = Regex.Replace(row.Cell(1).GetString(), @"[^a-zA-Z0-9]", "");

                string studentNumber = row.Cell(4).GetString();
                string location = row.Cell(8).GetString();

                if (!enrollments.Contains((studentNumber, courseCode)))
                {
                    enrollments.Add((studentNumber, courseCode));

                    enrollmentsList.Add(new ExamEnrollment(StudentDic[studentNumber], CourseDic[courseCode], location));
                }

            }
        }
        var stopwatch = Stopwatch.StartNew();

        await db.BulkInsertAsync(enrollmentsList);
        stopwatch.Stop();
        Console.WriteLine($"From (Seed.ExamEnrollments) => Inserted {enrollmentsList.Count} enrollment in {stopwatch.ElapsedMilliseconds} ms");
    }

    async private static Task SeedExamTime(GadwalakDbContext db)
    {

        if (await db.ExamEnrollments.AnyAsync(e => e.ScheduledAt != null))
            return;

        using var workbook = new XLWorkbook(System.IO.Path.Combine(AppContext.BaseDirectory, "excel", "Courses.xlsx"));

        var worksheet = workbook.Worksheet("Courses");

        // courseCode,Dep  // (date,duraiton)
        Dictionary<(string, string), DateTime> examsTimes = new Dictionary<(string, string), DateTime>();

        foreach (var row in worksheet.RowsUsed().Skip(1))
        {
            string courseCode = Regex.Replace(row.Cell(3).GetString(), @"[^a-zA-Z0-9]", "");
            if (string.IsNullOrEmpty(courseCode)) continue;



            var departments = row.Cell(4).GetString().Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);



            DateOnly date = DateOnly.FromDateTime(row.Cell(7).GetDateTime());

            string[] times = row.Cell(8).GetString().Split('–');

            TimeOnly startTime = TimeOnly.Parse(times[0]);
            if (startTime.Hour < 8) startTime = startTime.AddHours(12);


            DateTime scheduledAt = date.ToDateTime(startTime);


            foreach (var dep in departments)
            {
                var key = (courseCode, Regex.Replace(dep, @"[^a-zA-Z0-9]", ""));
                if (!examsTimes.ContainsKey(key))
                    examsTimes.Add(key, scheduledAt);
            }
        }

        // update enrollments

        // 1. load them
        var enrollments = await db.ExamEnrollments
            .Include(e => e.Student)
            .Include(e => e.Course)
            .ToListAsync();


        // 2. update them
        int missing = 0;
        List<MissingEnrollment> missingEnrollments = new List<MissingEnrollment>();
        foreach (var e in enrollments)
        {
            var key = (e.Course.Code, e.Student.DepartmentName);

            if (examsTimes.TryGetValue(key, out var scheduledAt))
            {
                e.ScheduledAt = scheduledAt;
                continue;
            }
            else
            {
                // people take exams for second time (take it with other departments)
                List<(string, string)> remainingKeys = new List<(string, string)>() { (key.Code, "General"), (key.Code, "IS"), (key.Code, "CS"), (key.Code, "SC"), (key.Code, "CSys") };
                remainingKeys = remainingKeys.Except(new[] { key }).ToList();

                bool found = false;
                foreach (var remainingKey in remainingKeys)
                {
                    if (examsTimes.TryGetValue(remainingKey, out var remainingscheduledAt))
                    {
                        e.ScheduledAt = remainingscheduledAt;
                        found = true;
                        break;
                    }
                }
                // not found in any department
                if (!found)
                {
                    missing++;
                    missingEnrollments.Add(new MissingEnrollment(key.Code, key.DepartmentName, e.Student.Level, e.Student.StudentNumber));
                }
            }
  


        }
        // 3. save 
        var stopwatch = Stopwatch.StartNew();

        await db.BulkUpdateAsync(enrollments);

        stopwatch.Stop();
        Console.WriteLine($"From (Seed.SeedExamTime) => Updated {enrollments.Count} enrollments in {stopwatch.ElapsedMilliseconds} ms");

        Console.WriteLine($"From (Seed.SeedExamTime) => Missing enrollments = {missing}\n\n");
        foreach (var item in missingEnrollments)
        {
            Console.WriteLine($"CourseCode = {item.CourseCode}, Department = {item.Department}, Level = {item.Level}, StudentNumber = {item.StudentNumber}");
        }
    }
    async public static Task DeleteAll(GadwalakDbContext db)
    {
        await db.Students.ExecuteDeleteAsync();
        await db.Courses.ExecuteDeleteAsync();
        await db.ExamEnrollments.ExecuteDeleteAsync();
    }

    async public static Task SeedAll(GadwalakDbContext db)
    {
        List<Student> studentsList = new List<Student>();
        List<Course> coursesList = new List<Course>();
        List<ExamEnrollment> enrollmentsList = new List<ExamEnrollment>();

        await Students(db, studentsList);
        await Courses(db, coursesList);

        await Enrollments(db, enrollmentsList);

        await SeedExamTime(db);
        
    }
}
public record MissingEnrollment(string CourseCode, string Department, int Level, string StudentNumber);