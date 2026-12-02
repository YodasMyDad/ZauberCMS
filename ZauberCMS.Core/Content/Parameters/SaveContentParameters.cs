using System.Collections.Generic;
using ZauberCMS.Core.Membership.Models;
using ZauberCMS.Core.Shared.Models;

namespace ZauberCMS.Core.Content.Parameters;

public class SaveContentParameters
{
    public Content.Models.Content? Content { get; set; }
    public List<Role> Roles { get; set; } = [];
    public bool UpdateContentRoles { get; set; }
    /// <summary>
    /// Save the item's own fields (name, URL, place in the tree, language, …) but not its property values. Use it
    /// for changes that are not an edit of the content: sort, move, restrict access, culture, restore. Such a save
    /// keeps a pending draft (<see cref="SaveUnpublishedOnly"/>); a save with property data replaces it.
    /// </summary>
    public bool ExcludePropertyData { get; set; }

    /// <summary>
    /// Store the values as a pending draft of a published item and leave the live item as it is, blocks included:
    /// edited blocks get drafts too. The draft, with its blocks' drafts, is published by the next save of the item
    /// that includes property data.
    /// </summary>
    public bool SaveUnpublishedOnly { get; set; }

    /// <summary>
    /// The blocks (nested content) that were added or edited anywhere below <see cref="Content"/>, saved with it as
    /// one change. Order does not matter, and a block the item's values no longer reach (removed, or its edit
    /// cancelled) is ignored. Blocks not listed are kept as stored. Which blocks the item has, and their order, comes
    /// from its block list values; blocks it no longer reaches are deleted. Ignored with
    /// <see cref="ExcludePropertyData"/>.
    /// </summary>
    public List<Content.Models.Content> Blocks { get; set; } = [];

    /// <summary>
    /// Check every block the item's values reach, and each block's settings row, with the discovered
    /// <c>IValidate&lt;Content&gt;</c> (a property's Required and pattern, and a site's own validators), as the admin
    /// checks a block in its panel, and refuse the save while one has a problem: nothing is stored, and each problem is
    /// an error keyed <c>ValidationFields.BlockPropertyValue(blockId, propertyId)</c> (<see cref="System.Guid.Empty"/>
    /// for one about the block as a whole; a settings row's under its block, with the settings field's property). Blocks the values no longer reach are not
    /// checked. Off by default: code that saves content (an import, a starter kit, a site's own code) is not checked,
    /// as the item's own values are not (Docs/Services.md "Validation"); the admin's editor, the tree's Publish and
    /// publish with descendants set it (UI redesign R4.18). Ignored with <see cref="ExcludePropertyData"/>.
    /// </summary>
    public bool ValidateBlocks { get; set; }

    /// <summary>
    /// Run the checks the save makes of the item's blocks before it writes anything, and stop there: the tree's limits
    /// and owners, the Block Lists' rules and, with <see cref="ValidateBlocks"/>, each block's values. Nothing is
    /// stored (no version, no audit row); the result succeeds when they pass, else it holds their messages, as a save
    /// would. The item's own fields, its place, URL and publish rules are not checked here (a save checks them as it
    /// stages the item). The admin asks it when the page itself is refused, so one summary lists every problem
    /// (UI redesign R4.18). With <see cref="ExcludePropertyData"/> there are no blocks to check: it succeeds.
    /// </summary>
    public bool CheckBlocksOnly { get; set; }

    /// <summary>
    /// The audit row a <see cref="SaveUnpublishedOnly"/> save writes with the draft, in the same save; a plain "Save
    /// only" writes none. A version restore of a published page sets it (R3.10).
    /// </summary>
    internal string? DraftAuditDescription { get; set; }

    /// <summary>The comment of the version the save makes, instead of the standard one (a version restore's).</summary>
    internal string? VersionComment { get; set; }

    /// <summary>
    /// The Block Lists' rules only warn, whatever the save changes: a version restore puts the lists back as they were
    /// saved, before a rule set since (UI redesign R4.7, RV-290), as Umbraco's rollback does not validate.
    /// </summary>
    internal bool BlockListRulesWarnOnly { get; set; }
}