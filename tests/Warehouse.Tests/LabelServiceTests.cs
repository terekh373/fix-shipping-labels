using System.Diagnostics;
using Warehouse.Labels;

namespace Warehouse.Tests;

public class LabelServiceTests
{
    private const int CarrierLimit = 3;

    // Everything here normally takes milliseconds.
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan SettleTime = TimeSpan.FromMilliseconds(300);

    private readonly FakeCarrier _carrier = new();
    private readonly LabelService _service;

    public LabelServiceTests() => _service = new LabelService(_carrier);

    [Fact]
    public async Task Returns_the_label_from_the_carrier()
    {
        var label = await Start(GoodOrder(42)).WaitAsync(Patience);

        Assert.Equal(new Label(42, "TRACK-42"), label);
    }

    [Fact]
    public async Task Tells_the_caller_what_went_wrong()
    {
        var rejected = await Assert.ThrowsAsync<LabelRejectedException>(
            () => Start(new Order(7, "Ada", FakeCarrier.UnknownPostcode)).WaitAsync(Patience));

        Assert.Equal(7, rejected.OrderId);

        await Assert.ThrowsAsync<HttpRequestException>(
            () => Start(new Order(8, "Bob", FakeCarrier.LostConnection)).WaitAsync(Patience));
    }

    [Fact]
    public async Task Never_exceeds_the_carrier_limit() => await CheckCarrierLimitAsync();

    [Fact]
    public async Task Survives_a_day_with_many_errors()
    {
        const int errors = 40;
        var clock = Stopwatch.StartNew();

        for (var id = 1; id <= errors; id++)
        {
            var postcode = id % 2 == 0 ? FakeCarrier.UnknownPostcode : FakeCarrier.LostConnection;
            var request = Start(new Order(id, "Ada", postcode));

            Assert.True(
                await FinishesAsync(request, Patience - clock.Elapsed),
                $"Request {id} got no answer: {Patience.TotalSeconds:0} seconds have passed. " +
                $"The {id - 1} requests before it ended with an error, as they should. " +
                $"The carrier received {_carrier.Received} of {id} requests. " +
                "Expected: every request gets an answer, a label or an error.");
        }

        await CheckCarrierLimitAsync();
    }

    [Fact]
    public async Task Survives_cancelled_requests()
    {
        using var cancellation = new CancellationTokenSource();

        _carrier.HoldRequests();
        var cancelled = StartMany(CarrierLimit, cancellation.Token);
        await WaitForActiveRequestsAsync();

        await cancellation.CancelAsync();
        await CheckCancelledAsync(cancelled);
        _carrier.ReleaseRequests();

        var received = _carrier.Received;

        Assert.True(
            await FinishesAsync(Start(GoodOrder(100)), Patience),
            $"{CarrierLimit} requests were cancelled. The next one got no answer in {Patience.TotalSeconds:0} seconds, " +
            $"and the carrier received {_carrier.Received - received} of 1 requests. " +
            "Expected: every request gets an answer, a label or an error.");

        await CheckCarrierLimitAsync();
    }

    [Fact]
    public async Task Never_exceeds_the_carrier_limit_when_waiting_requests_are_cancelled()
    {
        using var cancellation = new CancellationTokenSource();

        _carrier.HoldRequests();
        var working = StartMany(CarrierLimit);
        await WaitForActiveRequestsAsync();

        var waiting = StartMany(5, cancellation.Token);
        await Task.Delay(SettleTime);
        await cancellation.CancelAsync();
        await CheckCancelledAsync(waiting);

        var next = StartMany(5);
        await Task.Delay(SettleTime);
        CheckActiveRequests();

        _carrier.ReleaseRequests();
        await Task.WhenAll([.. working, .. next]).WaitAsync(Patience);
    }

    /// <summary>Sends ten requests at once: exactly three must reach the carrier, the rest must wait.</summary>
    private async Task CheckCarrierLimitAsync()
    {
        _carrier.HoldRequests();
        var requests = StartMany(10);

        await WaitForActiveRequestsAsync();
        await Task.Delay(SettleTime);
        CheckActiveRequests();

        _carrier.ReleaseRequests();
        await Task.WhenAll(requests).WaitAsync(Patience);
    }

    private async Task WaitForActiveRequestsAsync()
    {
        var clock = Stopwatch.StartNew();

        while (_carrier.Active < CarrierLimit && clock.Elapsed < Patience)
        {
            await Task.Delay(10);
        }

        CheckActiveRequests();
    }

    private void CheckActiveRequests()
    {
        var active = _carrier.Active;

        Assert.True(
            active == CarrierLimit,
            $"The carrier is working on {active} requests at the same time. Expected: exactly {CarrierLimit}.");
    }

    private static async Task CheckCancelledAsync(Task<Label>[] requests)
    {
        foreach (var request in requests)
        {
            Assert.True(
                await FinishesAsync(request, Patience),
                $"A cancelled request was still running after {Patience.TotalSeconds:0} seconds.");

            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => request);
        }
    }

    // A separate thread, so that a blocked call cannot block the test itself.
    private Task<Label> Start(Order order, CancellationToken cancellationToken = default) =>
        Task.Run(() => _service.GetLabelAsync(order, cancellationToken), CancellationToken.None);

    private Task<Label>[] StartMany(int count, CancellationToken cancellationToken = default) =>
        [.. Enumerable.Range(1, count).Select(id => Start(GoodOrder(id), cancellationToken))];

    private static async Task<bool> FinishesAsync(Task task, TimeSpan time) =>
        await Task.WhenAny(task, Task.Delay(time > TimeSpan.Zero ? time : TimeSpan.Zero)) == task;

    private static Order GoodOrder(int id) => new(id, "Ada", "61000");
}
