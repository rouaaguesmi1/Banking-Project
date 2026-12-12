# BankFlow Sentinel AI

An educational banking platform demonstrating Clean Architecture, reliable payment
workflows, and controlled AI integration in ASP.NET Core and Angular.

> ⚠️ **Simulated data only.** No real financial institutions, accounts, or transactions
> are involved. This project exists to demonstrate software engineering practices.

## What it does

**Customers** can sign up, open checking and savings accounts, send money, move money
between their own accounts, freeze or close an account, see six months of money in
and out, and ask questions such as "How much did I spend last month?"

**Fraud analysts** work through a queue of held payments, ask a local AI model to explain
an alert, approve or reject the payment with a note, freeze accounts, and search the
audit log.

## Screenshots

Taken from the running app with its sample data.

![Customer overview with balances, accounts, and a chart of money in and out](docs/screenshots/overview.png)

### For customers

| Account and transactions | Check before sending |
|---|---|
| ![Account page with balance, freeze and close buttons, and transactions](docs/screenshots/account.png) | ![Confirmation page showing amount, recipient, and balance after the payment](docs/screenshots/send-money.png) |

| Sign in | On a phone |
|---|---|
| ![Sign-in page with sample customer and fraud analyst buttons](docs/screenshots/sign-in.png) | <img src="docs/screenshots/phone-overview.png" alt="Customer overview on a phone screen" width="240"> |

The **Ask** page combines the customer's own records with help articles. Figures come from the
bank's code, and only text marked as AI was worded by the model.

![Ask page answering three questions with records and help articles](docs/screenshots/ask.png)

### For fraud analysts

A held payment, with the rules that stopped it and an explanation written by `llama3.2`.
The analyst makes the decision.

![Held payment with risk signals, AI explanation, and approve or reject buttons](docs/screenshots/fraud-case.png)

| Review queue | Audit log |
|---|---|
| ![Two held payments with risk scores and reasons](docs/screenshots/review-queue.png) | ![Audit entries showing time, person, action, and details](docs/screenshots/audit-log.png) |

## Run it

You need the .NET 10 SDK, Node.js 20.19 or later, and SQL Server Express running as
`localhost\SQLEXPRESS`. To use another server, set the environment variable
`ConnectionStrings__BankFlow`.

```powershell
cd BankFlowSentinelAI

# Terminal 1: API on http://localhost:5254
dotnet run --project src/BankFlow.Api --launch-profile http

# Terminal 2: web app on http://localhost:4200
cd client
npm install
npm start
```

In development, the first start creates the `BankFlowSentinel` database and fills it with
fictional people and payments. Open http://localhost:4200 and choose **Customer** or
**Fraud analyst** to sign in with sample data.

| Sample login | Email | Password |
|---|---|---|
| Customer | `amelia@bankflow.example` | `bankflow-demo-1` |
| Fraud analyst | `analyst@bankflow.example` | `bankflow-demo-1` |

API documentation is at http://localhost:5254/scalar, and a health check at `/health`.

### AI features (optional)

Install [Ollama](https://ollama.com), then:

```powershell
ollama pull llama3.2     # words explanations and answers, 2 GB
ollama pull all-minilm   # finds help articles by meaning, 46 MB
```

Without them the app still works: alert explanations come from the fraud signals, and help
articles are found by matching words. Settings are under `Ai:Ollama` in `appsettings.json`.

### See what the API is doing (optional)

With Docker running, start a local dashboard for traces, metrics, and logs, then start the API
with the dashboard's address:

```powershell
docker compose up -d
$env:OTEL_EXPORTER_OTLP_ENDPOINT = "http://localhost:4317"
dotnet run --project src/BankFlow.Api --launch-profile http
```

Open http://localhost:18888. This trace shows one question to the assistant: choosing a lookup,
searching the help articles, wording the answer, and writing the audit record.

![Trace of one assistant question, step by step](docs/screenshots/trace.png)

### Tests

```powershell
cd BankFlowSentinelAI
dotnet test
```

Integration tests run the real API against temporary SQL Server databases, which they
create and delete. They replace the AI model with a fake, so Ollama is not needed. Set
`BANKFLOW_TEST_SERVER` to use a different server.

The GitHub workflow in `.github/workflows/ci.yml` runs the tests and builds the web app on every
pull request and every push to `main`.

## Architecture

Modular monolith following Clean Architecture layering:

- `BankFlow.Domain`: entities, value objects, domain rules. No dependencies.
- `BankFlow.Application`: use cases, interfaces (ports), DTOs, validation. Depends on Domain only.
- `BankFlow.Infrastructure`: EF Core, SQL Server, the Ollama adapters, and the help articles. Implements Application's interfaces.
- `BankFlow.Api`: HTTP endpoints (MVC controllers), authentication, DI composition root.
- `client`: Angular 20 single-page app.

Each project is internally organized by **feature module** (`Accounts/`, `Payments/`,
`Fraud/`, `Audit/`, `Ai/`) rather than by technical type, so a feature's logic stays
together across layers and can be understood, or later extracted, as a unit.

## How payments stay correct

- **All or nothing.** The payment, both balances, both ledger entries, any fraud alert, and
  the audit record are saved in one transaction.
- **No double payments.** Each payment carries an `Idempotency-Key`. A repeated request
  returns the original payment, and a unique index backs this up.
- **No lost updates.** Accounts use optimistic concurrency. If two payments race, one
  succeeds and the other gets a conflict response.
- **Append-only history.** The database context refuses to change or delete ledger and
  audit entries.

## How fraud review works

`FraudPolicy` scores every payment with fixed rules: large amount, new recipient, rapid
payments, emptying the account, and newly opened account. At 50 points or more, the payment
is held and no money moves until an analyst decides.

## How the assistant works

1. The model reads the question and names the lookups it needs from a fixed list: accounts,
   transactions, payments, monthly totals, or help articles.
2. The application runs them through the same use cases as the rest of the app, as the signed-in
   customer. The model supplies no arguments, so it cannot ask for another customer's data.
3. Account information is worded by code. For help articles, the passages closest in meaning are
   given to the model, which words an answer from them (retrieval-augmented generation).

An earlier version let the model word account information too. It sometimes quoted the wrong
figure, such as one grocery payment in place of a month's total. Every number was real, so
checking numbers could not catch it. Now the model never receives account data.

The help articles are markdown files in `src/BankFlow.Infrastructure/Ai/Knowledge`. Each `##`
section is one searchable passage.

## AI Safety Principles

The AI model never has direct database access and never executes financial state changes.
All model output is treated as untrusted input to deterministic, auditable application logic.

In practice:

- For fraud alerts, the model receives facts without names, emails, or account numbers.
- For customer questions, it receives only the question and public help articles.
- Every assistant lookup is read-only. No tool can move money or change an account.
- The customer's payment reference is marked as data. If the model followed instructions hidden
  in it anyway, it still has no way to move money.
- A reply is discarded if it has the wrong shape or quotes a number that is not in its source.
  Assistant answers are also discarded if they contain a link or claim to have done something.
- An explanation is stored apart from the alert and cannot approve or reject anything.

## Observability

- Every response has an `X-Trace-Id` header, and error responses repeat it. Searching the logs for it
  shows what happened.
- Each request writes one log line with its path, status, duration, and user id. Query strings and
  bodies are left out because they can hold account numbers and passwords.
- Metrics: `bankflow.payments`, `bankflow.fraud.decisions`, `bankflow.signin.failures`, and
  `bankflow.ai.duration`, which also shows how often the AI falls back to rules.
- Data uses the OpenTelemetry standard and leaves the app only when an endpoint is configured.

## Security

- Passwords are hashed with PBKDF2. Five wrong attempts pause sign-in for 15 minutes.
- Every endpoint requires a signed-in user unless it explicitly opts out.
- Another customer's account or payment returns "not found", the same as one that does not exist.
- Sign-in, recipient lookup, AI analysis, and assistant questions are rate limited.

Outside development, set `Jwt__Key` to a random value of at least 32 bytes, run migrations as a
deployment step, and leave `Database:DemoPassword` unset. The sample logins are never
created outside development.

## Not built yet

- Payments between different currencies
- Password reset and two-factor sign-in
- Refresh tokens: a session lasts 60 minutes, then the user signs in again
- Automated frontend tests
- Follow-up questions: the assistant answers each question on its own
