namespace Warehouse.Labels;

/// <summary>Keeps the number of simultaneous requests within the carrier's limit.</summary>
public class RequestLimiter(int maxRequests)
{
    private readonly SemaphoreSlim _slots = new(maxRequests, maxRequests);

    public Task EnterAsync(CancellationToken cancellationToken) => _slots.WaitAsync(cancellationToken);

    public void Exit() => _slots.Release();
}
