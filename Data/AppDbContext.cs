using Microsoft.EntityFrameworkCore;
using Dav4BokaroDotNet.Models;

namespace Dav4BokaroDotNet.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options)
            : base(options)
        {
        }

        public DbSet<LoginAttempt> LoginAttempts { get; set; } = null!;
        public DbSet<Registration> Registrations { get; set; } = null!;
        public DbSet<DropdownOption> DropdownOptions { get; set; } = null!;
        public DbSet<StreamSubjectOption> StreamSubjectOptions { get; set; } = null!;
        public DbSet<SiblingDetail> SiblingDetails { get; set; } = null!;
        public DbSet<PortalSetting> PortalSettings { get; set; } = null!;
    }
}
