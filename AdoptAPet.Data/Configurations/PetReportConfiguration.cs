namespace AdoptAPet.Data.Configuration
{
    using Microsoft.EntityFrameworkCore;
    using Microsoft.EntityFrameworkCore.Metadata.Builders;
    
    using Models;

    public class PetReportConfiguration
        : IEntityTypeConfiguration<PetReport>
    {
        public void Configure(EntityTypeBuilder<PetReport> builder)
        {
            builder.HasKey(r => r.Id);

            builder.Property(r => r.Reason)
                .IsRequired();

            builder.Property(r => r.Status)
                .IsRequired()
                .IsConcurrencyToken();

            builder.Property(r => r.Description)
                .HasMaxLength(1000);

            builder.Property(r => r.CreatedOn)
                .IsRequired();

            builder.HasOne(r => r.Reporter)
                .WithMany(u => u.SubmittedReports)
                .HasForeignKey(r => r.ReporterId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasOne(r => r.Pet)
                .WithMany(p => p.Reports)
                .HasForeignKey(r => r.PetId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasIndex(r => new { r.ReporterId, r.PetId })
                .IsUnique()
                .HasFilter("[Status] = 0");
        }
    }
}