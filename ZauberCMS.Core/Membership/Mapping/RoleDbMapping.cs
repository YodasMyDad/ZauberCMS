using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ZauberCMS.Core.Extensions;
using ZauberCMS.Core.Membership.Models;

namespace ZauberCMS.Core.Membership.Mapping;

internal class RoleDbMapping : IEntityTypeConfiguration<Role>
{
    public void Configure(EntityTypeBuilder<Role> builder)
    {
        builder.Property(x => x.Description).HasMaxLength(200);
        // As a content type's icon: the role icon picker offers Material icon names longer than 20 (ZA-436)
        builder.Property(x => x.Icon).HasMaxLength(100);
        builder.Property(x => x.ConcurrencyStamp).HasMaxLength(3000);
        builder.Property(e => e.ExtendedData).ToJsonConversion(3000);
        builder.Property(e => e.Tabs).ToJsonConversion(4000);
        builder.Property(e => e.Properties).ToJsonConversion(null);
    }
}