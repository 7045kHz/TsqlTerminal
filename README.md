# TsqlTerminal

TsqlTerminal is a small .NET console application for connecting to a SQL Server database and running T-SQL statements interactively.

## What it does

The app:
- reads a SQL Server connection string from the `DB_CONNECT` environment variable
- validates the connection on startup and reports connection failures
- opens a connection and starts an interactive command loop
- executes each entered T-SQL statement or SQL script file
- prints result sets row by row until you type `exit`

## Prerequisites

- .NET SDK 10.0 or later
- Access to a SQL Server instance

## Setup

1. Set the connection string environment variable:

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

2. Build and run the app:

   ```bash
   dotnet build
   dotnet run
   ```

## Usage

Once the app starts, enter a T-SQL statement at the prompt, for example:

```sql
SELECT TOP 10 * FROM dbo.YourTable;
```

You can also run a SQL script from disk by entering either of these commands:

```text
file C:\path\to\script.sql
@C:\path\to\script.sql
```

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

Examples

- Reuse the same session (default behavior): the app opens the connection once and uses it for all commands during that run.

- Force a fresh server session each time (not typical for interactive use): add `Pooling=false` to your connection string:

```
Server=...;Database=...;User Id=...;Password=...;Pooling=false;Encrypt=True;TrustServerCertificate=True;
```

Toggle reuse behavior

 - CLI flag: pass `--no-reuse` or `-n` to open a fresh connection per command, or pass `--reuse` or `-r` to explicitly reuse a single connection (default).
 - Environment variable: set `REUSE_CONNECTION=true` or `REUSE_CONNECTION=false` to control the default behavior. Command-line flags override the environment variable.

Examples:

```powershell
dotnet run -- --no-reuse   # open a new logical connection for every execution
dotnet run -- -r          # reuse a single connection for the whole interactive session
```

These options let you choose whether session-scoped state (temp tables, SET options) persists across commands or each execution runs in an isolated session.

Interactive runtime command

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
