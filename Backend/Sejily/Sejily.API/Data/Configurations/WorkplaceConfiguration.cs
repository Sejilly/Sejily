using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Sejily.API.Models.Entities;
using Sejily.API.Models.Enums;

namespace Sejily.API.Data.Configurations;

public class WorkplaceConfiguration : IEntityTypeConfiguration<Workplace>
{
    public void Configure(EntityTypeBuilder<Workplace> builder)
    {
        builder.HasKey(w => w.WorkplaceId);
        
        builder.Property(w => w.Name).HasMaxLength(200).IsRequired();
        
        builder.Property(w => w.Type).HasMaxLength(150).IsRequired();
        
        builder.Property(w => w.Address).HasMaxLength(500).IsRequired();
        
        builder.Property(w => w.LicenseNumber).HasMaxLength(100).IsRequired();

        builder.HasData(
            new Workplace
            {
                WorkplaceId = 9101,
                Name = "Sejily General Hospital",
                Type = MedicalWorkplaceType.GovernmentHospital,
                Address = "1 Kasr El Ainy Street, Cairo",
                LicenseNumber = "GOV-SEED-9101"
            },
            new Workplace
            {
                WorkplaceId = 9102,
                Name = "Sejily Care Clinic",
                Type = MedicalWorkplaceType.PrivateClinic,
                Address = "20 Abbas El Akkad Street, Nasr City",
                LicenseNumber = "PRI-SEED-9102"
            },
            new Workplace
            {
                WorkplaceId = 9103,
                Name = "Sejily Children Medical Center",
                Type = MedicalWorkplaceType.MedicalCenter,
                Address = "7 Mostafa Kamel Street, Heliopolis",
                LicenseNumber = "MED-SEED-9103"
            },
            new Workplace
            {
                WorkplaceId = 9104,
                Name = "Sejily Heart Clinic",
                Type = MedicalWorkplaceType.PrivateClinic,
                Address = "44 El Thawra Street, Heliopolis",
                LicenseNumber = "PRI-SEED-9104"
            });
    }
}
