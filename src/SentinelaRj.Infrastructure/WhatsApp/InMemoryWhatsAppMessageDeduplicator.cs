using System.Collections.Concurrent;
using SentinelaRj.Application.WhatsApp.Ports;

namespace SentinelaRj.Infrastructure.WhatsApp;

public sealed class InMemoryWhatsAppMessageDeduplicator : IWhatsAppMessageDeduplicator
{
    private static readonly TimeSpan DefaultTtl = TimeSpan.FromMinutes(5);
    private const int CleanupThreshold = 256;

    private readonly ConcurrentDictionary<string, DateTimeOffset> _processed = new(StringComparer.Ordinal);
    private readonly TimeSpan _ttl;
    private readonly TimeProvider _timeProvider;

    public InMemoryWhatsAppMessageDeduplicator()
        : this(DefaultTtl, TimeProvider.System)
    {
    }

    public InMemoryWhatsAppMessageDeduplicator(TimeSpan ttl, TimeProvider timeProvider)
    {
        _ttl = ttl > TimeSpan.Zero ? ttl : DefaultTtl;
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    public bool TryMarkAsProcessed(string messageId)
    {
        if (string.IsNullOrWhiteSpace(messageId))
            return true;

        var key = messageId.Trim();
        var now = _timeProvider.GetUtcNow();
        var expiresAt = now.Add(_ttl);

        if (_processed.Count >= CleanupThreshold)
            PurgeExpired(now);

        while (true)
        {
            if (_processed.TryAdd(key, expiresAt))
                return true;

            if (!_processed.TryGetValue(key, out var existingExpiry))
                continue;

            if (existingExpiry > now)
                return false;

            if (_processed.TryUpdate(key, expiresAt, existingExpiry))
                return true;
        }
    }

    private void PurgeExpired(DateTimeOffset now)
    {
        foreach (var entry in _processed)
        {
            if (entry.Value <= now)
            {
                _processed.TryRemove(entry.Key, out _);
            }
        }
    }
}
