using DocumentFormat.OpenXml.Drawing.Charts;
using GadwalakMimic.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace GadwalakMimic.Data.Configuration;

public class StudentConfiguration : IEntityTypeConfiguration<Student>
{
    public void Configure(EntityTypeBuilder<Student> builder)
    {
        builder.Property(s => s.Name).IsRequired().HasMaxLength(100);
        builder.Property(s => s.DepartmentName).IsRequired().HasMaxLength(10);
        builder.Property(s => s.StudentNumber).IsRequired().HasMaxLength(20);

        builder.HasIndex(s => s.StudentNumber).IsUnique();
    }
}
