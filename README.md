# Fix the shipping labels

A small .NET project with a real-life problem. Find it, fix it, and let the tests check your work. Try it without AI.

## The situation

> **Iryna (warehouse):** Labels have stopped printing again. The screen says "Getting label..." and stays like that. Same story as yesterday.
>
> **Max (team lead):** Any error on the screen?
>
> **Iryna:** No, nothing. It just waits. We left it for an hour.
>
> **Max:** And after a restart?
>
> **Iryna:** Works right away. In the morning everything is fine, then at some point it stops for everybody.
>
> **Max:** I asked the carrier. Their API is up, and they say that at that moment we send them nothing. Our log is quiet too. Earlier in the day there are only the usual things: a few wrong postcodes, a lost connection, somebody pressed Cancel.
>
> **Max:** Can you take a look?

## What the service must do

`LabelService` gets a shipping label from the carrier for one order. One instance serves the whole warehouse, and many people use it at the same time.

- The carrier allows 3 requests at the same time. If we send more, they block our account. Extra requests wait for their turn.
- We use all 3: when there is enough work, 3 requests run at the same time.
- If the carrier rejects an order or the connection is lost, the caller gets that error.
- A request can be cancelled at any moment, also while it waits for its turn.

## Run it

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0). No Docker, no real carrier, no keys.

```
dotnet test
```

Two tests fail, and the run takes 10 to 20 seconds. The messages tell you what happened and what is expected. You are done when all tests are green.

## Rules

- Change anything you like in `src/`. You can add, remove and rewrite files there.
- Keep these as they are, the tests use them: `new LabelService(carrier)`, `GetLabelAsync(order, cancellationToken)`, `ICarrierClient`, `CarrierResponse`, `Order`, `Label` and `LabelRejectedException`.
- Do not change anything in `tests/`. Reading the tests is fine.

Please don't post your solution in the issues, so that others can solve it too.

## Tell me how it went

Solved it or got stuck? Open an issue: how many minutes it took and where you got stuck. No solution code, please.
