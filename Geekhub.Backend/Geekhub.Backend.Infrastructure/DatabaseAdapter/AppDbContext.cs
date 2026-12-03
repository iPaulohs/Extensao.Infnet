using Geekhub.Backend.Domain.Models;
using Microsoft.EntityFrameworkCore;

namespace Geekhub.Backend.Infrastructure.DatabaseAdapter;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<User> Users { get; set; }
    public DbSet<MediaList> MediaLists { get; set; }
    public DbSet<MediaListItem> MediaListItems { get; set; }
    public DbSet<MediaListGuest> MediaListGuests { get; set; }
    public DbSet<MediaRating> MediaRatings { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }
}
