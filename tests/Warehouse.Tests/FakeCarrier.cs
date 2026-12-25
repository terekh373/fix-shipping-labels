using Warehouse.Carrier;
using Warehouse.Labels;

namespace Warehouse.Tests;

/// <summary>A carrier in memory. It can keep requests open until the test lets them go.</summary>
public sealed class FakeCarrier : ICarrierClient
{
    public const string UnknownPostcode = "unknown";
    public const string LostConnection = "lost connection";

    private volatile TaskCompletionSource? _hold;
    private int _received;
    private int _active;

    /// <summary>All requests that ever reached the carrier.</summary>
    public int Received => Volatile.Read(ref _received);

    /// <summary>Requests that the carrier is working on right now.</summary>
    public int Active => Volatile.Read(ref _active);

    public void HoldRequests() =>
        _hold = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

    public void ReleaseRequests()
    {
        var hold = _hold;
        _hold = null;
        hold?.SetResult();
    }

    public async Task<CarrierResponse> CreateLabelAsync(Order order, CancellationToken cancellationToken)
    {
        Interlocked.Increment(ref _received);
        Interlocked.Increment(ref _active);

        try
        {
            await Task.Yield();

            if (_hold is { } hold)
            {
                await hold.Task.WaitAsync(cancellationToken);
            }

            return order.Postcode switch
            {
                UnknownPostcode => new CarrierResponse(false, null, "unknown postcode"),
                LostConnection => throw new HttpRequestException("The connection was lost."),
                _ => new CarrierResponse(true, $"TRACK-{order.Id}", null)
            };
        }
        finally
        {
            Interlocked.Decrement(ref _active);
        }
    }
}
