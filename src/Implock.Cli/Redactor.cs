using System.Text.RegularExpressions;

namespace Implock.Cli;

/// <summary>
/// Strips what must not leave the machine from diagnostics text: the home path, token-shaped strings, credentials in URLs,
/// private and tailnet addresses and host names that are not public.
/// </summary>
internal static partial class Redactor
{
    public static string Redact(string text, string? home)
    {
        var result = text;
        result = UrlCredentials().Replace(result, "${scheme}://<redacted>@");
        result = PrivateAddress().Replace(result, "<private-address>");
        result = PrivateHost().Replace(result, "<private-host>");
        result = Token().Replace(result, "<redacted>");
        result = LongSecret().Replace(result, "<redacted>");
        if (!string.IsNullOrEmpty(home) && home.Length > 1)
        {
            result = result.Replace(home.TrimEnd('/', '\\'), "~", StringComparison.Ordinal);
        }

        return UserHome().Replace(result, "~");
    }

    [GeneratedRegex(@"(?<scheme>[A-Za-z][A-Za-z0-9+.\-]*)://[^\s/@]+@", RegexOptions.CultureInvariant)]
    private static partial Regex UrlCredentials();

    [GeneratedRegex(@"\b(?:100\.(?:6[4-9]|[7-9]\d|1[01]\d|12[0-7])|10\.\d{1,3}|192\.168|172\.(?:1[6-9]|2\d|3[01]))\.\d{1,3}\.\d{1,3}\b", RegexOptions.CultureInvariant)]
    private static partial Regex PrivateAddress();

    [GeneratedRegex(@"\b[A-Za-z0-9][A-Za-z0-9\-.]*\.(?:lab|ts\.net|local|internal|lan|home|corp)\b", RegexOptions.CultureInvariant | RegexOptions.IgnoreCase)]
    private static partial Regex PrivateHost();

    [GeneratedRegex(@"\b(?:(?:sk|pk|rk)-[A-Za-z0-9_\-]{8,}|gh[pousr]_[A-Za-z0-9]{8,}|github_pat_[A-Za-z0-9_]{8,}|xox[abprs]-[A-Za-z0-9\-]{8,}|AKIA[0-9A-Z]{12,}|AIza[0-9A-Za-z_\-]{16,}|eyJ[A-Za-z0-9_\-]{8,}\.[A-Za-z0-9_\-]{8,}(?:\.[A-Za-z0-9_\-]*)?)", RegexOptions.CultureInvariant)]
    private static partial Regex Token();

    [GeneratedRegex(@"(?<![A-Za-z0-9+/_\-])[A-Za-z0-9+/_\-]{32,}={0,2}(?![A-Za-z0-9+/_\-])", RegexOptions.CultureInvariant)]
    private static partial Regex LongSecret();

    [GeneratedRegex(@"(?:/home/[^/\s]+|/Users/[^/\s]+|[A-Za-z]:\\Users\\[^\\\s]+)", RegexOptions.CultureInvariant)]
    private static partial Regex UserHome();
}
