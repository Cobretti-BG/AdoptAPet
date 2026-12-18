namespace AdoptAPet.Data.Configuration
{
    using Microsoft.EntityFrameworkCore;
    using Microsoft.EntityFrameworkCore.Metadata.Builders;

    using Models;

    using static Common.EntityValidation.AdoptionRequest;
    public class AdoptionRequestConfiguration
        : IEntityTypeConfiguration<AdoptionRequest>
    {
        public void Configure(EntityTypeBuilder<AdoptionRequest> builder)
        {
            builder.HasKey(r => r.Id);

            builder.Property(r => r.Message)
                .IsRequired()
                .HasMaxLength(MessageMaxLength);

            builder.Property(r => r.Status)
                .IsRequired();

            builder.Property(r => r.CreatedOn)
                .IsRequired();

            builder.Property(r => r.ContactPhoneNumber)
                .HasMaxLength(30)
                .IsRequired(false);

            builder.HasIndex(r => new
            {
                r.PetId,
                r.ApplicantId
            })
                .IsUnique()
                .HasFilter("[Status] = 0");

            builder.HasOne(r => r.Applicant)
                .WithMany(u => u.AdoptionRequests)
                .HasForeignKey(r => r.ApplicantId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}