using System.Text.RegularExpressions;

namespace SharedKernel;

/// <summary>
/// İş kalemi (poz) numarası. ÇŞB düzeni "15.150.1005": disiplin (2 hane), alt grup (3), kalem (4).
/// Firmalar kendi özel pozlarını da ("ÖZEL-01") kullandığından düzen zorunlu değildir; <see cref="IsStandard"/> ile ayrılır.
/// </summary>
public readonly partial record struct PozCode
{
    public const int MaxLength = 50;

    public string Value { get; }
    public bool IsStandard => StandardPattern().IsMatch(Value);

    private PozCode(string value) => Value = value;

    public static bool TryParse(string? text, out PozCode code)
    {
        var value = Whitespace().Replace(text ?? string.Empty, string.Empty).ToUpperInvariant();
        code = new PozCode(value);
        return value.Length is > 0 and <= MaxLength;
    }

    public override string ToString() => Value;

    [GeneratedRegex(@"^\d{2}\.\d{3}\.\d{4}$")]
    private static partial Regex StandardPattern();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Whitespace();
}
