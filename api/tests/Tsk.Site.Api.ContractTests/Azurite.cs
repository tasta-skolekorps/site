namespace Tsk.Site.Api.ContractTests;

internal static class Azurite
{
    private const string Variable = "TSK_AZURITE_CONNECTION_STRING";

    // Skips without Azurite on a developer machine, but never in CI.
    public static string ConnectionString()
    {
        var connectionString = Environment.GetEnvironmentVariable(Variable);
        if (!string.IsNullOrEmpty(connectionString))
        {
            return connectionString;
        }

        if (Environment.GetEnvironmentVariable("CI") == "true")
        {
            Assert.Fail($"{Variable} must be set in CI.");
        }

        Assert.Skip($"Set {Variable} to run against Azurite.");
        return string.Empty;
    }
}
