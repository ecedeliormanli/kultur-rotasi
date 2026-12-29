using System.Globalization;
using System.Text;

namespace KulturRotasi.Domain.Common;

/// <summary>Turns a name into a URL-friendly slug, e.g. "Göbekli Tepe" → "gobekli-tepe".</summary>
public static class Slug
{
    public static string From(string text)
    {
        var builder = new StringBuilder(text.Length);
        var lastWasDash = true;

        // ı and İ have no decomposed form, so map them before removing accents
        var decomposed = text.Trim()
            .Replace('ı', 'i')
            .Replace('İ', 'i')
            .ToLowerInvariant()
            .Normalize(NormalizationForm.FormD);

        foreach (var character in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(character) == UnicodeCategory.NonSpacingMark)
            {
                continue;
            }

            if (character is >= 'a' and <= 'z' or >= '0' and <= '9')
            {
                builder.Append(character);
                lastWasDash = false;
            }
            else if (!lastWasDash)
            {
                builder.Append('-');
                lastWasDash = true;
            }
        }

        var slug = builder.ToString().TrimEnd('-');
        return slug.Length > 80 ? slug[..80].TrimEnd('-') : slug;
    }
}
