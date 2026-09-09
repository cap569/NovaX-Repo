using NovaX.Models;

namespace NovaX.Services;

public enum ScriptSearchStatus { Success, Unavailable, InvalidResponse }

public sealed record ScriptSearchResult(
    IReadOnlyList<ScriptItemModel> Scripts, int Page, bool HasMore,
    ScriptSearchStatus Status = ScriptSearchStatus.Success);

public interface IScriptProvider
{
    Task<ScriptSearchResult> SearchAsync(string query, int page, CancellationToken cancellationToken);
}
