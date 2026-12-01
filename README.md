# Debit Order Instruction Service

This is my solution for the SoluGrowth debit order case study. The API takes in debit order
instructions, checks them, makes sure the same one isn't submitted twice, sends them to a partner
and keeps track of what happened to each one.

The partner is fake (`SimulatedPartnerGateway`), so no real payments or bank details are used.

## How it works

I used CQRS with MediatR. The controller and the
background worker don't contain business logic. They create a command or query and send it
through `IMediator`, and the handler does the work.

```
POST /instructions
  -> InstructionsController
  -> IMediator -> ValidationBehavior -> SubmitInstructionCommandHandler
  -> saved in the store and added to the queue
  -> returns 201 right away

Background worker
  -> takes the id off the queue
  -> IMediator -> ProcessInstructionSubmissionCommandHandler
  -> calls the partner and updates the status (retries if the partner is down)

GET /instructions/{id}
  -> IMediator -> GetInstructionByIdQueryHandler
  -> returns the status and history
```

Folders:

```
DebitOrders/
  Controllers/        the API controller
  src/
    Models/           Instruction (holds the status rules) and history entries
    Extensions/       MediatR and validator setup
    Validation/       validator interface and the validation step
    Features/         one folder per command/query with its handler
    Services/         store, queue, background worker, fake partner, retry settings
    Middleware/       turns exceptions into HTTP responses
DebitOrders.Tests/    unit and integration tests (xUnit)
```

### MediatR version

I'm using MediatR 12.5.0 on purpose. From v13 MediatR needs a paid license, and 12.5.0 is the
last free version (Apache 2.0). Don't upgrade it past 12.x.

## Running it

You need the .NET 8 SDK.

```powershell
dotnet run --project DebitOrders
```

It runs on `http://localhost:5020` and Swagger is at `http://localhost:5020/swagger`.
There are example requests in [DebitOrders.http](DebitOrders/DebitOrders.http).

I added a [NuGet.Config](NuGet.Config) that only uses nuget.org, in case your machine has other
package feeds that you can't reach.

## Running the tests

```powershell
dotnet test DebitOrders.Tests
```

## API

### POST /instructions

Creates a new debit order. You have to send an `Idempotency-Key` header.

- New key: creates the instruction and returns `201 Created`
- Same key again: returns the original instruction with `200 OK` and nothing new is created

```json
POST /instructions
Idempotency-Key: 5f2c1e2a-...
Content-Type: application/json

{
  "clientReference": "CLIENT-001",
  "amount": 250.00,
  "collectionDate": "2026-12-15"
}
```

You get a `400` with a list of errors if:

- `clientReference` is empty
- `amount` is 0 or less
- `collectionDate` is missing, in the past, or more than a year away
- the `Idempotency-Key` header is missing

### GET /instructions/{id}

Returns the status, number of attempts, partner reference or failure reason, and the history.
Returns `404` if the id doesn't exist.

### Testing the partner results

The fake partner looks at the start of `clientReference` to decide what to do:

| Starts with    | Result                                          |
|----------------|-------------------------------------------------|
| anything else  | Accepted                                        |
| `REJECT-`      | Rejected                                        |
| `UNAVAILABLE-` | Always down, retries run out and it's `Failed`  |
| `FLAKY-`       | Down the first time, accepted on the retry      |

## Statuses

```
Received -> Submitting -> Accepted
                       -> Rejected
                       -> RetryPending -> Submitting (try again)
                       -> Failed
```

`Accepted`, `Rejected` and `Failed` are final, so nothing can change after that.
The allowed moves are in `Instruction.cs`. If something tries a move that isn't allowed,
`InvalidInstructionTransitionException` is thrown.

`Submitting -> Failed` is allowed because the last attempt fails while it's still `Submitting`.

## Some decisions I made

- **Validation** runs before the handler, so bad data never gets saved.
- **Duplicates** are checked with the `Idempotency-Key` header and not the request body. That way
  someone can still send the same amount and date twice on purpose with a new key.
  `InMemoryInstructionStore` uses `ConcurrentDictionary` so two requests at the same time can't
  both create one.
- **Partner calls:** the status is set to `Submitting` before we call the partner. If the partner
  throws an error we treat it as unavailable and retry, never as a success.
- **Retries** wait twice as long each time, up to `MaxDelay`. You can change
  these in `appsettings.json` under `Retry`.
- **History:** every status change is saved with the time and a note, and you can see it in
  `GET /instructions/{id}`.

## Limitations

- Everything is in memory, so it's all lost when the app restarts.
- If the app crashes while an instruction is `Submitting`, nothing picks it up again.
- Duplicate checking only works with one instance of the app. With more than one, each one has
  its own memory.
- There's no authentication.
- The fake partner isn't random. I did that on purpose so the tests always give the same result.

## What I'd do before going to production

1. Use a real database with a unique constraint on the idempotency key.
2. Use a proper queue (or an outbox table) so retries survive a restart, and add a job that picks
   up instructions stuck in `Submitting`.
3. Add authentication and record who submitted what.
4. Better logging, metrics, and alerts when something goes to `Failed`.
5. Add a circuit breaker (like Polly) around the partner calls.
6. Make idempotency keys expire after a while and tie them to each caller.

## Tests

There are 58 tests covering:

- the status rules in `Instruction`
- every validation rule
- the store, including two requests at the same time
- each fake partner result
- both handlers, without HTTP
- the mediator setup and validation step
- full API tests from request to partner result, plus `404` for unknown ids
