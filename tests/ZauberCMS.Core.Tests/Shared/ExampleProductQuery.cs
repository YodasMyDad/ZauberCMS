using Microsoft.EntityFrameworkCore;
using ZauberCMS.Core.Shared;

namespace ZauberCMS.Core.Tests.Shared;

/// <summary>A plugin's own table, as the example query in Docs/AdminUI.md "Tree data" reads it.</summary>
public sealed class PluginProduct
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public string Name { get; set; } = "";

    public bool Archived { get; set; }
}

/// <summary>A plugin's own EF Core DbContext, on the site's database in the tests (its table made by them).</summary>
public sealed class ProductsDbContext(DbContextOptions<ProductsDbContext> options) : DbContext(options)
{
    public DbSet<PluginProduct> Products => Set<PluginProduct>();

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.Entity<PluginProduct>().ToTable("PluginProducts");
}

public sealed record Product(Guid Id, string Name);

public sealed record ProductPage(List<Product> Items, int Skip, int Total);

/// <summary>
/// The product query of Docs/AdminUI.md "Tree data" (ZP-181, Roadmap D411): the plugin's <c>IProductTreeService</c>
/// on its own DbContext (a context per call, from <c>AddDbContextFactory</c>), answering the example tree's pages and
/// <c>TreeLevelRequest.TargetId</c>. Its method is the docs' block as written there.
/// </summary>
public sealed class ExampleProductQuery(IDbContextFactory<ProductsDbContext> dbFactory)
{
    // ---- the docs' query ----

    public async Task<ProductPage> GetPageAsync(int skip, int take, Guid? targetId)
    {
        // A context per call: the tree asks again before an answer is in (its first follow, "Show more" meanwhile)
        await using var db = await dbFactory.CreateDbContextAsync();
        // The tree's order, then the id: an order with no ties, the same for every page and for the position
        var ordered = db.Products.AsNoTracking().Where(p => !p.Archived).OrderBy(p => p.Name).ThenBy(p => p.Id);
        var total = await ordered.CountAsync();
        if (targetId is { } id)
        {
            // Where the product is, read from the level's own ordered query (-1: it is not in the level)
            var index = await TreeLevelTarget.IndexOfAsync(ordered.Select(p => p.Id), id);
            List<Product> found = index < 0
                ? []
                : await ordered.Where(p => p.Id == id).Select(p => new Product(p.Id, p.Name)).ToListAsync();
            return new ProductPage(found, Math.Max(index, 0), total);
        }

        var items = await ordered.Skip(skip).Take(take).Select(p => new Product(p.Id, p.Name)).ToListAsync();
        return new ProductPage(items, skip, total);
    }
}
