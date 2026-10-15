using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Kursora.Catalog.Application.Slugs;

public static partial class SlugGenerator
{
    public static string Generate(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return string.Empty;
        }

        var normalizedValue = value.Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD);
        var slugBuilder = new StringBuilder(normalizedValue.Length);

        foreach (var character in normalizedValue)
        {
            var unicodeCategory = CharUnicodeInfo.GetUnicodeCategory(character);
            if (unicodeCategory == UnicodeCategory.NonSpacingMark)
            {
                continue;
            }

            if (char.IsLetterOrDigit(character))
            {
                slugBuilder.Append(character);
                continue;
            }

            if (char.IsWhiteSpace(character) || character is '-' or '_')
            {
                slugBuilder.Append('-');
            }
        }

        var collapsedSlug = MultipleHyphenRegex().Replace(slugBuilder.ToString(), "-").Trim('-');
        return collapsedSlug;
    }

    [GeneratedRegex("-{2,}")]
    private static partial Regex MultipleHyphenRegex();
}
