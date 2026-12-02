using System.Text.RegularExpressions;

namespace ZauberCMS.Components.Tests.Admin;

public partial class TypographyGuardTests
{
    /// <summary>
    /// ZA-1151: a merge left the property settings' <c>@media (max-width: 768px)</c> block in zauber-components.css
    /// without its closing brace, so every rule after it (the Users pages', the type delete refusals') applied only at
    /// 768px and below, and nothing said so: a browser reads to the end of the file. Every stylesheet of ZauberCMS's
    /// (wwwroot/css and every .razor.css) closes every block it opens, and never closes one it did not.
    /// </summary>
    [Fact]
    public void ZA1151_every_stylesheet_closes_every_block_it_opens()
    {
        var components = Path.Combine(RepositoryRoot(), ComponentsFolder);
        var problems = new List<string>();
        foreach (var sheet in Directory.EnumerateFiles(Path.Combine(components, "wwwroot", "css"), "*.css")
                     .Concat(SourceFiles(components, "*.razor.css")))
        {
            // Comments and strings hold braces that are not blocks
            var css = Regex.Replace(File.ReadAllText(sheet), @"/\*.*?\*/|""(?:\\.|[^""\\])*""|'(?:\\.|[^'\\])*'",
                m => new string('\n', m.Value.Count(c => c == '\n')), RegexOptions.Singleline);
            var depth = 0;
            var line = 1;
            var opened = new Stack<int>();
            foreach (var c in css)
            {
                switch (c)
                {
                    case '\n':
                        line++;
                        break;
                    case '{':
                        depth++;
                        opened.Push(line);
                        break;
                    case '}':
                        depth--;
                        if (depth < 0)
                        {
                            problems.Add($"{Path.GetFileName(sheet)}:{line}: a closing brace with no block open");
                            depth = 0;
                        }
                        else
                        {
                            opened.Pop();
                        }

                        break;
                }
            }

            if (depth > 0)
            {
                problems.Add($"{Path.GetFileName(sheet)}: {depth} block(s) never closed, the outermost opened at line {opened.Last()}");
            }
        }

        Assert.True(problems.Count == 0, string.Join(Environment.NewLine, problems));
    }
}
