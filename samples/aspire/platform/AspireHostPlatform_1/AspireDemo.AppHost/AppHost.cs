var builder = DistributedApplication.CreateBuilder(args);

#region platform-config
var platform = builder.AddParticularPlatform("particular");

platform.AddStorageRavenDB("particular-persistence");

platform.AddDefaultComponents();
#endregion

#region endpoints
var sales = builder.AddDotnetProject("Sales", "../Sales/Sales.csproj")
    .WithParticularPlatform(platform);

builder.AddDotnetProject("ClientUI", "../ClientUI/ClientUI.csproj")
    .WaitFor(sales)
    .WithParticularPlatform(platform);
#endregion

builder.Build().Run();