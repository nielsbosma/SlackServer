using System.Collections.Concurrent;

namespace SlackServer.Services;

/// <summary>
/// Stores message timestamps by reference name for bot executions.
/// Allows bots to store message IDs and reference them later for updates/deletes.
/// </summary>
public class MessageReferenceStore
{
    private readonly ConcurrentDictionary<string, string> _references = new();

    /// <summary>
    /// Store a message timestamp with a reference name
    /// </summary>
    public void Store(string referenceName, string timestamp)
    {
        _references[referenceName] = timestamp;
    }

    /// <summary>
    /// Retrieve a message timestamp by reference name
    /// </summary>
    public string? Get(string referenceName)
    {
        return _references.TryGetValue(referenceName, out var timestamp) ? timestamp : null;
    }

    /// <summary>
    /// Remove a reference
    /// </summary>
    public void Remove(string referenceName)
    {
        _references.TryRemove(referenceName, out _);
    }

    /// <summary>
    /// Clear all references (typically called after bot execution completes)
    /// </summary>
    public void Clear()
    {
        _references.Clear();
    }

    /// <summary>
    /// Get all stored references (for debugging)
    /// </summary>
    public IReadOnlyDictionary<string, string> GetAll()
    {
        return _references;
    }
}
