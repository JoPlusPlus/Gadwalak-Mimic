using System.Diagnostics;
using System.Text.Json;
using GadwalakMimic.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
namespace GadwalakMimic;

public class Program
{
    async public static Task Main(string[] args)
    {
        // Config DB
        var configuation = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.json")
            .Build();

        var connectionString = configuation.GetConnectionString("DefaultConnection");

        var builder = Host.CreateApplicationBuilder();

        builder.Logging.AddFilter("Microsoft.EntityFrameworkCore.Database.Command", LogLevel.Warning);

        builder.Services.AddDbContext<GadwalakDbContext>(option => option.UseSqlServer(connectionString));

        var host = builder.Build();

        await using var scope = host.Services.CreateAsyncScope();

        var db = scope.ServiceProvider.GetRequiredService<GadwalakDbContext>();

        // ====================================================================================================


        //await Seed.DeleteAll(db);
        await Seed.SeedAll(db);
        




        var outputDir = @"E:\Backend(.NET)\Coding\GadwalakMimic\wwwroot\data";
        Directory.CreateDirectory(outputDir);

        var options = new JsonSerializerOptions
        {
            WriteIndented = true,
            Encoder = System.Text.Encodings.Web.JavaScriptEncoder
            .Create(System.Text.Unicode.UnicodeRanges.All)
        };


        var stopwatch = Stopwatch.StartNew();

        // load all enrollments
        var rows = await db.ExamEnrollments
            .Select(e => new ExamEnrollmentDto
            {
                StudentNumber = e.Student.StudentNumber,
                Name = e.Student.Name,
                Level = e.Student.Level,
                Department = e.Student.DepartmentName,
                CourseCode = e.Course.Code,
                CourseName = e.Course.Name,
                ScheduledAt = e.ScheduledAt,
                Location = e.Location,
                Duration = e.Duration
            })
            .ToListAsync();

        stopwatch.Stop();
        Console.WriteLine($"From (Program.Main) => Read {rows.Count} enrollments in {stopwatch.ElapsedMilliseconds} ms.");


        // export one json per enrollment
        foreach (var group in rows.GroupBy(r => r.StudentNumber))
        {
            var first = group.First();

            var json = JsonSerializer.Serialize(new
            {
                name = first.Name,
                studentNumber = group.Key,
                level = first.Level,
                department = first.Department,
                exams = group.OrderBy(x => x.ScheduledAt).Select(x => new
                {
                    courseCode = x.CourseCode,
                    courseName = x.CourseName,
                    scheduledAt = x.ScheduledAt,
                    location = x.Location,
                    duration = x.Duration
                })
            }, options);

            await File.WriteAllTextAsync(Path.Combine(outputDir, group.Key + ".json"), json);
        }

        Console.WriteLine($"From (Program.Main) => Exported {rows.Select(r => r.StudentNumber).Distinct().Count()} students.");
        Console.ResetColor();
    }

}

public class ExamEnrollmentDto
{
    public string StudentNumber { get; set; } = "";
    public string Name { get; set; } = "";
    public int Level { get; set; }
    public string Department { get; set; } = "";
    public string CourseCode { get; set; } = "";
    public string CourseName { get; set; } = "";
    public DateTime? ScheduledAt { get; set; }
    public string Location { get; set; } = "";
    public int Duration { get; set; }
}