using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace ZauberCMS.Core.Tests.Data;

/// <summary>
/// ZA-387: no query runs synchronously inside an async method (Docs/Standards.md §3: a sync query blocks the
/// circuit's or the request's thread for the database round trip). The packaged projects' C# is compiled with Roslyn
/// and every async method, async local function and async lambda (and the plain lambdas inside them, which run on
/// that path) is searched for: an operator that runs an <see cref="IQueryable"/> (<c>ToList</c>,
/// <c>FirstOrDefault</c>, <c>Any</c>, <c>Count</c>, <c>AsEnumerable</c>, …), a <c>foreach</c> over one, or an EF Core
/// method that has an <c>…Async</c> twin (<c>SaveChanges</c>, <c>Find</c>, <c>BeginTransaction</c>, <c>Commit</c>,
/// …). An operator inside an expression-tree lambda is part of the query's SQL and is not a hit.
/// </summary>
public sealed class AsyncQueryGuardTests
{
    private static readonly string[] PackagedProjects =
        ["ZauberCMS.Core", "ZauberCMS.Components", "ZauberCMS.Routing", "ZauberCMS"];

    // Not a round trip: EF Core's advice is the sync Add/AddRange (their Async twins exist only for special value
    // generators); GenerateCacheKey and ToQueryString only translate the query to SQL; GetService reads EF's services
    private static readonly HashSet<string> SyncByDesign = new(StringComparer.Ordinal)
    {
        "Add", "AddRange", "Attach", "AttachRange", "Update", "UpdateRange", "Remove", "RemoveRange", "Entry",
        "AsQueryable", "AsAsyncEnumerable", "ToQueryString", "GenerateCacheKey", "GetService", "GetType", "Equals",
        "GetHashCode", "ToString",
    };

    [Fact]
    public void ZA387_no_async_method_in_the_packages_runs_a_query_synchronously()
    {
        var root = RepositoryRoot();
        var hits = new List<string>();

        // Core alone (it holds the DbContext and every service); the other three against Core's built assembly
        foreach (var group in new[] { PackagedProjects[..1], PackagedProjects[1..] })
        {
            var trees = group.SelectMany(project => SourceTrees(root, project)).ToList();
            var compilation = Compile(trees, excludeAssemblies: group);
            hits.AddRange(FindSyncQueries(compilation).Select(hit => hit.Describe(root)));

            if (group.Contains("ZauberCMS.Core"))
            {
                // A call that does not bind is not seen: Core must compile but for the source generators' partial
                // methods (Regex, LoggerMessage) and its one Razor page, which the guard does not run
                var errors = compilation.GetDiagnostics(TestContext.Current.CancellationToken)
                    .Where(d => d.Severity == DiagnosticSeverity.Error && d.Id != "CS8795")
                    .Select(d => d.ToString())
                    .ToList();
                Assert.True(errors.Count <= 5, "Core does not compile for the guard:" + Environment.NewLine +
                                               string.Join(Environment.NewLine, errors.Take(20)));
            }
        }

        Assert.True(hits.Count == 0,
            "A query run synchronously inside an async method (use the …Async operator with the method's token):"
            + Environment.NewLine + string.Join(Environment.NewLine, hits));
    }

    [Fact]
    public void ZA387_the_guard_finds_a_sync_query_and_passes_an_async_one_and_a_translated_operator()
    {
        // The guard must be able to fail: a fixture with every kind of hit, and what must not be one
        const string source = """
            using System;
            using System.Collections.Generic;
            using System.Linq;
            using System.Threading;
            using System.Threading.Tasks;
            using Microsoft.EntityFrameworkCore;
            using ZauberCMS.Core.Data;

            public sealed class Item { public int Id { get; set; } }

            public sealed class Db(DbContextOptions options) : DbContext(options)
            {
                public DbSet<Item> Items => Set<Item>();
            }

            public static class Service
            {
                public static async Task<int> Mixed(Db db, IZauberDbContext zauber, CancellationToken token)
                {
                    var first = db.Items.FirstOrDefault(x => x.Id == 1);                  // hit: Queryable operator
                    var list = db.Items.Where(x => x.Id > 1).ToList();                    // hit: ToList of a query
                    foreach (var item in db.Items) { }                                    // hit: sync enumeration
                    db.SaveChanges();                                                     // hit: SaveChangesAsync exists
                    zauber.SaveChanges();                                                 // hit: through ZauberCMS's interface
                    var counts = new[] { 1, 2 }.Select(id => db.Items.Count(x => x.Id == id)).ToList(); // hit: in a plain lambda
                    db.Items.RemoveRange(db.Items.Where(x => x.Id > 5));                  // hit: enumerated as a list
                    var ok = await db.Items.AnyAsync(x => db.Items.Any(y => y.Id == x.Id), token);  // the inner Any is SQL
                    var both = await db.Items.Concat(db.Items.Where(x => x.Id > 2)).CountAsync(token); // one query
                    var local = new[] { 1, 2 }.ToList().FirstOrDefault();                 // not a query
                    db.Items.Add(new Item());                                             // EF's advice: sync Add
                    Func<Task<int>> later = async () => { await Task.Yield(); return db.Items.Count(); }; // hit: async lambda
                    return first?.Id ?? list.Count + counts.Count + (ok ? 1 : 0) + local + both + await later();
                }

                public static void Outer(Db db)
                {
                    async Task<bool> InnerAsync() { await Task.Yield(); return db.Items.Any(); } // hit: async local function
                    bool Inner() => db.Items.Any();                                       // a sync local function may
                    _ = InnerAsync();
                    _ = Inner();
                }

                public static int NotAsync(Db db) => db.Items.Count();                    // a sync method may
            }
            """;
        var fixture = CSharpSyntaxTree.ParseText(source, ParseOptions, path: "Fixture.cs",
            cancellationToken: TestContext.Current.CancellationToken);
        var compilation = Compile([fixture], excludeAssemblies: []);
        Assert.Empty(compilation.GetDiagnostics(TestContext.Current.CancellationToken)
            .Where(d => d.Severity == DiagnosticSeverity.Error).Select(d => d.ToString()));

        var hits = FindSyncQueries(compilation).Select(hit => hit.Code).ToList();

        Assert.Equal(
        [
            "db.Items.FirstOrDefault(x => x.Id == 1)",
            "db.Items.Where(x => x.Id > 1).ToList()",
            "foreach … in db.Items",
            "db.SaveChanges()",
            "zauber.SaveChanges()",
            "db.Items.Count(x => x.Id == id)",
            "db.Items.Where(x => x.Id > 5)",
            "db.Items.Count()",
            "db.Items.Any()",
        ], hits);
    }

    private sealed record Hit(string Path, int Line, string Code)
    {
        public string Describe(string root) => $"{System.IO.Path.GetRelativePath(root, Path)}:{Line}: {Code}";
    }

    private static readonly CSharpParseOptions ParseOptions = new(LanguageVersion.Latest);

    // What an async operator returns: a method returning one of these does not block
    private static readonly string[] AsyncResultTypes =
    [
        "System.Threading.Tasks.Task", "System.Threading.Tasks.Task`1", "System.Threading.Tasks.ValueTask",
        "System.Threading.Tasks.ValueTask`1", "System.Collections.Generic.IAsyncEnumerable`1",
    ];

    private static IEnumerable<Hit> FindSyncQueries(CSharpCompilation compilation)
    {
        var queryable = compilation.GetTypeByMetadataName("System.Linq.IQueryable")
                        ?? throw new InvalidOperationException("System.Linq.IQueryable is not referenced.");
        var asyncResults = AsyncResultTypes
            .Select(compilation.GetTypeByMetadataName)
            .OfType<INamedTypeSymbol>()
            .ToList();

        bool IsQuery(ITypeSymbol? type) =>
            type != null && (SymbolEqualityComparer.Default.Equals(type, queryable) ||
                             type.AllInterfaces.Any(i => SymbolEqualityComparer.Default.Equals(i, queryable)));

        bool IsAsyncResult(ITypeSymbol type) =>
            type is INamedTypeSymbol named &&
            asyncResults.Any(t => SymbolEqualityComparer.Default.Equals(named.OriginalDefinition, t));

        foreach (var tree in compilation.SyntaxTrees)
        {
            var model = compilation.GetSemanticModel(tree);
            foreach (var node in tree.GetRoot().DescendantNodes())
            {
                var hit = node switch
                {
                    InvocationExpressionSyntax invocation => RunsQuery(invocation, model),
                    ForEachStatementSyntax loop when loop.AwaitKeyword.IsKind(SyntaxKind.None) =>
                        IsQuery(model.GetTypeInfo(loop.Expression).Type),
                    ArgumentSyntax argument => EnumeratedAsList(argument, model),
                    _ => false,
                };

                if (hit && OnAsyncPath(node, model))
                {
                    yield return new Hit(tree.FilePath, node.GetLocation().GetLineSpan().StartLinePosition.Line + 1,
                        node is ForEachStatementSyntax loop ? $"foreach … in {loop.Expression}" : node.ToString());
                }
            }
        }

        // A query given where a list is taken (RemoveRange(query), new List<T>(query), string.Join) is enumerated
        // there, synchronously; one given to an operator that composes a query (Queryable.Concat) is not
        bool EnumeratedAsList(ArgumentSyntax argument, SemanticModel model)
        {
            var info = model.GetTypeInfo(argument.Expression);
            if (!IsQuery(info.Type) || IsQuery(info.ConvertedType) || info.ConvertedType == null ||
                info.ConvertedType.SpecialType is SpecialType.System_Object or SpecialType.System_String ||
                !info.ConvertedType.AllInterfaces.Any(i => i.SpecialType == SpecialType.System_Collections_IEnumerable))
            {
                return false;
            }

            return argument.Parent?.Parent is not InvocationExpressionSyntax invocation ||
                   model.GetSymbolInfo(invocation).Symbol is not IMethodSymbol method || !IsQuery(method.ReturnType);
        }

        bool RunsQuery(InvocationExpressionSyntax invocation, SemanticModel model)
        {
            var info = model.GetSymbolInfo(invocation);
            if ((info.Symbol ?? info.CandidateSymbols.FirstOrDefault()) is not IMethodSymbol method ||
                SyncByDesign.Contains(method.Name) || method.Name.EndsWith("Async", StringComparison.Ordinal) ||
                IsAsyncResult(method.ReturnType))
            {
                return false;
            }

            // The receiver: `query.ToList()` (an extension or instance call) or `Queryable.ToList(query)`
            ITypeSymbol? receiver = invocation.Expression is MemberAccessExpressionSyntax access &&
                                    (method.ReducedFrom != null || !method.IsStatic)
                ? model.GetTypeInfo(access.Expression).Type
                : method.IsExtensionMethod && invocation.ArgumentList.Arguments.Count > 0
                    ? model.GetTypeInfo(invocation.ArgumentList.Arguments[0].Expression).Type
                    : null;

            // An operator that runs the query (anything a query gives that is not itself a query)
            if (IsQuery(receiver) && !IsQuery(method.ReturnType))
            {
                return true;
            }

            // A method with an …Async twin on EF Core's types (SaveChanges, Find, BeginTransaction, Commit, Migrate,
            // Load, …) or on a context of ZauberCMS's own (IZauberDbContext.SaveChanges: it has SaveChangesAsync)
            var declaring = (method.ReducedFrom ?? method).ContainingType;
            var isContext = declaring.ContainingNamespace.ToDisplayString().StartsWith("Microsoft.EntityFrameworkCore", StringComparison.Ordinal) ||
                            declaring.GetMembers("SaveChangesAsync").Any();
            return isContext && declaring.GetMembers(method.Name + "Async").Any();
        }
    }

    // The code runs on an async path when the nearest function that is not a plain lambda is async. A plain lambda
    // (Select, ForEach) runs on its caller's path; a lambda made an expression tree is the query's SQL, not code.
    private static bool OnAsyncPath(SyntaxNode node, SemanticModel model)
    {
        foreach (var ancestor in node.Ancestors())
        {
            switch (ancestor)
            {
                case AnonymousFunctionExpressionSyntax lambda:
                    if (model.GetTypeInfo(lambda).ConvertedType is INamedTypeSymbol { Name: "Expression", ContainingNamespace: var ns } &&
                        ns.ToDisplayString() == "System.Linq.Expressions")
                    {
                        return false;
                    }

                    if (lambda.AsyncKeyword.IsKind(SyntaxKind.AsyncKeyword))
                    {
                        return true;
                    }

                    break;
                case LocalFunctionStatementSyntax local:
                    return local.Modifiers.Any(SyntaxKind.AsyncKeyword);
                case MethodDeclarationSyntax method:
                    return method.Modifiers.Any(SyntaxKind.AsyncKeyword);
                case BaseMethodDeclarationSyntax or AccessorDeclarationSyntax or PropertyDeclarationSyntax
                    or FieldDeclarationSyntax:
                    return false;
            }
        }

        return false;
    }

    private static IEnumerable<SyntaxTree> SourceTrees(string root, string project)
    {
        var directory = Path.Combine(root, project);
        var separator = Path.DirectorySeparatorChar;
        var sources = Directory.EnumerateFiles(directory, "*.cs", SearchOption.AllDirectories)
            .Where(path => !path.Contains($"{separator}obj{separator}", StringComparison.Ordinal) &&
                           !path.Contains($"{separator}bin{separator}", StringComparison.Ordinal) &&
                           !path.Contains($"{separator}Migrations{separator}", StringComparison.Ordinal));

        // The SDK's implicit global usings (System.Linq among them) are generated into obj by the build
        var globalUsings = Directory.EnumerateFiles(Path.Combine(directory, "obj"), $"{project}.GlobalUsings.g.cs",
                               SearchOption.AllDirectories).FirstOrDefault()
                           ?? throw new InvalidOperationException($"Build {project} first: its GlobalUsings.g.cs is not in obj.");

        return sources.Append(globalUsings)
            .Select(path => CSharpSyntaxTree.ParseText(File.ReadAllText(path), ParseOptions, path));
    }

    private static CSharpCompilation Compile(IEnumerable<SyntaxTree> trees, IReadOnlyCollection<string> excludeAssemblies)
    {
        // The framework (the test's own runtime) and every assembly next to the tests, except the ones compiled here
        var framework = ((string?)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES") ?? "").Split(Path.PathSeparator);
        var local = Directory.EnumerateFiles(AppContext.BaseDirectory, "*.dll");
        var references = framework.Concat(local)
            .Where(path => path.Length > 0 && !excludeAssemblies.Contains(Path.GetFileNameWithoutExtension(path)))
            .Where(path => !Path.GetFileName(path).StartsWith("ZauberCMS.Core.Tests", StringComparison.Ordinal))
            .DistinctBy(Path.GetFileName, StringComparer.OrdinalIgnoreCase)
            .Select(path => MetadataReference.CreateFromFile(path));

        return CSharpCompilation.Create("AsyncQueryGuard", trees, references,
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, nullableContextOptions: NullableContextOptions.Enable));
    }

    private static string RepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory != null && !File.Exists(Path.Combine(directory.FullName, "ZauberCMS.sln")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new InvalidOperationException("ZauberCMS.sln not found above the test output.");
    }
}
