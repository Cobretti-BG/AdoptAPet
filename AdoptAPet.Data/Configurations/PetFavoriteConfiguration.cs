namespace AdoptAPet.Data.Configuration
{
    using Microsoft.EntityFrameworkCore;
    using Microsoft.EntityFrameworkCore.Metadata.Builders;
    
    using Models;

    public class PetFavoriteConfiguration
        : IEntityTypeConfiguration<PetFavorite>
    {
        public void Configure(EntityTypeBuilder<PetFavorite> builder)
        {
            builder.HasKey(f => f.Id);

            builder.Property(f => f.CreatedOn)
                .IsRequired();

            builder.HasIndex(f => new { f.UserId, f.PetId })
                .IsUnique();

            builder.HasOne(f => f.User)
                .WithMany(u => u.Favorites)
                .HasForeignKey(f => f.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasOne(f => f.Pet)
                .WithMany(p => p.Favorites)
                .HasForeignKey(f => f.PetId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
