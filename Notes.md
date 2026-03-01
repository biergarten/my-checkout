## Notes about the solution

The gateway follows a straightforward layered design:

```
PaymentsController → PaymentService → BankClient → Bank Simulator
                                    ↘ PaymentsRepository
```

The solution is focused on the scope of the assessment, without over-engineering or guessing future requirements.

A few notes:

- extracted all the validations to a validator, using fluent validations, for which i writen the rules that map nicely with the table of the requirements
- the controller is kept thin — it delegates all business logic to `PaymentService`, covered by integration tests
- `PaymentService` returns a typed tuple rather than throwing exceptions for expected outcomes (validation failure, bank unavailability). Exceptions are reserved for genuinely unexpected failures, not for flow control.
- FluentValidation is used over DataAnnotations for the expressiveness of rules and the richer error messages it produces. All validation error messages are returned in the response body under an `Errors` array, so the merchant knows exactly what to fix.
- **Structured logging** — `ILogger<T>` is used throughout with named placeholders so that log entries are machine-queryable. Log levels follow conventional semantics: `Information` for normal flow, `Warning` for declined or validation failures, `Error` for unexpected bank responses.
- **Correlation ID** — A `CorrelationIdMiddleware` reads (or generates) an `X-Correlation-ID` header and attaches it to every log entry. The same ID is echoed in the response header. `X-Correlation-ID` is the de facto standard header name for this pattern.
- **Health checks** — two endpoints are exposed:
  - `/health/live` — always returns healthy; confirms the process is running.
  - `/health/ready` — checks that the bank simulator is reachable; signals that the gateway is ready to serve traffic.
- **Idempotency is out of scope**: Submitting the same payment twice creates two separate records with different IDs. A production gateway would require an idempotency key to prevent duplicate charges.
- **No retry policy**: The bank client does not retry on failure. Adding Polly retries would be straightforward, but in a payment context retries must be applied carefully to avoid double-charging — idempotency support from the bank would be a prerequisite.
