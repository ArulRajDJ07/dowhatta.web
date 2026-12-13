using System.Collections.Concurrent;
using DoWhatta.Platform.DTO.Runtime.Models;

namespace DoWhatta.Web.Platform.Service.Runtime
{
    /// <summary>
    /// Server-wide cache of the published snapshot, one per organization and product. A published snapshot never
    /// changes (a new publish gets a new snapshot id), and it is the same for every user, so after the first load
    /// a page reload or a new tab only needs the user's runtime context: when its snapshot id matches the cached one,
    /// the snapshot isn't fetched again.
    /// </summary>
    public interface IRuntimeSnapshotCache
    {
        /// <summary>The cached snapshot for the organization and product, or null.</summary>
        ApplicationContextSnapshotDto? Get(long organizationId, long productId);

        /// <summary>The cached snapshot when its id is <paramref name="snapshotId"/>; null when absent or older.</summary>
        ApplicationContextSnapshotDto? Get(long organizationId, long productId, string? snapshotId);

        void Set(long organizationId, long productId, ApplicationContextSnapshotDto snapshot);

        void Remove(long organizationId, long productId);
    }

    public sealed class RuntimeSnapshotCache : IRuntimeSnapshotCache
    {
        private readonly ConcurrentDictionary<(long Org, long Product), ApplicationContextSnapshotDto> _snapshots = new();

        public ApplicationContextSnapshotDto? Get(long organizationId, long productId)
            => _snapshots.TryGetValue((organizationId, productId), out var s) ? s : null;

        public ApplicationContextSnapshotDto? Get(long organizationId, long productId, string? snapshotId)
        {
            if (string.IsNullOrWhiteSpace(snapshotId)) return null;
            var cached = Get(organizationId, productId);
            return cached != null && string.Equals(cached.SnapshotId, snapshotId, StringComparison.OrdinalIgnoreCase) ? cached : null;
        }

        public void Set(long organizationId, long productId, ApplicationContextSnapshotDto snapshot)
            => _snapshots[(organizationId, productId)] = snapshot;

        public void Remove(long organizationId, long productId) => _snapshots.TryRemove((organizationId, productId), out _);
    }
}
