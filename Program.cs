using Microsoft.Data.SqlClient;

public static class Program
{
    public static void Main(string[] args)
    {
        Console.WriteLine("T-SQL Terminal");
        Console.WriteLine("Type 'exit' to quit.");
        Console.WriteLine("Type 'file <path>' or '@<path>' to execute a SQL file.");
        Console.WriteLine("Enter multiline SQL and finish with a blank line or a line containing '.'.");
        Console.WriteLine();

        string? connectionString = Environment.GetEnvironmentVariable("DB_CONNECT");

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            Console.WriteLine("DB_CONNECT is not set.");
            return;
        }

        // Determine whether to reuse a single connection for the interactive session.
        // Default: reuse = true. Can be controlled by the environment variable `REUSE_CONNECTION`
        // ("true"/"false") and overridden by the CLI flags `--reuse`/`-r` or `--no-reuse`/`-n`.
        bool reuse = true;
        string? reuseEnv = Environment.GetEnvironmentVariable("REUSE_CONNECTION");
        if (!string.IsNullOrWhiteSpace(reuseEnv) && bool.TryParse(reuseEnv, out bool parsedEnv))
        {
            reuse = parsedEnv;
        }

        // Command-line flags override environment.
        if (args != null)
        {
            foreach (var a in args)
            {
                if (a == "--no-reuse" || a == "-n") reuse = false;
                if (a == "--reuse" || a == "-r") reuse = true;
            }
        }

        SqlConnection? connection = null;

        if (reuse)
        {
            connection = new SqlConnection(connectionString);
            try
            {
                connection.Open();
            }
            catch (Exception ex)
            {
                Console.WriteLine("Connection error:");
                Console.WriteLine(ex.ToString());
                return;
            }
        }
        else
        {
            // quick validation of connectivity when not reusing a connection
            try
            {
                using var testConn = new SqlConnection(connectionString);
                testConn.Open();
                testConn.Close();
            }
            catch (Exception ex)
            {
                Console.WriteLine("Connection error:");
                Console.WriteLine(ex.ToString());
                return;
            }
        }

        while (true)
        {
            Console.Write("> ");
            string? firstLine = Console.ReadLine();

            if (string.IsNullOrWhiteSpace(firstLine))
                continue;

            if (firstLine.Trim().Equals("exit", StringComparison.OrdinalIgnoreCase))
                break;

            // Interactive internal commands start with ':' (colon)
            if (firstLine.StartsWith(":", StringComparison.Ordinal))
            {
                string cmd = firstLine[1..].Trim();
                if (string.IsNullOrEmpty(cmd))
                {
                    Console.WriteLine("Commands: :reuse on|off, :mode, :help, exit");
                    continue;
                }

                string[] parts = cmd.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
                string verb = parts[0].ToLowerInvariant();

                if (verb == "reuse")
                {
                    string arg = parts.Length > 1 ? parts[1].ToLowerInvariant() : "toggle";
                    if (arg == "on" || arg == "true")
                    {
                        if (reuse)
                        {
                            Console.WriteLine("Already reusing the same connection.");
                        }
                        else
                        {
                            try
                            {
                                connection = new SqlConnection(connectionString);
                                connection.Open();
                                reuse = true;
                                Console.WriteLine("Switched to reuse mode: a single connection will be reused.");
                            }
                            catch (Exception ex)
                            {
                                Console.WriteLine("Failed to enable reuse: " + ex.Message);
                                connection = null;
                                reuse = false;
                            }
                        }
                    }
                    else if (arg == "off" || arg == "false")
                    {
                        if (!reuse)
                        {
                            Console.WriteLine("Already opening a new connection per command.");
                        }
                        else
                        {
                            try
                            {
                                connection?.Close();
                                connection?.Dispose();
                                connection = null;
                                reuse = false;
                                Console.WriteLine("Switched to no-reuse mode: each command will open its own connection.");
                            }
                            catch (Exception ex)
                            {
                                Console.WriteLine("Failed to disable reuse: " + ex.Message);
                            }
                        }
                    }
                    else if (arg == "toggle")
                    {
                        // simple toggle
                        if (reuse)
                        {
                            connection?.Close();
                            connection?.Dispose();
                            connection = null;
                            reuse = false;
                            Console.WriteLine("Toggled: now opening a new connection per command.");
                        }
                        else
                        {
                            try
                            {
                                connection = new SqlConnection(connectionString);
                                connection.Open();
                                reuse = true;
                                Console.WriteLine("Toggled: now reusing a single connection.");
                            }
                            catch (Exception ex)
                            {
                                Console.WriteLine("Toggle failed: " + ex.Message);
                                connection = null;
                                reuse = false;
                            }
                        }
                    }
                    else
                    {
                        Console.WriteLine("Usage: :reuse on|off");
                    }

                    continue;
                }
                else if (verb == "mode")
                {
                    Console.WriteLine($"Reuse mode: {reuse}");
                    if (reuse && connection != null)
                    {
                        try
                        {
                            using var cmdSpid = new SqlCommand("SELECT @@SPID", connection);
                            var spid = cmdSpid.ExecuteScalar();
                            Console.WriteLine($"Current server session id (SPID): {spid}");
                        }
                        catch (Exception ex)
                        {
                            Console.WriteLine("Could not retrieve SPID: " + ex.Message);
                        }
                    }
                    continue;
                }
                else if (verb == "help")
                {
                    Console.WriteLine(":reuse on|off    - enable/disable reusing a single connection\n:mode            - show current reuse mode and SPID when applicable\n:help            - this message\nexit             - quit");
                    continue;
                }
                else
                {
                    Console.WriteLine("Unknown command. Type :help for available commands.");
                    continue;
                }
            }

            if (TryResolveSqlFileCommand(firstLine, out string? filePath))
            {
                if (reuse)
                    ExecuteSqlFile(filePath!, connection!);
                else
                    ExecuteSqlFileNewConnection(filePath!, connectionString);
            }
            else
            {
                string sqlText = ReadSqlInput(firstLine);
                if (string.IsNullOrWhiteSpace(sqlText))
                    continue;

                if (reuse)
                    ExecuteSql(connection!, sqlText);
                else
                    ExecuteSqlNewConnection(connectionString, sqlText);
            }

            Console.WriteLine();
        }
    }

    static string ReadSqlInput(string firstLine)
    {
        List<string> lines = new List<string> { firstLine };

        while (true)
        {
            Console.Write("... ");
            string? nextLine = Console.ReadLine();

            if (nextLine == null)
                break;

            if (string.IsNullOrWhiteSpace(nextLine))
                break;

            if (nextLine.Trim().Equals(".", StringComparison.Ordinal))
                break;

            lines.Add(nextLine);
        }

        return string.Join(Environment.NewLine, lines);
    }

    public static bool TryResolveSqlFileCommand(string input, out string? filePath)
    {
        filePath = null;
        string trimmedInput = input.Trim();

        if (trimmedInput.StartsWith("file ", StringComparison.OrdinalIgnoreCase))
        {
            filePath = trimmedInput[5..].Trim();
        }
        else if (trimmedInput.StartsWith("@", StringComparison.OrdinalIgnoreCase))
        {
            filePath = trimmedInput[1..].Trim();
        }
        else
        {
            return false;
        }

        if (filePath.StartsWith("\"", StringComparison.Ordinal) && filePath.EndsWith("\"", StringComparison.Ordinal) && filePath.Length >= 2)
        {
            filePath = filePath[1..^1];
        }

        return !string.IsNullOrWhiteSpace(filePath);
    }

    static void ExecuteSql(SqlConnection connection, string sqlText)
    {
        try
        {
            using var command = new SqlCommand(sqlText, connection);
            using var reader = command.ExecuteReader();

            int resultSetIndex = 0;
            do
            {
                int rowCount = 0;
                while (reader.Read())
                {
                    rowCount++;
                    for (int i = 0; i < reader.FieldCount; i++)
                    {
                        Console.Write($"{reader.GetName(i)} {i}: {reader[i]}  ");
                    }
                    Console.WriteLine();
                }

                if (rowCount == 0)
                {
                    if (resultSetIndex == 0)
                    {
                        Console.WriteLine("(no rows)");
                    }
                }

                resultSetIndex++;
            } while (reader.NextResult());
        }
        catch (Exception ex)
        {
            Console.WriteLine("Error: " + ex.Message);
        }
    }

    static void ExecuteSqlNewConnection(string connectionString, string sqlText)
    {
        try
        {
            using var connection = new SqlConnection(connectionString);
            connection.Open();

            using var command = new SqlCommand(sqlText, connection);
            using var reader = command.ExecuteReader();

            int resultSetIndex = 0;
            do
            {
                int rowCount = 0;
                while (reader.Read())
                {
                    rowCount++;
                    for (int i = 0; i < reader.FieldCount; i++)
                    {
                        Console.Write($"{reader.GetName(i)} {i}: {reader[i]}  ");
                    }
                    Console.WriteLine();
                }

                if (rowCount == 0)
                {
                    if (resultSetIndex == 0)
                    {
                        Console.WriteLine("(no rows)");
                    }
                }

                resultSetIndex++;
            } while (reader.NextResult());
        }
        catch (Exception ex)
        {
            Console.WriteLine("Error: " + ex.Message);
        }
    }

    static void ExecuteSqlFile(string filePath, SqlConnection connection)
    {
        if (!File.Exists(filePath))
        {
            Console.WriteLine($"File not found: {filePath}");
            return;
        }

        try
        {
            string sql = File.ReadAllText(filePath);
            if (string.IsNullOrWhiteSpace(sql))
            {
                Console.WriteLine("(empty file)");
                return;
            }

            Console.WriteLine($"Executing SQL file: {Path.GetFullPath(filePath)}");
            ExecuteSql(connection, sql);
        }
        catch (Exception ex)
        {
            Console.WriteLine("Error: " + ex.Message);
        }
    }

    static void ExecuteSqlFileNewConnection(string filePath, string connectionString)
    {
        if (!File.Exists(filePath))
        {
            Console.WriteLine($"File not found: {filePath}");
            return;
        }

        try
        {
            string sql = File.ReadAllText(filePath);
            if (string.IsNullOrWhiteSpace(sql))
            {
                Console.WriteLine("(empty file)");
                return;
            }

            Console.WriteLine($"Executing SQL file: {Path.GetFullPath(filePath)}");
            ExecuteSqlNewConnection(connectionString, sql);
        }
        catch (Exception ex)
        {
            Console.WriteLine("Error: " + ex.Message);
        }
    }
}