# MPFT Clinic Space

MPFT Clinic Space lets staff request clinical space and track the outcome.
Administrators review submitted requests and record an acceptance or rejection.
The exercise runs locally using ASP.NET Core MVC, Identity, EF Core and SQLite.

## Run locally

A fresh clone starts without a database. Install the .NET 10 SDK version
specified in `global.json`. If needed, trust the local HTTPS development
certificate with `dotnet dev-certs https --trust`.

From the repository root, run the one-time demo setup in PowerShell.

```powershell
$project = 'src/Mpft.ClinicSpace.Web'
dotnet run --project $project --launch-profile https -- --seed-demo
```

Wait for `Demo data is ready.` and for the PowerShell prompt to return. In
Visual Studio, open `Mpft.ClinicSpace.sln` and press **F5** with the **https**
profile selected. To start from PowerShell instead, run

```powershell
dotnet run --project $project --launch-profile https
```

Open [https://localhost:7168](https://localhost:7168). In the supplied
exercise workbook, open the **Users** tab and use the email address and password
for the account you want to try. For example, `riley.green@example.nhs.uk`
is a requester and `pat.jones@example.nhs.uk` is an administrator. The workbook
labels the administrator role `Admin`.

By default, the seed command creates `clinic-space.db` in the web project,
then applies pending EF Core migrations to create or update the tables.
`DemoDataSeeder` loads 11 regions, 22 sites, 44 buildings and 14 user profiles
from the JSON seed files. See [Demo account passwords](#demo-account-passwords)
for how sign-in credentials are prepared.

Rerunning the seed command preserves existing requests and account passwords.
To demo from a fresh database while keeping the original, stop the app and set
`ConnectionStrings__DefaultConnection` to `Data Source=clinic-space-clean.db`
for both the seed command and the app.

To inspect the migrations independently:

```powershell
dotnet tool restore
dotnet ef migrations list --project src/Mpft.ClinicSpace.Web
```

## Demonstrate the workflow

1. Sign in as a requester and create two requests. Select a region, site and
   building, enter UK local start and end times, and accept the exercise terms.
   Verify both requests appear as **Submitted** in **My requests**.
2. Sign in as an administrator. In **All requests**, search by reference,
   requester, location or cost code. Filter by status or sort by submission
   time or requested start. Open one request and accept it. Open the other
   and reject it. Check the original submission time, last updated time and
   decision maker in **Request history**.
3. Return to the requester account and verify both final statuses.
4. Open the captured emails for both requests using the steps in
   [Email notifications](#email-notifications).

Screenshots from the exercise:

- [Sign in](docs/screenshots/01-sign-in.png) and [new request](docs/screenshots/02-new-request.png)
- [Administrator request list](docs/screenshots/03-admin-queue.png) and [review screen](docs/screenshots/04-review-request.png)
- [Filtered administrator results](docs/screenshots/09-admin-filtered.png)
- [Acceptance](docs/screenshots/05-accepted-request.png) and [rejection](docs/screenshots/06-rejected-request.png)
- [Requester status list](docs/screenshots/07-my-requests.png) and [captured email](docs/screenshots/08-email-capture.png)

## Email notifications

When an administrator accepts or rejects a request, the application saves the
decision and one pending notification in the same SQLite transaction. The
notification is addressed to the requester’s account email. A conditional
update ensures that two administrators reviewing the same request can record
only one decision and create one notification.

The demo simulates email delivery by writing an `.eml` file locally after the
decision commits. After a successful write, the application records when the
message was captured. The requester can also see the outcome in **My requests**.

To verify a notification, open
`src/Mpft.ClinicSpace.Web/App_Data/notifications/request-<id>.eml` in a text
editor or mail viewer. Replace `<id>` with the request number shown in the app.
Check the **To** address, request number and accepted or rejected outcome.
See the [captured email example](docs/screenshots/08-email-capture.png).

If the file cannot be written, the decision stays saved and the administrator
sees a warning that the capture is pending. After fixing the folder, restart
the app in Development to retry. You can set
`Notifications__CaptureDirectory` to use a different capture folder.

## Logging and error handling

Open `App_Data/logs/clinic-space-YYYYMMDD.log` in the web project to see the
application logs. Serilog rolls the file each day or after it reaches 10 MB and
keeps the most recent 14 files. Logs also appear in the terminal or
Visual Studio's **Output** window. Adjust the file path and log levels under
`Logging` in [appsettings.json](src/Mpft.ClinicSpace.Web/appsettings.json).

Workflow entries include the request number, decision outcome and email capture
status. Unexpected request errors show a generic error page with a reference.
Search the log file for that reference to find the exception details. A failed
email capture logs a warning and stays pending for the next Development startup.

## Where to start in the code

| Area | Responsibility |
| --- | --- |
| [Program.cs](src/Mpft.ClinicSpace.Web/Program.cs) and [Configuration](src/Mpft.ClinicSpace.Web/Configuration) | Entry point, route setup, service registration and development startup. |
| [Controllers](src/Mpft.ClinicSpace.Web/Controllers), [ViewModels](src/Mpft.ClinicSpace.Web/ViewModels) and [Views](src/Mpft.ClinicSpace.Web/Views) | HTTP endpoints, form input and Razor pages. Start with `RequestsController` for the requester flow or `AdminController` for the review queue. |
| [Exceptions](src/Mpft.ClinicSpace.Web/Exceptions) | Logs unexpected request failures with the reference shown on the error page. |
| [Services](src/Mpft.ClinicSpace.Web/Services) | Request submission and decisions, location selection, sign-in and local email capture. Controllers use the interfaces in [Services/ServiceImpl](src/Mpft.ClinicSpace.Web/Services/ServiceImpl). |
| [Repositories](src/Mpft.ClinicSpace.Web/Repositories) | EF Core queries and writes, with each repository interface next to its implementation. |
| [Dtos](src/Mpft.ClinicSpace.Web/Dtos), [Entities](src/Mpft.ClinicSpace.Web/Entities) and [Enums](src/Mpft.ClinicSpace.Web/Enums) | Data passed between layers, persisted entities and workflow states. |
| [Data](src/Mpft.ClinicSpace.Web/Data) and [Migrations](src/Mpft.ClinicSpace.Web/Migrations) | Database context, demo seed data and migration history. |
| [Helpers](src/Mpft.ClinicSpace.Web/Helpers) | UK time conversion and writing local email files. |
| [Security](src/Mpft.ClinicSpace.Web/Security) | Role names shared by access rules, navigation and demo seeding. |
| [Integration tests](tests/Mpft.ClinicSpace.Web.Tests/Integration) | Exercises both roles through MVC using an isolated database and mail directory. |

For an end-to-end example, follow `AdminController.Decide` through
`IRequestService` to `RequestService` and then
`IRequestRepository.RecordDecisionAsync`.
After the commit, [NotificationService](src/Mpft.ClinicSpace.Web/Services/NotificationService.cs)
uses [FileNotificationWriter](src/Mpft.ClinicSpace.Web/Helpers/FileNotificationWriter.cs)
to capture the email.

## Design decisions

- The server enforces role access and requester ownership. The location selector
  uses JSON lookups with a server-rendered fallback. The server rechecks the
  selected hierarchy and all required fields on submission.
- MVC controllers handle HTTP inputs and responses. Services apply the workflow
  rules and use repository interfaces to access data. Repositories run queries
  for requester ownership and administrator search and return DTOs.
- The application interprets times in `Europe/London` and stores UTC. Times
  skipped or repeated by daylight saving changes require a different selection.
- The submission timestamp records when a request was created. Its last update
  is the decision timestamp once reviewed. The administrator detail also shows
  who made the decision.
- The application records a building-level request and decision. Room allocation,
  availability checks and bookings are outside the exercise scope.
- Identity and SQLite make the demo self-contained. A live service would use
  the Trust's identity provider and an approved email delivery service.

### Demo account passwords

The supplied workbook has one demo password per role. In a one-time conversion,
we read the email and password from each row of the **Users** worksheet.
A .NET utility called ASP.NET Core Identity's `PasswordHasher<TUser>.HashPassword`
for each account. Identity generates a random salt on each call, so accounts
sharing a password have distinct hashes. The `passwordHash` field is stored
alongside the name, email and role in
[users.json](src/Mpft.ClinicSpace.Web/Data/Seed/users.json).

During Development seeding, [DemoDataSeeder](src/Mpft.ClinicSpace.Web/Data/Seed/DemoDataSeeder.cs)
sets the bundled hash from `users.json` on each new demo account. The reviewer can
seed in one command and sign in with the workbook credentials. The plaintext
passwords stay in the workbook.

The trade-off is maintaining a separate hash for every demo account even when
the workbook password is shared. Include a generated hash when adding an
account. When a workbook password changes, generate a fresh hash for each
affected account and verify against a fresh database. The
[integration test](tests/Mpft.ClinicSpace.Web.Tests/Integration/WorkflowTests.cs)
checks that each seeded account's hash matches its JSON record and is distinct.

## Tests

```powershell
dotnet build Mpft.ClinicSpace.sln --configuration Release
dotnet test Mpft.ClinicSpace.sln --configuration Release --no-build
```

The integration tests use isolated SQLite databases and cover migration and
seeding, password hashing, access controls, form validation, both decisions,
administrator search and sorting, audit timestamps, competing updates, and
recovery after a capture failure.

Validation included a Release build, automated integration tests and a browser
walkthrough of both roles using sample data.

## AI assistance

AI provided guidance on converting the supplied Excel workbook into JSON seed
files in C# with [ClosedXML](https://docs.closedxml.io/en/latest/) and
`System.Text.Json`.

The **Users** worksheet supplied names, email addresses and roles for
[users.json](src/Mpft.ClinicSpace.Web/Data/Seed/users.json). Each record contains
an Identity password hash. The **Buildings** worksheet was grouped by region
and then by site to produce
[locations.json](src/Mpft.ClinicSpace.Web/Data/Seed/locations.json).

AI also assisted with implementation, tests and documentation. The solution
was checked with a clean-clone build, 15 automated tests and a browser
walkthrough of the requester and administrator workflows.
