using CatCore.Models.Shared;
using EnhancedStreamChat.Interfaces;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace EnhancedStreamChat.Chat
{
    /// <summary>
    /// Resolves the source channel name and badges of messages relayed through Twitch Shared Chat.
    /// </summary>
    public class SharedChatResolver
    {
        private static readonly TimeSpan s_retryInterval = TimeSpan.FromSeconds(30);
        private const int MaxCacheEntries = 256;

        private readonly ICatCoreManager _catCoreManager;
        private readonly object _cacheLock = new object();
        private readonly Dictionary<string, CacheEntry<Task<IReadOnlyDictionary<string, IChatBadge>>>> _badgesByChannel = new Dictionary<string, CacheEntry<Task<IReadOnlyDictionary<string, IChatBadge>>>>(StringComparer.Ordinal);
        private readonly Dictionary<string, CacheEntry<Task<string>>> _channelNames = new Dictionary<string, CacheEntry<Task<string>>>(StringComparer.Ordinal);
        private readonly Dictionary<string, DateTime> _badgeRequestFailures = new Dictionary<string, DateTime>(StringComparer.Ordinal);
        private readonly Dictionary<string, DateTime> _channelNameRequestFailures = new Dictionary<string, DateTime>(StringComparer.Ordinal);

        public SharedChatResolver(ICatCoreManager catCoreManager)
        {
            this._catCoreManager = catCoreManager;
        }

        /// <summary>
        /// Returns the badges that should be displayed for the given message.
        /// For messages from another channel in a Shared Chat session the badges of the source channel are used.
        /// Returns <see langword="null"/> when the message is not a shared message or the badges could not be resolved.
        /// </summary>
        public async Task<IReadOnlyList<IChatBadge>> GetBadgesAsync(IESCChatMessage msg)
        {
            if (msg == null || !msg.IsSharedChatMessage || string.IsNullOrEmpty(msg.SourceChannelId)) {
                return null;
            }
            if (!msg.Metadata.TryGetValue("source-badges", out var sourceBadges) || sourceBadges == null) {
                return null;
            }
            if (sourceBadges.Length == 0) {
                return Array.Empty<IChatBadge>();
            }
            var badges = await this.GetBadgesByChannelAsync(msg.SourceChannelId).ConfigureAwait(false);
            if (badges == null) {
                return null;
            }
            var result = new List<IChatBadge>();
            foreach (var identifier in sourceBadges.Split(',')) {
                var trimmed = identifier.Trim();
                if (trimmed.Length == 0) {
                    continue;
                }
                if (badges.TryGetValue(trimmed, out var badge)) {
                    result.Add(badge);
                }
            }
            return result;
        }

        /// <summary>
        /// Returns the display name of the channel a Shared Chat message originated from.
        /// </summary>
        public async Task<string> GetChannelNameAsync(string channelId)
        {
            if (string.IsNullOrEmpty(channelId)) {
                return null;
            }
            Task<string> task = null;
            try {
                var now = DateTime.UtcNow;
                lock (this._cacheLock) {
                    if (!TryGetCachedTask(this._channelNames, channelId, now, out task)) {
                        if (this.IsRecentlyFailedLocked(this._channelNameRequestFailures, channelId, now)) {
                            return null;
                        }
                        task = this._catCoreManager.GetChannelDisplayNameAsync(channelId);
                        this.AddCacheEntry(this._channelNames, channelId, task, now);
                    }
                }
                var name = await task.ConfigureAwait(false);
                if (string.IsNullOrEmpty(name)) {
                    if (this.RecordFailure(this._channelNames, channelId, task, this._channelNameRequestFailures)) {
                        Logger.Warn($"Failed to resolve the name of the Shared Chat channel {channelId}: the channel name request returned no data.");
                    }
                    return null;
                }
                lock (this._cacheLock) {
                    _ = this._channelNameRequestFailures.Remove(channelId);
                }
                return name;
            }
            catch (Exception e) {
                if (this.RecordFailure(this._channelNames, channelId, task, this._channelNameRequestFailures)) {
                    Logger.Warn($"Failed to resolve the name of the Shared Chat channel {channelId}. {e}");
                }
                return null;
            }
        }

        private async Task<IReadOnlyDictionary<string, IChatBadge>> GetBadgesByChannelAsync(string channelId)
        {
            Task<IReadOnlyDictionary<string, IChatBadge>> task = null;
            try {
                var now = DateTime.UtcNow;
                lock (this._cacheLock) {
                    if (!TryGetCachedTask(this._badgesByChannel, channelId, now, out task)) {
                        if (this.IsRecentlyFailedLocked(this._badgeRequestFailures, channelId, now)) {
                            return null;
                        }
                        task = this._catCoreManager.GetChatBadgesAsync(channelId);
                        this.AddCacheEntry(this._badgesByChannel, channelId, task, now);
                    }
                }
                var badges = await task.ConfigureAwait(false);
                if (badges == null) {
                    if (this.RecordFailure(this._badgesByChannel, channelId, task, this._badgeRequestFailures)) {
                        Logger.Warn($"Failed to resolve the badges of the Shared Chat channel {channelId}: the badge request returned no data.");
                    }
                    return null;
                }
                lock (this._cacheLock) {
                    _ = this._badgeRequestFailures.Remove(channelId);
                }
                return badges;
            }
            catch (Exception e) {
                if (this.RecordFailure(this._badgesByChannel, channelId, task, this._badgeRequestFailures)) {
                    Logger.Warn($"Failed to resolve the badges of the Shared Chat channel {channelId}. {e}");
                }
                return null;
            }
        }

        private bool RecordFailure<T>(Dictionary<string, CacheEntry<Task<T>>> cache, string channelId, Task<T> task, Dictionary<string, DateTime> failures)
        {
            lock (this._cacheLock) {
                if (cache.TryGetValue(channelId, out var entry) && ReferenceEquals(entry.Value, task)) {
                    _ = cache.Remove(channelId);
                }
                var now = DateTime.UtcNow;
                var shouldLog = !failures.TryGetValue(channelId, out var previous) || now - previous >= s_retryInterval;
                this.PruneFailuresLocked(failures, now);
                failures[channelId] = now;
                if (failures.Count > MaxCacheEntries) {
                    EvictOldestFailureLocked(failures, channelId);
                }
                return shouldLog;
            }
        }

        private bool IsRecentlyFailedLocked(Dictionary<string, DateTime> failures, string channelId, DateTime now)
        {
            if (!failures.TryGetValue(channelId, out var failedAt)) {
                return false;
            }
            if (now - failedAt < s_retryInterval) {
                return true;
            }
            _ = failures.Remove(channelId);
            return false;
        }

        private static bool TryGetCachedTask<T>(Dictionary<string, CacheEntry<Task<T>>> cache, string key, DateTime now, out Task<T> task)
        {
            if (cache.TryGetValue(key, out var entry)) {
                if (entry.Value != null && !entry.Value.IsFaulted && !entry.Value.IsCanceled) {
                    entry.LastAccessUtc = now;
                    task = entry.Value;
                    return true;
                }
                _ = cache.Remove(key);
            }
            task = null;
            return false;
        }

        private void AddCacheEntry<T>(Dictionary<string, CacheEntry<Task<T>>> cache, string key, Task<T> task, DateTime now)
        {
            cache[key] = new CacheEntry<Task<T>>(task, now);
            if (cache.Count > MaxCacheEntries) {
                EvictOldestCacheEntryLocked(cache, key);
            }
        }

        private static void EvictOldestCacheEntryLocked<T>(Dictionary<string, CacheEntry<Task<T>>> entries, string protectedKey)
        {
            string oldestKey = null;
            var oldest = DateTime.MaxValue;
            foreach (var pair in entries) {
                if (pair.Key == protectedKey) {
                    continue;
                }
                if (oldestKey == null || pair.Value.LastAccessUtc < oldest) {
                    oldest = pair.Value.LastAccessUtc;
                    oldestKey = pair.Key;
                }
            }
            if (oldestKey != null) {
                _ = entries.Remove(oldestKey);
            }
        }

        private static void EvictOldestFailureLocked(Dictionary<string, DateTime> failures, string protectedKey)
        {
            string oldestKey = null;
            var oldest = DateTime.MaxValue;
            foreach (var pair in failures) {
                if (pair.Key == protectedKey) {
                    continue;
                }
                if (oldestKey == null || pair.Value < oldest) {
                    oldest = pair.Value;
                    oldestKey = pair.Key;
                }
            }
            if (oldestKey != null) {
                _ = failures.Remove(oldestKey);
            }
        }

        private void PruneFailuresLocked(Dictionary<string, DateTime> failures, DateTime now)
        {
            List<string> expired = null;
            foreach (var pair in failures) {
                if (now - pair.Value >= s_retryInterval) {
                    (expired ?? (expired = new List<string>())).Add(pair.Key);
                }
            }
            if (expired == null) {
                return;
            }
            foreach (var key in expired) {
                _ = failures.Remove(key);
            }
        }

        private sealed class CacheEntry<T>
        {
            public CacheEntry(T value, DateTime lastAccessUtc)
            {
                this.Value = value;
                this.LastAccessUtc = lastAccessUtc;
            }

            public T Value { get; }

            public DateTime LastAccessUtc { get; set; }
        }
    }
}
