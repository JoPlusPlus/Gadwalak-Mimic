using GadwalakMimic.Entities;
using Microsoft.EntityFrameworkCore;

namespace GadwalakMimic.Data;

public class GadwalakDbContext : DbContext
{
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(GadwalakDbContext).Assembly);
    }
    public GadwalakDbContext(DbContextOptions<GadwalakDbContext> options) : base(options) { }

    public DbSet<ExamEnrollment> ExamEnrollments { get; set; }
    public DbSet<Student> Students { get; set; }
    public DbSet<Course> Courses { get; set; }

}
