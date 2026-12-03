using Geekhub.Backend.Domain.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Geekhub.Backend.Infrastructure.DatabaseAdapter.ModelsConfiguration;

public class MediaListConfiguration : IEntityTypeConfiguration<MediaList>
{
    public void Configure(EntityTypeBuilder<MediaList> builder)
    {
        builder.HasKey(x => x.Id);

        builder.Property(x => x.Title)
            .HasMaxLength(100)
            .IsRequired();

        builder.Property(x => x.Description)
            .HasMaxLength(500);

        builder.Property(x => x.Type)
            .IsRequired();

        builder.HasQueryFilter(x => x.Owner.DeletedAt == null);

        builder.HasOne(x => x.Owner)
            .WithMany()
            .HasForeignKey(x => x.OwnerId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(x => x.Items)
            .WithOne(x => x.MediaList)
            .HasForeignKey(x => x.MediaListId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(x => x.Guests)
            .WithOne(x => x.MediaList)
            .HasForeignKey(x => x.MediaListId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public class MediaListItemConfiguration : IEntityTypeConfiguration<MediaListItem>
{
    public void Configure(EntityTypeBuilder<MediaListItem> builder)
    {
        builder.HasKey(x => x.Id);

        builder.HasIndex(x => new { x.MediaListId, x.TmdbId, x.MediaType })
            .IsUnique();

        builder.HasQueryFilter(x => x.MediaList.Owner.DeletedAt == null);
    }
}

public class MediaListGuestConfiguration : IEntityTypeConfiguration<MediaListGuest>
{
    public void Configure(EntityTypeBuilder<MediaListGuest> builder)
    {
        builder.HasKey(x => new { x.MediaListId, x.GuestUserId });

        builder.HasQueryFilter(x => x.GuestUser.DeletedAt == null && x.MediaList.Owner.DeletedAt == null);

        builder.HasOne(x => x.GuestUser)
            .WithMany()
            .HasForeignKey(x => x.GuestUserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
