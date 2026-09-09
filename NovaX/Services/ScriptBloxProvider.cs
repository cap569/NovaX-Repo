using System.Net;
using System.Net.Http;
using System.Text.Json;
using NovaX.Models;

namespace NovaX.Services;

public sealed class ScriptBloxProvider : IScriptProvider
{
    private static readonly HttpClient SharedClient = new()
    {
        Timeout = TimeSpan.FromSeconds(8),
        MaxResponseContentBufferSize = 4 * 1024 * 1024
    };
    private readonly HttpClient _client;

    public ScriptBloxProvider(HttpClient? client = null) => _client = client ?? SharedClient;

    public async Task<ScriptSearchResult> SearchAsync(string query, int page, CancellationToken cancellationToken)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(page, 1);
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(18));
        var token = timeout.Token;
        var url = string.IsNullOrWhiteSpace(query)
            ? $"https://scriptblox.com/api/script/fetch?page={page}"
            : $"https://scriptblox.com/api/script/search?q={Uri.EscapeDataString(query)}&page={page}";

        for (int attempt = 0; attempt < 2; attempt++)
        {
            try
            {
                using var request = new HttpRequestMessage(HttpMethod.Get, url);
                request.Headers.UserAgent.ParseAdd("NovaX-Executor/2.4.0");
                using var response = await _client.SendAsync(request, HttpCompletionOption.ResponseContentRead, token).ConfigureAwait(false);
                bool transient = response.StatusCode == HttpStatusCode.TooManyRequests || (int)response.StatusCode >= 500;
                if (transient && attempt == 0)
                {
                    var delay = response.Headers.RetryAfter?.Delta
                        ?? (response.Headers.RetryAfter?.Date - DateTimeOffset.UtcNow)
                        ?? TimeSpan.FromMilliseconds(400);
                    // Do not retry sooner than a long server-requested backoff.
                    if (delay > TimeSpan.FromSeconds(2)) return Failure(page);
                    response.Dispose();
                    await Task.Delay(delay > TimeSpan.Zero ? delay : TimeSpan.Zero, token).ConfigureAwait(false);
                    continue;
                }
                if (!response.IsSuccessStatusCode) return Failure(page);
                using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync(token).ConfigureAwait(false));
                return Normalize(document.RootElement, page);
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                return Failure(page);
            }
            catch (HttpRequestException)
            {
                if (attempt == 1) return Failure(page);
            }
            catch (JsonException)
            {
                return Failure(page, ScriptSearchStatus.InvalidResponse);
            }
            if (attempt == 0)
            {
                try { await Task.Delay(400, token).ConfigureAwait(false); }
                catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested) { return Failure(page); }
            }
        }
        return Failure(page);
    }

    private static ScriptSearchResult Failure(int page, ScriptSearchStatus status = ScriptSearchStatus.Unavailable)
        => new(Array.Empty<ScriptItemModel>(), page, false, status);

    private static JsonElement Property(JsonElement element, string name)
        => element.ValueKind == JsonValueKind.Object && element.TryGetProperty(name, out var value) ? value : default;
    private static string Text(JsonElement element, string name, string fallback = "")
        => Property(element, name) is var value && value.ValueKind == JsonValueKind.String ? value.GetString() ?? fallback : fallback;
    private static int Number(JsonElement element, string name)
        => Property(element, name) is var value && value.ValueKind == JsonValueKind.Number && value.TryGetInt32(out var number) ? Math.Max(0, number) : 0;
    private static bool Flag(JsonElement element, string name) => Property(element, name).ValueKind == JsonValueKind.True;

    private static ScriptSearchResult Normalize(JsonElement root, int page)
    {
        var result = Property(root, "result");
        var array = Property(result, "scripts");
        if (array.ValueKind != JsonValueKind.Array) return Failure(page, ScriptSearchStatus.InvalidResponse);
        var scripts = new List<ScriptItemModel>();
        foreach (var item in array.EnumerateArray().Take(100))
        {
            if (item.ValueKind != JsonValueKind.Object) continue;
            var title = Text(item, "title");
            if (string.IsNullOrWhiteSpace(title)) continue;
            var game = Property(item, "game");
            var gameName = Text(game, "name", "Roblox Game");
            var image = Text(game, "imageUrl");
            if (string.IsNullOrWhiteSpace(image)) image = Text(item, "image");
            if (image.StartsWith('/') && !image.StartsWith("//")) image = "https://scriptblox.com" + image;
            string? safeImage = Uri.TryCreate(image, UriKind.Absolute, out var uri) &&
                (uri.Scheme == Uri.UriSchemeHttps || uri.Scheme == Uri.UriSchemeHttp) ? uri.AbsoluteUri : null;
            scripts.Add(new ScriptItemModel
            {
                Id = Text(item, "_id", Text(item, "slug")), Title = title,
                Description = Text(item, "description", $"From ScriptBlox for {gameName}"),
                Author = Text(Property(item, "owner"), "username"),
                Category = "ScriptBlox", ScriptCode = Text(item, "script"), Icon = "GeoGlobe",
                GameName = gameName, ImageUrl = safeImage, Views = Number(item, "views"),
                IsVerified = Flag(item, "verified"), RequiresKey = Flag(item, "key"), IsScriptBlox = true
            });
        }
        // Fetch only the requested page; expose navigation metadata without changing the UI.
        return new(scripts, page, page < Number(result, "totalPages"));
    }
}
