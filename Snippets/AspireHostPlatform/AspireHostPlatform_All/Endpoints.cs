using Aspire.Hosting;

public class Endpoints
{
    public void Connect(DistributedApplicationBuilder builder)
    {
        var platform = builder
            .AddParticularPlatform("particular")
            .AddDefaultComponents();

        #region aspire-endpoint-connect

        builder.AddDotnetProject("my-endpoint", "../MyEndpoint/MyEndpoint.csproj")
            .WithParticularPlatform(platform);

        #endregion
    }

    public void WaitForPlatform(DistributedApplicationBuilder builder)
    {
        var platform = builder
            .AddParticularPlatform("particular")
            .AddDefaultComponents();

        #region aspire-endpoint-waitfor

        builder.AddDotnetProject("my-endpoint", "../MyEndpoint/MyEndpoint.csproj")
            .WithParticularPlatform(platform)
            .WaitFor(platform);

        #endregion
    }
}
