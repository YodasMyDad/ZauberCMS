using System.Globalization;

namespace ZauberCMS.Core.Localization;

/// <summary>One language's plural rules: the conditions of its categories in CLDR's order, <c>other</c> when none holds.</summary>
internal sealed class CldrPluralRuleSet(IReadOnlyList<(PluralCategory Category, CldrPluralCondition Condition)> rules)
{
    public IReadOnlyList<PluralCategory> Categories { get; } = [.. rules.Select(r => r.Category), PluralCategory.Other];

    public PluralCategory Select(decimal number)
    {
        var operands = new CldrPluralOperands(number);
        foreach (var (category, condition) in rules)
        {
            if (condition.Matches(operands))
            {
                return category;
            }
        }

        return PluralCategory.Other;
    }
}

/// <summary>
/// The operands of a number as Unicode TR35 ("Language Plural Rules") defines them: <c>n</c> the absolute value,
/// <c>i</c> its integer digits, <c>v</c> the number of visible fraction digits (a decimal's scale: <c>1.50m</c> has
/// two), <c>w</c> the same without trailing zeros, <c>f</c> and <c>t</c> those digits as a number. <c>e</c> and
/// <c>c</c>, the exponent of a compact number ("1.2 million"), are 0: a count is never written that way here.
/// </summary>
internal readonly struct CldrPluralOperands
{
    public CldrPluralOperands(decimal number)
    {
        N = Math.Abs(number);
        I = decimal.Truncate(N);
        V = N.Scale;
        F = (N - I) * Pow10(V);
        var t = F;
        var w = V;
        while (t != 0 && t % 10 == 0)
        {
            t /= 10;
            w--;
        }

        T = t;
        W = t == 0 ? 0 : w;
    }

    public decimal N { get; }
    public decimal I { get; }
    public int V { get; }
    public int W { get; }
    public decimal F { get; }
    public decimal T { get; }

    public decimal this[char operand] => operand switch
    {
        'n' => N,
        'i' => I,
        'v' => V,
        'w' => W,
        'f' => F,
        't' => T,
        'e' or 'c' => 0,
        _ => throw new ArgumentOutOfRangeException(nameof(operand), operand, "Not a CLDR plural operand")
    };

    private static decimal Pow10(int power)
    {
        var result = 1m;
        for (var k = 0; k < power; k++)
        {
            result *= 10;
        }

        return result;
    }
}

/// <summary>
/// A CLDR plural rule's condition (TR35): relations <c>operand [% modulus] (= | !=) values</c>, joined by
/// <c>and</c>, which binds tighter than <c>or</c>; values are numbers and ranges (<c>0,1</c>, <c>2..4</c>). A range
/// holds whole numbers only (<c>n = 2..4</c> is false for 2.5). The samples after <c>@</c> are not part of it.
/// </summary>
internal sealed class CldrPluralCondition
{
    private readonly IReadOnlyList<IReadOnlyList<Relation>> _alternatives;

    private CldrPluralCondition(IReadOnlyList<IReadOnlyList<Relation>> alternatives) => _alternatives = alternatives;

    public bool Matches(CldrPluralOperands operands) =>
        _alternatives.Any(relations => relations.All(r => r.Matches(operands)));

    /// <summary>Reads a rule as <c>plurals.xml</c> writes it; a rule that does not read is a <see cref="FormatException"/>.</summary>
    public static CldrPluralCondition Parse(string rule)
    {
        var sample = rule.IndexOf('@', StringComparison.Ordinal);
        var tokens = Tokens(sample < 0 ? rule : rule[..sample]);
        var position = 0;
        var alternatives = new List<IReadOnlyList<Relation>>();
        if (tokens.Count == 0)
        {
            return new CldrPluralCondition(alternatives); // "other": nothing to match
        }

        while (true)
        {
            var relations = new List<Relation> { ReadRelation(tokens, ref position, rule) };
            while (position < tokens.Count && tokens[position] == "and")
            {
                position++;
                relations.Add(ReadRelation(tokens, ref position, rule));
            }

            alternatives.Add(relations);
            if (position == tokens.Count)
            {
                return new CldrPluralCondition(alternatives);
            }

            if (tokens[position] != "or")
            {
                throw new FormatException($"Unexpected '{tokens[position]}' in the plural rule '{rule}'");
            }

            position++;
        }
    }

    private static Relation ReadRelation(List<string> tokens, ref int position, string rule)
    {
        string Next(ref int at) => at < tokens.Count
            ? tokens[at++]
            : throw new FormatException($"The plural rule '{rule}' ends too soon");

        var operand = Next(ref position);
        if (operand.Length != 1 || "niwvftec".IndexOf(operand[0], StringComparison.Ordinal) < 0)
        {
            throw new FormatException($"'{operand}' is not a plural operand in the rule '{rule}'");
        }

        decimal? modulus = null;
        var op = Next(ref position);
        if (op is "%" or "mod")
        {
            modulus = decimal.Parse(Next(ref position), NumberStyles.None, CultureInfo.InvariantCulture);
            op = Next(ref position);
        }

        if (op is not ("=" or "!="))
        {
            throw new FormatException($"'{op}' is not = or != in the plural rule '{rule}'");
        }

        var ranges = Next(ref position).Split(',').Select(part =>
        {
            var dots = part.IndexOf("..", StringComparison.Ordinal);
            var low = decimal.Parse(dots < 0 ? part : part[..dots], NumberStyles.None, CultureInfo.InvariantCulture);
            var high = dots < 0 ? low : decimal.Parse(part[(dots + 2)..], NumberStyles.None, CultureInfo.InvariantCulture);
            return (low, high, IsRange: dots >= 0);
        }).ToList();
        return new Relation(operand[0], modulus, op == "=", ranges);
    }

    // "n % 10 = 2..4 and n % 100 != 12..14": operands and words, % and the comparisons, and value lists
    private static List<string> Tokens(string rule)
    {
        var tokens = new List<string>();
        for (var i = 0; i < rule.Length;)
        {
            var c = rule[i];
            if (char.IsWhiteSpace(c))
            {
                i++;
            }
            else if (char.IsAsciiLetter(c))
            {
                var start = i;
                while (i < rule.Length && char.IsAsciiLetter(rule[i])) i++;
                tokens.Add(rule[start..i]);
            }
            else if (char.IsAsciiDigit(c))
            {
                var start = i;
                while (i < rule.Length && (char.IsAsciiDigit(rule[i]) || rule[i] is '.' or ',')) i++;
                tokens.Add(rule[start..i]);
            }
            else if (c == '!' && i + 1 < rule.Length && rule[i + 1] == '=')
            {
                tokens.Add("!=");
                i += 2;
            }
            else if (c is '=' or '%')
            {
                tokens.Add(c == '=' ? "=" : "%");
                i++;
            }
            else
            {
                throw new FormatException($"Unexpected '{c}' in the plural rule '{rule}'");
            }
        }

        return tokens;
    }

    private sealed record Relation(char Operand, decimal? Modulus, bool IsEqual,
        IReadOnlyList<(decimal Low, decimal High, bool IsRange)> Values)
    {
        public bool Matches(CldrPluralOperands operands)
        {
            var value = operands[Operand];
            if (Modulus is { } modulus)
            {
                value %= modulus;
            }

            var whole = value == decimal.Truncate(value);
            var found = Values.Any(v => v.IsRange ? whole && value >= v.Low && value <= v.High : value == v.Low);
            return found == IsEqual;
        }
    }
}
