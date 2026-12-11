var builder = DistributedApplication.CreateBuilder(args);

#region platform-config
var region = "us-west-1";

//optional: prefix to avoid conflicts with existing queues in the AWS account.
var resourceNamePrefix = "particular-aspire-demo-";

var accessKey = builder.AddParameter("accessKey");
var accessSecret = builder.AddParameter("secretKey", secret:true);

var platform = builder
    .AddParticularPlatform("particular")
    .WithTransportAmazonSqs(
        region,
        accessKey.Resource,
        accessSecret.Resource,
        conf =>
        {
            conf.QueueNamePrefix = resourceNamePrefix;
            conf.TopicNamePrefix = resourceNamePrefix;
        }
    );

platform.AddStorageRavenDB("particular-persistence");

platform.AddDefaultComponents();
#endregion

#region endpoints
var sales = builder.AddDotnetProject("Sales", "../Sales/Sales.csproj")
    .WaitFor(platform)
    .WithEnvironment("RESOURCE_NAME_PREFIX", resourceNamePrefix)
    .WithParticularPlatform(platform);

builder.AddDotnetProject("ClientUI", "../ClientUI/ClientUI.csproj")
    .WaitFor(sales)
    .WithEnvironment("RESOURCE_NAME_PREFIX", resourceNamePrefix)
    .WithParticularPlatform(platform);
#endregion

builder.Build().Run();