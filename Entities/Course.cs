namespace GadwalakMimic.Entities;

public class Course
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Code { get; set; } = "";

    public List<ExamEnrollment> ExamEnrollments { get; set; } = new List<ExamEnrollment>();
    public Course(string name, string code)
    {
        Name = name;
        Code = code;
    }

}
