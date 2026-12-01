var builder = DistributedApplication.CreateBuilder(args);

#region platform-config
var platform = builder
    .AddParticularPlatform("particular")
    .AddDefaultComponents();
#endregion

#region endpoints
var sales = builder.AddDotnetProject("Sales", "../Sales")
    .WithParticularPlatform(platform);

builder.AddDotnetProject("ClientUI", "../ClientUI")
    .WaitFor(sales)
    .WithParticularPlatform(platform);
#endregion

builder.Build().Run();