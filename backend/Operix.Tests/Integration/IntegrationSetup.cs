namespace Operix.Tests.Integration;

/// <summary>Starts one API and one clean database for every integration test in the run.</summary>
[SetUpFixture]
public class IntegrationSetup
{
    public static OperixApiFactory? Factory { get; private set; }

    [OneTimeSetUp]
    public async Task StartApi()
    {
        var connectionString = TestDatabase.ConnectionString;
        if (string.IsNullOrWhiteSpace(connectionString))
            return;

        // Program.cs sets this switch too, but Npgsql reads it once, on first use, which here is the DROP DATABASE below.
        AppContext.SetSwitch("Npgsql.EnableLegacyTimestampBehavior", true);
        await TestDatabase.RecreateAsync(connectionString);
        Factory = new OperixApiFactory(connectionString);
        // Creating a client boots the host, which applies the migrations.
        Factory.CreateClient().Dispose();
    }

    [OneTimeTearDown]
    public async Task StopApi()
    {
        if (Factory is not null)
            await Factory.DisposeAsync();
    }
}
