namespace KulturRotasi.Application.Common;

/// <summary>Tags for cached query results, so related entries can be removed together.</summary>
public static class CacheTags
{
    /// <summary>Anything that changes when a place is added (e.g. place counts per province).</summary>
    public const string Places = "places";
}
