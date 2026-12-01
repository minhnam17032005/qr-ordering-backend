
namespace QROrdering.Application.History.OrderArchiving.Interfaces
{
    public interface IOrderArchiveService
    {
        Task ArchiveEligibleSessionsAsync(
            CancellationToken cancellationToken = default);
    }
}