namespace Rebtel.Assignment.MainTask.Domain.Interfaces;

public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Discards all pending (unsaved) changes and tracked entities, so an operation
    /// can be retried from a clean state after a concurrency conflict.
    /// </summary>
    void DiscardChanges();
}
