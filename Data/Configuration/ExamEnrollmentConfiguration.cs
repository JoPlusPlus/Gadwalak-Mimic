using GadwalakMimic.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GadwalakMimic.Data.Configuration;

public class ExamEnrollmentConfiguration : IEntityTypeConfiguration<ExamEnrollment>
{
    public void Configure(EntityTypeBuilder<ExamEnrollment> builder)
    {
        builder.HasIndex(e => new
        {
            e.StudentId,
            e.CourseId

        })
        .IsUnique();

        builder.Property("Duration").HasDefaultValue(120);
            
    }
}
