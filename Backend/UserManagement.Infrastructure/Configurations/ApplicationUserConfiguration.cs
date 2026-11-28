using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UserManagement.Domain;

namespace UserManagement.Infrastructure.Configurations
{
    public class ApplicationUserConfiguration : IEntityTypeConfiguration<ApplicationUser>
    {
        public void Configure(EntityTypeBuilder<ApplicationUser> builder)
        {
            builder.HasIndex(u => u.NationalId)
                .IsUnique()
                .HasFilter("[NationalId] IS NOT NULL"); ;

            builder.HasIndex(u => u.Email)
                .IsUnique();   
        }
    }
}