namespace GadwalakMimic.Entities;

public class Student
{

    public int Id { get; set; }
    public string Name { get; set; } = "";

    public string StudentNumber { get; set; }
    public int Level { get; set; }

    public string DepartmentName { get; set; } = "";
    public List<ExamEnrollment> ExamEnrollments { get; set; } = new List<ExamEnrollment>();
    public Student(string name, string studentNumber, int level, string departmentName)
    {
        Name = name;
        StudentNumber = studentNumber;
        Level = level;
        DepartmentName = departmentName;
    }

}
