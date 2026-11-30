using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Sejily.API.Models.Entities;

namespace Sejily.API.Data.Configurations;

public class DoctorWorkplaceConfiguration : IEntityTypeConfiguration<DoctorWorkplace>
{
    public void Configure(EntityTypeBuilder<DoctorWorkplace> builder)
    {
        builder.HasKey(dw => new { dw.DoctorId, dw.WorkplaceId });
        
        builder.HasOne(dw => dw.Doctor)
            .WithMany(d => d.Workplaces)
            .HasForeignKey(dw => dw.DoctorId)
            .OnDelete(DeleteBehavior.NoAction);
        
        builder.HasOne(dw => dw.Workplace)
            .WithMany(w => w.Doctors)
            .HasForeignKey(dw => dw.WorkplaceId)
            .OnDelete(DeleteBehavior.NoAction);

        builder.HasData(
            new DoctorWorkplace
            {
                DoctorId = 9001,
                WorkplaceId = 9101,
                JoinedAt = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                IsPrimary = true
            },
            new DoctorWorkplace
            {
                DoctorId = 9001,
                WorkplaceId = 9102,
                JoinedAt = new DateTime(2026, 2, 1, 0, 0, 0, DateTimeKind.Utc),
                IsPrimary = false
            },
            new DoctorWorkplace
            {
                DoctorId = 9003,
                WorkplaceId = 9103,
                JoinedAt = new DateTime(2026, 1, 5, 0, 0, 0, DateTimeKind.Utc),
                IsPrimary = true
            },
            new DoctorWorkplace
            {
                DoctorId = 9003,
                WorkplaceId = 9101,
                JoinedAt = new DateTime(2026, 2, 5, 0, 0, 0, DateTimeKind.Utc),
                IsPrimary = false
            },
            new DoctorWorkplace
            {
                DoctorId = 9004,
                WorkplaceId = 9104,
                JoinedAt = new DateTime(2026, 1, 10, 0, 0, 0, DateTimeKind.Utc),
                IsPrimary = true
            },
            new DoctorWorkplace
            {
                DoctorId = 9004,
                WorkplaceId = 9102,
                JoinedAt = new DateTime(2026, 2, 10, 0, 0, 0, DateTimeKind.Utc),
                IsPrimary = false
            });
    }
}
