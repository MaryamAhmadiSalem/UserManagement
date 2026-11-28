using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using UserManagement.Domain;

namespace UserManagement.Infrastructure.Configurations
{
    public class ApplicationUserTokenConfiguration : IEntityTypeConfiguration<ApplicationUserToken>
    {
        public void Configure(EntityTypeBuilder<ApplicationUserToken> builder)
        {
            builder.HasIndex(t => t.SessionId).IsUnique();
            builder.HasIndex(t => t.AccessTokenJti).IsUnique();
            builder.HasIndex(t => t.Value).IsUnique();

            builder.Property(t => t.Value).IsRequired();
            builder.Property(t => t.AccessTokenJti).IsRequired();
            builder.Property(t => t.RefreshTokenExpiresAt).IsRequired();
            builder.Property(t => t.CreatedAt).IsRequired();
        }
    }
}
