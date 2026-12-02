using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace ZauberCMS.Core.Extensions;

public class SlugHelper(SlugHelper.Config? config)
{
    private Config Configuration { get; } = config ?? new Config();

    public SlugHelper() :
        this(new Config())
    {
    }

    public string GenerateSlug(string? str)
    {
        if (!str.IsNullOrWhiteSpace())
        {
            if (Configuration is { UseCamelCase: false, ForceLowerCase: true })
            {
                str = str.ToLowerInvariant();
            }

            str = CleanWhiteSpace(str, Configuration.CollapseWhiteSpace);
            if (Configuration.UseCamelCase)
            {
                str = ToCamelCase(RemoveDiacritics(str));
            }

            str = ApplyReplacements(str, Configuration.CharacterReplacements);
            str = RemoveDiacritics(str);
            str = DeleteCharacters(str, Configuration.DeniedCharactersRegex);
            return str;
        }

        return string.Empty;
    }

    private static string CleanWhiteSpace(string str, bool collapse)
    {
        return Regex.Replace(str, collapse ? @"\s+" : @"\s", " ");
    }

    // An alias as Umbraco makes one from a name (toCamelCase): the first word starts lower case, each word after it
    // upper case, the rest as typed; "Social sharing" is socialSharing, "Copy of Article" copyOfArticle (ZA-1060: the
    // words were only run together, "Socialsharing")
    private static string ToCamelCase(string str)
    {
        // Words are what lies between anything not a letter or a digit: "my (new) field" is myNewField
        var words = Regex.Split(str, @"[^\p{L}\p{N}]+").Where(w => w.Length > 0).ToArray();
        var sb = new StringBuilder(str.Length);
        for (var i = 0; i < words.Length; i++)
        {
            var word = words[i];
            sb.Append(i == 0 ? char.ToLowerInvariant(word[0]) : char.ToUpperInvariant(word[0]));
            sb.Append(word, 1, word.Length - 1);
        }

        return sb.ToString();
    }

    // Thanks http://stackoverflow.com/a/249126!
    private static string RemoveDiacritics(string str)
    {
        var stFormD = str.Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder();

        foreach (var t in stFormD)
        {
            var uc = CharUnicodeInfo.GetUnicodeCategory(t);
            if (uc != UnicodeCategory.NonSpacingMark)
            {
                sb.Append(t);
            }
        }

        return sb.ToString().Normalize(NormalizationForm.FormC);
    }

    private static string ApplyReplacements(string str, Dictionary<string, string> replacements)
    {
        var sb = new StringBuilder(str);

        foreach (var replacement in replacements)
            sb.Replace(replacement.Key, replacement.Value);

        return sb.ToString();
    }

    private static string DeleteCharacters(string str, string regex)
    {
        return Regex.Replace(str, regex, "");
    }

    public class Config
    {
        public Dictionary<string, string> CharacterReplacements { get; set; } = new() { { " ", "-" } };
        public bool ForceLowerCase { get; set; } = true;
        public bool CollapseWhiteSpace { get; set; } = true;
        /// <summary>
        /// Makes the slug camel case, as an alias (Umbraco's way): the first word lower case, each word after it
        /// starting upper case, with nothing between them ("Hero image" is heroImage). Not lower cased otherwise.
        /// </summary>
        public bool UseCamelCase { get; set; }
        public string DeniedCharactersRegex { get; set; } = @"[^a-zA-Z0-9\-_]";
    }
}