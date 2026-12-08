# BudgetPulse

BudgetPulse is an ASP.NET Core MVC personal finance application targeting .NET 10. Each Identity account owns its categories, monthly budgets, and transactions. SQL Server verifies category ownership through composite foreign keys.

## Run in Visual Studio

Open `BudgetPulse.slnx`. Use a Visual Studio installation with ASP.NET development, .NET 10 targeting support, and SQL Server Express LocalDB. In the solution terminal, run:

```powershell
dotnet restore
dotnet tool restore
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=(localdb)\mssqllocaldb;Database=BudgetPulseDb;Trusted_Connection=True" --project BudgetPulse
dotnet build --no-restore
dotnet ef migrations list --project BudgetPulse
dotnet ef migrations script --idempotent --project BudgetPulse --output "$env:TEMP/BudgetPulse-migration.sql"
```

Review the generated SQL and database name. For a fresh database or one already managed by these migrations, run `dotnet ef database update --project BudgetPulse`. For a populated database with no matching migration history, back it up and compare its schema and ownership data before proceeding. Recover from failed migrations by inspecting the error, current schema, and `__EFMigrationsHistory` before retrying. For later model changes, generate a named migration with `dotnet ef migrations add ChangeName --project BudgetPulse` and review both directions.

Select the **https** launch profile and press **F5**. Register a new account to receive six private starter categories. The application uses Identity's password validation and sign-in implementation. For deployment, set `ConnectionStrings__DefaultConnection` in the host's secret configuration, apply the reviewed migrations, and serve over HTTPS.

## Monthly calculations

Transactions use positive amounts with up to two decimal places. The category determines whether an amount is income or expense. Each account can set one limit per expense category per calendar month. Changing the type or deleting a category already referenced by financial records is blocked.

The dashboard filters by the recorded transaction date. Net cash flow equals income minus all expenses. Budget remaining equals the sum of limits minus spending in budgeted categories. Unbudgeted spending appears in its own category row and counts toward total expenses. Utilization equals budgeted spending divided by total limits and displays as unavailable when the denominator is zero. Format values consistently in a single currency when entering records.

## Verification

From the solution folder, run `powershell -ExecutionPolicy Bypass -File tests/verify.ps1` with Python 3 available as `python`. The runner builds the solution, applies migrations to the dedicated **BudgetPulseVerification** LocalDB database, starts a loopback test server, and exercises registration, login, logout, CRUD, ownership, antiforgery, decimal validation, month boundaries and totals. Each run creates two test accounts in that database. Development data stays in BudgetPulseDb.

For UI acceptance in Visual Studio, use the browser's narrow viewport, tab through the navigation and forms, submit a blank required field, cancel and confirm a deletion, and compare the dashboard with the transaction list for the same month. Repeat invalid submissions with JavaScript disabled to check server-side feedback.

## Git workflow

Use `main` for verified releases, `develop` for integration, and a focused feature or fix branch for changes. For example:

```powershell
git fetch origin
git switch develop
git switch -c feat/financial-reports
git status --short
git add --patch
git diff --cached --check
git diff --cached
git commit -m "Add monthly financial reports"
git push -u origin feat/financial-reports
```

Explicitly stage intended new files. Before pushing, inspect all staged paths and changes for credentials, local configuration, SQL data files, and build outputs. Open a pull request into develop, resolve conflicts on the feature branch, rerun verification, and merge after review. Promote verified develop changes through a pull request into main. In GitHub repository settings, create a branch ruleset targeting main that requires a pull request, blocks force pushes and deletion, and requires any configured build checks.
