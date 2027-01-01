var builder = DistributedApplication.CreateBuilder(args);

#region aspire-otel-endpoints
var sales = builder.AddDotnetProject("Sales", "../Sales/Sales.csproj");

builder.AddDotnetProject("ClientUI", "../ClientUI/ClientUI.csproj")
    .WaitFor(sales);
#endregion

builder.Build().Run();
