# TsqlTerminal

TsqlTerminal is a small .NET console application for connecting to a SQL Server database and running T-SQL statements interactively. It connects to any accessible SQL Server instance (a local installation is not required) and is cross-platform — it runs on both Windows and Linux using .NET 10.

## What it does

TsqlTerminal:
- reads a SQL Server connection string from the `DB_CONNECT` environment variable
- validates the connection on startup and reports connection failures
- opens a connection and starts an interactive command loop
- executes each entered T-SQL statement or SQL script file
- prints result sets row by row until you type `exit`

## Prerequisites

- .NET SDK 10.0 or later
- Access to a SQL Server instance

## Setup

1. Environment variables

Set the environment variables the app reads:

DB_CONNECT (required) - SQL Server connection string. Examples:

   PowerShell (SQL login):
   ```powershell
   $env:DB_CONNECT = "Server=your-server;Database=your-database;User Id=your-user;Password=your-password;Encrypt=True;TrustServerCertificate=True;"
   ```

   PowerShell (Windows/Active Directory account):
   ```powershell
   $env:DB_CONNECT = "Server=your-server;Database=your-database;Integrated Security=True;Encrypt=True;TrustServerCertificate=True;"
   ```

   Command Prompt (cmd.exe):
   ```cmd
   set DB_CONNECT=Server=your-server;Database=your-database;User Id=your-user;Password=your-password;Encrypt=True;TrustServerCertificate=True;
   ```

   Command Prompt (cmd.exe, Windows/Active Directory account):
   ```cmd
   set DB_CONNECT=Server=your-server;Database=your-database;Integrated Security=True;Encrypt=True;TrustServerCertificate=True;
   ```

REUSE_CONNECTION (optional) - Controls whether the app reuses a single SqlConnection for the interactive session. Valid values: `true` or `false`. If not set, the app uses its default behavior (reuse enabled).

   PowerShell:
   ```powershell
   $env:REUSE_CONNECTION = "true"
   ```

   Command Prompt (cmd.exe):
   ```cmd
   set REUSE_CONNECTION=true
   ```

Note: Command-line flags (`--no-reuse` / `-n` and `--reuse` / `-r`) override the environment variable. You can also toggle reuse at runtime from the interactive prompt (see Interactive runtime command below).

2. Build and run the app:

   ```bash
   dotnet build
   dotnet run
   ```

## Usage

Once the app starts, enter a T-SQL statement at the prompt, for example:

```sql
> SELECT TOP 10 * FROM dbo.YourTable;
```

You can also run a SQL script from disk by entering either of these commands:

```text
> file C:\path\to\script.sql
> @C:\path\to\script.sql
```

Example scripts included in example_scripts/

The repository includes several example SQL scripts (copied to the application's output directory at build). Run them from the interactive prompt using their relative path, for example:

```text
> file example_scripts\script.sql
> @example_scripts\script_get_resultsets.sql
```

You can also toggle the reuse behavior at runtime from within the interactive session using the `:` prefix commands:

- `:reuse on` or `:reuse off` — enable or disable reusing a single connection for the remainder of the session.
- `:mode` — show the current reuse mode and, when reuse is enabled, the current SQL Server session id (SPID).
- `:help` — show the internal command list.
  
Brief descriptions:

- example_scripts/script.sql — Simple query against dbo.sysssislog that selects the top 1000 rows; useful to verify connectivity and view SSIS logging rows.
- example_scripts/script_get_resultsets.sql — Demonstrates building a temporary table, generating a WITH RESULT SETS specification from temp table metadata, and executing dynamic SQL with that result-set definition. Prints the generated EXEC wrapper and executes inside a TRY/CATCH.
- example_scripts/script_session.sql — Creates a session-scoped temp table (#temptable2) to demonstrate that temp tables and other session state persist when connection reuse is enabled.
- example_scripts/script_temptable.sql — Creates a temp table and then generates a CREATE TABLE script for the temp table by reading tempdb metadata (useful for reproducing table schema outside the session).
- example_scripts/ssis_logging_report.sql — A larger example that aggregates SSIS sysssislog data into package run statistics and detailed execution timelines for reporting and analysis.

Type `exit` to quit.

## Notes

- The app is intentionally simple and is best suited for quick ad-hoc database queries.
- Errors from the SQL connection or query execution are printed to the console.
- The current implementation expects a single SQL command per input line for inline commands.
- SQL files can contain multiple statements and will be executed as a script.

## Connection and session behavior

- The app reads `DB_CONNECT` and opens a single `SqlConnection` when it starts. That connection is kept open and reused for all commands entered during the interactive session. As a result, session-scoped state on the server (for example, local temp tables like `#temp`, `SET` options, or `CONTEXT_INFO`) will persist across multiple commands entered during the same run of the application.

- Previous versions of the app created a new `SqlConnection` per execution; this build reuses one connection by default to preserve session state for interactive workflows.

- ADO.NET connection pooling is still in effect for other scenarios (for example, if you open new `SqlConnection` instances elsewhere). If you need to force a new server session for each execution (guaranteeing a different SQL Server session id/SPID), either disable pooling in the connection string (`Pooling=false;`) or explicitly clear pools with `SqlConnection.ClearPool` / `SqlConnection.ClearAllPools`.

### Examples

- Reuse the same session (default behavior): the app opens the connection once and uses it for all commands during that run.

- Force a fresh server session each time (not typical for interactive use): add `Pooling=false` to your connection string:

```
Server=...;Database=...;User Id=...;Password=...;Pooling=false;Encrypt=True;TrustServerCertificate=True;
```

Toggle reuse behavior

 - CLI flag: pass `--no-reuse` or `-n` to open a fresh connection per command, or pass `--reuse` or `-r` to explicitly reuse a single connection (default). Command-line flags override environment variables (see Setup above).

Examples:

```powershell
dotnet run -- --no-reuse   # open a new logical connection for every execution
dotnet run -- -r          # reuse a single connection for the whole interactive session
```

These options let you choose whether session-scoped state (temp tables, SET options) persists across commands or each execution runs in an isolated session.

### Interactive runtime command

You can also toggle the reuse behavior at runtime from within the interactive session using the `:` prefix commands:

- `:reuse on` or `:reuse off` — enable or disable reusing a single connection for the remainder of the session.
- `:mode` — show the current reuse mode and, when reuse is enabled, the current SQL Server session id (SPID).
- `:help` — show the internal command list.

Example interactive use:

```text
> :mode
Reuse mode: True
Current server session id (SPID): 57
> :reuse off
Switched to no-reuse mode: each command will open its own connection.
> :mode
Reuse mode: False
```
