using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ZauberCMS.Core.Languages.Models;

namespace ZauberCMS.Core.Languages.Mapping;

internal class LanguageTextDbMapping : IEntityTypeConfiguration<LanguageText>
{
    public void Configure(EntityTypeBuilder<LanguageText> builder)
    {
        builder.ToTable("ZauberLanguageTexts");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).IsRequired();
        // No index on the text: nothing looks a text up by its value, and an index of its own held it to 850
        // characters on SQL Server (Roadmap D310, ZP-120). Umbraco's LanguageTextDto.Value is 1,000, unindexed.
        builder.Property(x => x.Value).IsRequired().HasMaxLength(1000);
    }
}