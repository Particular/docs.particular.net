using System;
using Google.Api.Gax;
using Google.Apis.Auth.OAuth2;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using NServiceBus;

class Usage
{
    void Basic(EndpointConfiguration endpointConfiguration)
    {
        #region googlepubsub-config-basic

        var options = new GooglePubSubTransportOptions
        {
            ProjectId = "my-project-id"
        };

        var transport = new GooglePubSubTransport(options);
        endpointConfiguration.UseTransport(transport);

        #endregion
    }

    void Emulator(EndpointConfiguration endpointConfiguration)
    {
        #region googlepubsub-emulator

        var options = new GooglePubSubTransportOptions
        {
            ProjectId = "local-project",
            EmulatorDetection = EmulatorDetection.EmulatorOnly
        };

        var transport = new GooglePubSubTransport(options);
        endpointConfiguration.UseTransport(transport);

        #endregion
    }

    void Binding(EndpointConfiguration endpointConfiguration, IConfiguration configuration)
    {
        #region googlepubsub-config-binding

        var options = new GooglePubSubTransportOptions();
        configuration.GetSection("GooglePubSub").Bind(options);

        var transport = new GooglePubSubTransport(options);
        endpointConfiguration.UseTransport(transport);

        #endregion
    }

    void Credentials(IServiceCollection services)
    {
        #region googlepubsub-credentials

        var credential = CredentialFactory
            .FromFile<ServiceAccountCredential>("service-account.json")
            .ToGoogleCredential();

        services.AddSingleton(credential);

        #endregion
    }

    void ServiceEndpoint()
    {
        #region googlepubsub-service-endpoint

        var options = new GooglePubSubTransportOptions
        {
            ServiceEndpoint = "us-central1-pubsub.googleapis.com:443"
        };

        #endregion
    }

    void PublishBatching()
    {
        #region googlepubsub-publish-batching

        var options = new GooglePubSubTransportOptions
        {
            PublishBatchMaxMessages = 500,
            PublishBatchMaxBytes = 5_000_000,
            PublishBatchDelay = TimeSpan.FromMilliseconds(50)
        };

        #endregion
    }

    void LeaseRenewal()
    {
        #region googlepubsub-lease-renewal

        var options = new GooglePubSubTransportOptions
        {
            MaxAutoLeaseRenewalDuration = TimeSpan.FromHours(2)
        };

        #endregion
    }

    void ConnectionFailures()
    {
        #region googlepubsub-circuit-breaker

        var options = new GooglePubSubTransportOptions
        {
            TimeToWaitBeforeTriggeringCircuitBreaker = TimeSpan.FromMinutes(5)
        };

        #endregion
    }

    void ResourceNamePrefix()
    {
        #region googlepubsub-resource-name-prefix

        var options = new GooglePubSubTransportOptions
        {
            ResourceNamePrefix = "staging-"
        };

        #endregion
    }

    void DelayedRetries(EndpointConfiguration endpointConfiguration)
    {
        #region googlepubsub-delayed-retries

        var recoverability = endpointConfiguration.Recoverability();
        recoverability.Delayed(delayed =>
        {
            // The last retry is delayed by 3 x 3 = 9 minutes, which is within the 600-second limit
            delayed.NumberOfRetries(3);
            delayed.TimeIncrease(TimeSpan.FromMinutes(3));
        });

        #endregion
    }

    void TransactionsDisabled(EndpointConfiguration endpointConfiguration)
    {
        #region googlepubsub-transactions-none

        var transport = new GooglePubSubTransport
        {
            TransportTransactionMode = TransportTransactionMode.None
        };
        endpointConfiguration.UseTransport(transport);

        var recoverability = endpointConfiguration.Recoverability();
        recoverability.Immediate(immediate => immediate.NumberOfRetries(0));
        recoverability.Delayed(delayed => delayed.NumberOfRetries(0));

        #endregion
    }
}
