namespace GadwalakMimic.Entities;

public class ExamEnrollment
{

    public int Id { get; set; }
    public int StudentId { get; set; }
    public Student Student { get; set; }

    public int CourseId { get; set; }
    public Course Course { get; set; }

    public string Location { get; set; } = "";
    public DateTime? ScheduledAt { get; set; }

    public int Duration { get; set; } = 120;

    public ExamEnrollment(int studentId, int courseId, string location)
    {
        StudentId = studentId;
        CourseId = courseId;
        Location = location;
    }

}
