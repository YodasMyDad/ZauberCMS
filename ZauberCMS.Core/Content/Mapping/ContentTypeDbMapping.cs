using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ZauberCMS.Core.Content.Models;
using ZauberCMS.Core.Extensions;

namespace ZauberCMS.Core.Content.Mapping;

internal class ContentTypeDbMapping : IEntityTypeConfiguration<ContentType>
{
    public void Configure(EntityTypeBuilder<ContentType> builder)
    {
        builder.ToTable("ZauberContentTypes");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).IsRequired();
        builder.Property(x => x.Name).HasMaxLength(1000);
        builder.Property(x => x.Description).HasMaxLength(1500);
        builder.Property(x => x.Alias).HasMaxLength(1000);
        builder.Property(x => x.Icon).HasMaxLength(100);
        builder.Property(x => x.BlockLabel).HasMaxLength(1000);
        builder.Property(x => x.DateCreated).IsRequired();
        builder.Property(x => x.DateUpdated).IsRequired();
        // Lists without a length: 2,000 characters held 51 allowed child types or compositions, 4,000 some 30 tabs or
        // 50 views, and a type with more could not be saved (ZA-439, D288)
        builder.Property(e => e.AllowedChildContentTypes).ToJsonConversion(null);
        builder.Property(e => e.AvailableContentViews).ToJsonConversion(null);
        builder.Property(e => e.CompositionIds).ToJsonConversion(null);
        builder.Property(e => e.Tabs).ToJsonConversion(null);
        
        builder.Property(e => e.ContentProperties).ToJsonConversion(null);
        
        builder.HasOne(d => d.LastUpdatedBy)
            .WithMany()
            .HasForeignKey(d => d.LastUpdatedById)
            .OnDelete(DeleteBehavior.NoAction);
        
        builder.HasIndex(x => x.Name).HasDatabaseName("IX_ZauberContentTypes_Name");
        builder.HasIndex(x => x.Alias).HasDatabaseName("IX_ZauberContentTypes_Alias");
    }
}