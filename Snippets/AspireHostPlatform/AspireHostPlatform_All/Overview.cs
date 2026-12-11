using Aspire.Hosting;

public class Overview
{
    public void AppHost(string[] args)
    {
#region aspire-apphost
        var builder = DistributedApplication.CreateBuilder(args);

        var platform = builder.AddParticularPlatform("particular");

        platform.AddStorageRavenDB("particular-persistence");

        platform.AddDefaultComponents();

        var sales = builder.AddDotnetProject("Sales", "../Sales/Sales.csproj")
            .WithParticularPlatform(platform);

        builder.AddDotnetProject("ClientUI", "../ClientUI/ClientUI.csproj")
            .WaitFor(sales)
            .WithParticularPlatform(platform);

        builder.Build().Run();
#endregion
    }
}
