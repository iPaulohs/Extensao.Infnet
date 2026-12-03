using Geekhub.Backend.Domain.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Geekhub.Backend.Infrastructure.DatabaseAdapter.ModelsConfiguration;

public class MediaRatingConfiguration : IEntityTypeConfiguration<MediaRating>
{
    public void Configure(EntityTypeBuilder<MediaRating> builder)
    {
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Score)
            .IsRequired();

        builder.Property(x => x.Comment)
            .HasMaxLength(1000);

        builder.HasIndex(x => new { x.UserId, x.TmdbId, x.MediaType })
            .IsUnique();

        builder.HasQueryFilter(x => x.User.DeletedAt == null);

        builder.HasOne(x => x.User)
            .WithMany()
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
