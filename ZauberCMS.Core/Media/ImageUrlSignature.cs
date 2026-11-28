using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Primitives;
using ZauberCMS.Core.Media.Services;

namespace ZauberCMS.Core.Media;

/// <summary>
/// Signed image addresses (ZP-081, Roadmap D255), as Umbraco signs its ImageSharp addresses with
/// <c>Imaging:HMACSecretKey</c>. With <c>Zauber:ImageResize:HmacSecretKey</c> set, the address of a resized or cropped
/// image carries <c>hmac</c>: an HMAC-SHA256 (its first 16 bytes, Base64URL) over the image's path, as the server reads
/// it (below the path base, without case, either slash, dot segments resolved), and the commands that make the server
/// cut or size it (<c>cc</c>, <c>height</c>, <c>quality</c>, <c>rmode</c>, <c>rxy</c>, <c>width</c>, by name, their
/// values as written). Other query values (<c>v=</c>) are not signed: they change nothing the server makes.
/// </summary>
internal static class ImageUrlSignature
{
    /// <summary>The query name of the signature (Umbraco's and ImageSharp's).</summary>
    public const string TokenParameter = "hmac";

    /// <summary>The shortest secret taken (<c>ZauberSettingsValidator</c> stops the start on a shorter one).</summary>
    public const int MinimumKeyLength = 32;

    private const int TokenBytes = 16;

    // The query names that make the server cut or size an image (ImageResize reads width, height and quality; the crop
    // step these and rmode, rxy, cc), in the order they are signed: by name
    private static readonly string[] Commands =
    [
        ImageCropQuery.Coordinates, ImageCropQuery.Height, ImageCropQuery.Quality, ImageCropQuery.Mode,
        ImageCropQuery.FocalPoint, ImageCropQuery.Width
    ];

    /// <summary>The key of a configured secret; null (sign nothing) when it is empty.</summary>
    public static byte[]? KeyFrom(string? secret) =>
        string.IsNullOrWhiteSpace(secret) ? null : Encoding.UTF8.GetBytes(secret.Trim());

    /// <summary>Whether the query asks the server to cut or size the image (Names compared without case, as the
    /// server reads them).</summary>
    public static bool HasCommand(IQueryCollection query) => Commands.Any(query.ContainsKey);

    /// <summary>
    /// <paramref name="url"/> with its signature added when its query has a command; unchanged otherwise. The address
    /// is read as the server will read it: a site path or a path relative to the page's base address (a media item's
    /// <c>Url</c>), or an http(s) address, whose path is signed.
    /// </summary>
    public static string Sign(byte[] key, string url)
    {
        var hash = url.IndexOf('#', StringComparison.Ordinal);
        var fragment = hash >= 0 ? url[hash..] : string.Empty;
        var address = hash >= 0 ? url[..hash] : url;
        var queryStart = address.IndexOf('?', StringComparison.Ordinal);
        if (queryStart < 0)
        {
            return url;
        }

        var query = QueryHelpers.ParseQuery(address[queryStart..]);
        if (!Commands.Any(query.ContainsKey))
        {
            return url;
        }

        if (query.ContainsKey(TokenParameter))
        {
            // Signed already (an address passed in again): the old signature goes, the new one is for this query
            address = address[..queryStart] + "?" + string.Join('&', address[(queryStart + 1)..].Split('&')
                .Where(part => !string.Equals(Uri.UnescapeDataString(part.Split('=')[0]), TokenParameter,
                    StringComparison.OrdinalIgnoreCase)));
            query.Remove(TokenParameter);
        }

        var path = address[..queryStart];
        if (Uri.TryCreate(path, UriKind.Absolute, out var absolute) &&
            (absolute.Scheme == Uri.UriSchemeHttp || absolute.Scheme == Uri.UriSchemeHttps))
        {
            path = absolute.AbsolutePath;
        }

        // The server reads the path decoded
        var token = Token(key, Uri.UnescapeDataString(path), name => query.TryGetValue(name, out var v) ? v : default);
        var separator = address.EndsWith('?') || address.EndsWith('&') ? string.Empty : "&";
        return $"{address}{separator}{TokenParameter}={token}{fragment}";
    }

    /// <summary>
    /// Whether the request's signature is the one for its path and commands. The path is taken below the path base
    /// (a media item's address is written without it) and, failing that, with it (an address written with it).
    /// </summary>
    public static bool IsValid(byte[] key, PathString pathBase, PathString path, IQueryCollection query)
    {
        if (!query.TryGetValue(TokenParameter, out var given) || given.Count != 1 || string.IsNullOrEmpty(given[0]))
        {
            return false;
        }

        StringValues ValueOf(string name) => query.TryGetValue(name, out var v) ? v : default;
        return Matches(given[0]!, Token(key, path.Value ?? string.Empty, ValueOf)) ||
               (pathBase.HasValue && Matches(given[0]!, Token(key, pathBase.Add(path).Value ?? string.Empty, ValueOf)));
    }

    /// <summary>
    /// What is signed: the normalised path, then each command present by name with its values, each escaped, so two
    /// queries that differ (<c>width=1&amp;width=2</c> and <c>width=1,2</c>; a value holding <c>&amp;</c>) never sign
    /// the same (ZA-406).
    /// </summary>
    internal static string Canonical(string path, Func<string, StringValues> valueOf)
    {
        var builder = new StringBuilder(MediaService.NormaliseMediaPath(path));
        var separator = '?';
        foreach (var name in Commands)
        {
            var values = valueOf(name);
            if (values.Count == 0)
            {
                continue;
            }

            builder.Append(separator).Append(name).Append('=')
                .AppendJoin(',', values.Select(v => Uri.EscapeDataString(v ?? string.Empty)));
            separator = '&';
        }

        return builder.ToString();
    }

    private static string Token(byte[] key, string path, Func<string, StringValues> valueOf) =>
        Base64Url.EncodeToString(HMACSHA256.HashData(key, Encoding.UTF8.GetBytes(Canonical(path, valueOf)))
            .AsSpan(0, TokenBytes));

    private static bool Matches(string given, string expected) =>
        CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(given), Encoding.UTF8.GetBytes(expected));
}
