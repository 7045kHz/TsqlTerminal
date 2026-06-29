namespace TsqlTerminalTests;

public class ProgramTests
{
    [TestCase("file script.sql", "script.sql")]
    [TestCase("@example_scripts/script.sql", "example_scripts/script.sql")]
    [TestCase("  file   script.sql  ", "script.sql")]
    public void TryResolveSqlFileCommand_ParsesValidFileCommands(string input, string expected)
    {
        bool success = Program.TryResolveSqlFileCommand(input, out string? filePath);

        Assert.That(success, Is.True);
        Assert.That(filePath, Is.EqualTo(expected));
    }

    [TestCase("SELECT 1")]
    [TestCase("")]
    [TestCase("   ")]
    public void TryResolveSqlFileCommand_ReturnsFalse_ForNonFileCommands(string input)
    {
        bool success = Program.TryResolveSqlFileCommand(input, out string? filePath);

        Assert.That(success, Is.False);
        Assert.That(filePath, Is.Null);
    }

    [Test]
    public void TryResolveSqlFileCommand_UnquotesQuotedPaths()
    {
        bool success = Program.TryResolveSqlFileCommand("file \"script.sql\"", out string? filePath);

        Assert.That(success, Is.True);
        Assert.That(filePath, Is.EqualTo("script.sql"));
    }
}
