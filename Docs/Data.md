# Data & Migrations

Paths relative to `ZauberCMS.Core/`. **Rule: don't add tables or columns unless genuinely unavoidable** — prefer
existing JSON/property-value storage. Schema changes need sign-off.

## Contexts

| Provider (`Zauber:DatabaseProvider`) | Context | Migrations folder |
| --- | --- | --- |
| `Sqlite` (also when the key is missing) | `Data/SqliteZauberDbContext.cs` | `Data/Migrations/SqLite/` |
| `SqlServer` | `Data/ZauberDbContext.cs` | `Data/Migrations/SqlServer/` |
| `PostgreSql` | `Data/PostgreSqlZauberDbContext.cs` | `Data/Migrations/PostgreSql/` |

- All inherit `Data/ZauberDbContextBase.cs` (`IdentityDbContext<User, Role, Guid, …>`), exposed as `IZauberDbContext`.
- Each context configures itself in `OnConfiguring` from `Zauber:ConnectionString`; history table `ZauberMigrations`;
  split queries by default; `EnableSensitiveDataLogging` in DEBUG only.
- The SQL Server context generates SQL for compatibility level 150 (SQL Server 2019), which is what EF Core 10
  generated. EF Core 11's default is 160, and some `Skip`/`Take` and `Math.Min`/`Math.Max` translations then use
  `LEAST`/`GREATEST`, which a database on SQL Server 2019 or still at 150 rejects. `Zauber:SqlServerCompatibilityLevel`
  overrides it (160 for SQL Server 2022). The context reads it from configuration; a change in code is a start-up
  warning and does nothing (Roadmap D503). SQLite and PostgreSQL ignore it.
- `PendingModelChangesWarning` is **suppressed** → a forgotten migration does not fail anything. Drift is silent.
- Migrations are applied automatically, then every `ISeedData` runs (`InstallService.InitialiseDatabaseAsync`): at
  start-up when the site has a connection string, otherwise by the installer's database step. A new site ships
  with `DatabaseProvider` and `ConnectionString` empty → [Installer.md](Installer.md).
- Design-time factory (`Data/ZauberDesignTimeDbContextFactory.cs`) reads `../ZauberCMS/appsettings.json` (its connection string is empty; the tools never connect) relative to
  the working directory → run migrations from the **repo root**.

## Making a schema change

1. Model in `<Feature>/Models/X.cs`: `Id = Guid.NewGuid().NewSequentialGuid()`, `DateCreated`/`DateUpdated =
   DateTime.UtcNow`.
2. `<Feature>/Mapping/XDbMapping.cs`: an `internal` class implementing `IEntityTypeConfiguration<X>`; table name
   `Zauber`-prefixed. Mappings are picked up by `ApplyConfigurationsFromAssembly` **for the Core assembly only** —
   plugin assemblies can't add entities this way. They are not public API (ZA-092, [Standards.md](Standards.md) §1).
3. `DbSet<X>` in **both** `Data/IZauberDbContext.cs` and `Data/ZauberDbContextBase.cs`.
4. `MapTo` in `<Feature>/Mapping/XMappingExtensions.cs` (for service updates).
5. From repo root: `./migrations.ps1 -MigrationName AddXToY` → generates the migration for all three contexts and
   makes each new migration class `internal` (EF generates it public; EF finds internal ones, and `PublicApiTests`
   fails on a public migration). The design-time factories are internal too.
6. Review all three migrations + model snapshots, commit together. Never edit a generated migration by hand except to
   add data-preserving SQL that is valid on that provider.
7. Model-only changes (e.g. a concurrency token) still need a migration in all three so snapshots stay aligned —
   see `Data/Migrations/*/…_AddDateUpdatedConcurrencyToken.cs`.
8. EF Core 11's tools write a migration class named after its id (`_20261201221441_AddContentCreatedById`), file-scoped
   namespaces, and a `LastMigrationId` in each model snapshot. The first one (`AddContentCreatedById`) rewrote the three
   snapshots in that layout; that is the tool's output, not a hand edit. Two branches that each add a migration now
   conflict on `LastMigrationId`: remove one branch's migrations and make them again on top of the other's.

`migrations.ps1` parameters: `-MigrationName` (prompts if missing), `-ProjectPath`/`-StartupProject` (default
`ZauberCMS.Core`). It updates the global `dotnet-ef` tool first. To remove a bad migration, run
`dotnet ef migrations remove --context <Ctx> --project ZauberCMS.Core --startup-project ZauberCMS.Core` for **each** of
the three contexts.

## Mapping conventions

- FKs mostly `DeleteBehavior.NoAction` (avoids SQL Server multiple-cascade-path errors); delete children in code.
- JSON columns: `builder.Property(x => x.Prop).ToJsonConversion(maxLength | null)` (`Extensions/ValueConversionExtensions.cs`);
  `T : class, new()`, null → `new T()`, compared by serialisation, null length = max/text. Examples:
  `Content/Mapping/ContentTypeDbMapping.cs`, `Content/Mapping/ContentDbMapping.cs` (`Path` is JSON `List<Guid>`).
- Identity tables renamed to `Zauber*` in `ZauberDbContextBase.OnModelCreating`.
- Index names: follow the existing table's style; new indexes `IX_<Table>_<Column>`.
- `Content.DateUpdated` is a concurrency token.
- A property value points at its property by id (`ContentPropertyValue.ContentTypePropertyId`) and carries its alias, which
  pages read it by; drafts (`UnpublishedContent.JsonContent`) hold their values as JSON. A content type save keeps both
  in step: a renamed alias is written to the values and drafts of the types that use the property, a removed
  property's values are deleted
  ([Services.md](Services.md) "Content types and compositions", Roadmap PB).
- `Content.ContentTypeAlias` is its type's alias, stored on every page and block, in its drafts and in its version
  snapshots; a type save that changes the alias rewrites all of them, and a content save takes the type's (RB.8).
- `Content.CreatedById` (R3.11) is a nullable key to the users (`NoAction`, as users are erased, never removed), set
  when the item is created; rows from before it have none.

## Provider gotchas

- PostgreSQL `timestamp with time zone` requires `DateTimeKind.Utc`.
- PostgreSQL folds unquoted identifiers to lower case; EF creates quoted names. Raw SQL takes table and column names
  from the model and quotes them with `ISqlGenerationHelper` (see `DbContextExtensions.WhereJsonColumnContains`,
  behind `WherePathLike` and `WhereHasCompositionsUsing`); values are parameters.
- Index filters (`HasFilter`) are raw SQL too: the mappings use SQL Server/SQLite syntax (`[IsLatestDraft] = 1`) and
  `ZauberDbContextBase.OnModelCreating` replaces them for PostgreSQL (`"IsLatestDraft"`). Give every index on the same
  column its own name (`HasIndex(x => x.Col, "IX_…")`): unnamed `HasIndex` calls on one column collapse into one index.
- The PostgreSQL `Initial` migration was corrected once (it had SQL Server filter syntax, so a new PostgreSQL install
  failed — ZA-050, owner decision D14). That is the only hand edit to an existing migration; don't repeat it.
- Search: `x.Name.ToLower().Contains(term)` with the term lowered by `ToLowerInvariant()` (a server culture such as
  Turkish lowers `I` to `ı`).
- Column types differ per provider (`nvarchar(max)` vs `TEXT` vs `text`) — let EF generate them; don't hard-code
  `HasColumnType` unless all three are handled.
- Lengths: SQL Server and PostgreSQL refuse a value longer than its `HasMaxLength` column, SQLite stores it.
  `SaveChangesAndLog` refuses it first on all three, naming the field (`Data/ColumnLengths.cs`, ZA-361, Roadmap D281),
  so a length set in a mapping is the rule on every provider for what is saved through it. Identity's own stores
  (users, roles, logins, through `UserManager`/`RoleManager`), the installer and the seeders write without it: their
  values must fit by construction (a column that a picker can overfill is widened, as `Role.Icon` was, ZA-436). A
  length over 4,000 is no limit on SQL Server (EF makes the column `nvarchar(max)`). A column with an index of its own
  holds less than its length: at most 850 on SQL Server (a 1,700-byte index key; a 1,000-character `Name` fails there
  at 851) and 2,688 bytes of UTF-8 on PostgreSQL (a 2,704-byte B-tree entry: 1,000 Chinese characters fail). Index a
  long text column only when it is searched by its whole value: a dictionary text (`LanguageText.Value`, 1,000) has
  no index, as Umbraco's has none, so its 1,000 characters hold on all three (Roadmap D310).
- Case-sensitivity of `=`/`LIKE` differs (SQL Server CI collation, PostgreSQL case-sensitive, SQLite ASCII-only NOCASE).
- Verify schema and query changes on all three: the test suite runs the content, data-grid, media and user tests and
  `ProviderQueryTests` on a real PostgreSQL (Docker) and, with `ZAUBER_TEST_SQLSERVER` set, on SQL Server
  ([Standards.md](Standards.md) §9).
