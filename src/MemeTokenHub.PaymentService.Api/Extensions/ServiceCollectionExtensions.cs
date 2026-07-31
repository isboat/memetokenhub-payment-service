using System.Net.Http.Headers;
using Azure.Messaging.ServiceBus.Administration;
using Azure.Messaging.ServiceBus;
using MemeTokenHub.PaymentService.Api.Health;
using MemeTokenHub.PaymentService.Api.Options;
using MemeTokenHub.PaymentService.Api.Messaging;
using MemeTokenHub.PaymentService.Api.Providers;
using MemeTokenHub.PaymentService.Api.Repositories;
using MemeTokenHub.PaymentService.Api.Services;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using MongoDB.Driver;

namespace MemeTokenHub.PaymentService.Api.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddPaymentService(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<MongoDbOptions>().Bind(configuration.GetSection(MongoDbOptions.SectionName)).ValidateDataAnnotations().ValidateOnStart();
        services.AddOptions<HelioOptions>().Bind(configuration.GetSection(HelioOptions.SectionName)).ValidateDataAnnotations().ValidateOnStart();
        services.AddOptions<ServiceEndpointsOptions>().Bind(configuration.GetSection(ServiceEndpointsOptions.SectionName)).ValidateDataAnnotations().ValidateOnStart();
        services.AddOptions<ServiceBusOptions>().Bind(configuration.GetSection(ServiceBusOptions.SectionName)).ValidateDataAnnotations().ValidateOnStart();

        MongoDbOptions mongoOptions = configuration.GetSection(MongoDbOptions.SectionName).Get<MongoDbOptions>()
            ?? throw new InvalidOperationException("MongoDb configuration is required.");
        services.AddSingleton<IMongoClient>(_ => new MongoClient(mongoOptions.ConnectionString));
        services.AddSingleton(provider => provider.GetRequiredService<IMongoClient>().GetDatabase(mongoOptions.DatabaseName));
        services.AddSingleton(TimeProvider.System);
        services.AddScoped<MongoPaymentRepository>();
        services.AddScoped<IPaymentRepository>(provider => provider.GetRequiredService<MongoPaymentRepository>());
        services.AddScoped<IEntitlementRepository>(provider => provider.GetRequiredService<MongoPaymentRepository>());
        services.AddScoped<IOutboxRepository, MongoOutboxRepository>();
        services.AddHostedService<MongoIndexInitializer>();
        services.AddScoped<IPaymentService, Services.PaymentService>();
        services.AddScoped<IOfferService, StaticOfferService>();
        services.AddScoped<IResourceValidationService, ResourceValidationService>();
        services.AddSingleton<IWebhookSignatureVerifier, HelioWebhookSignatureVerifier>();

        HelioOptions helioOptions = configuration.GetSection(HelioOptions.SectionName).Get<HelioOptions>()
            ?? throw new InvalidOperationException("Helio configuration is required.");
        services.AddHttpClient<IHelioClient, HelioClient>(client =>
        {
            client.BaseAddress = helioOptions.BaseUrl;
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", helioOptions.ApiKey);
        }).AddStandardResilienceHandler();

        ServiceEndpointsOptions endpoints = configuration.GetSection(ServiceEndpointsOptions.SectionName).Get<ServiceEndpointsOptions>()
            ?? throw new InvalidOperationException("ServiceEndpoints configuration is required.");
        AddServiceClient(services, "UserService", endpoints.UserService);
        AddServiceClient(services, "TokenService", endpoints.TokenService);
        AddServiceClient(services, "SocialService", endpoints.SocialService);
        ServiceBusOptions serviceBusOptions = configuration.GetSection(ServiceBusOptions.SectionName).Get<ServiceBusOptions>()
            ?? throw new InvalidOperationException("ServiceBus configuration is required.");
        services.AddSingleton(new ServiceBusAdministrationClient(serviceBusOptions.ConnectionString));
        services.AddSingleton(new ServiceBusClient(serviceBusOptions.ConnectionString));
        services.AddSingleton(provider => provider.GetRequiredService<ServiceBusClient>().CreateSender(serviceBusOptions.TopicName));
        services.AddHostedService<OutboxPublisher>();

        services.AddHealthChecks()
            .AddCheck("self", () => HealthCheckResult.Healthy("Application is running."), ["self", "ready"])
            .AddCheck<MongoDbHealthCheck>("mongodb", tags: ["ready"])
            .Add(new HealthCheckRegistration("azure-service-bus", provider => new ServiceBusHealthCheck(provider.GetRequiredService<ServiceBusAdministrationClient>(), serviceBusOptions.TopicName), null, ["ready"]))
            .Add(new HealthCheckRegistration("helio", provider => new EndpointHealthCheck(provider.GetRequiredService<IHttpClientFactory>(), "HelioHealth", "health"), null, ["ready"]))
            .Add(new HealthCheckRegistration("user-service", provider => new EndpointHealthCheck(provider.GetRequiredService<IHttpClientFactory>(), "UserService", "health/ready"), null, ["ready"]))
            .Add(new HealthCheckRegistration("token-service", provider => new EndpointHealthCheck(provider.GetRequiredService<IHttpClientFactory>(), "TokenService", "health/ready"), null, ["ready"]))
            .Add(new HealthCheckRegistration("social-service", provider => new EndpointHealthCheck(provider.GetRequiredService<IHttpClientFactory>(), "SocialService", "health/ready"), null, ["ready"]));
        services.AddHttpClient("HelioHealth", client => client.BaseAddress = helioOptions.BaseUrl);
        return services;
    }

    private static void AddServiceClient(IServiceCollection services, string name, Uri baseAddress)
    {
        services.AddHttpClient(name, client => client.BaseAddress = baseAddress).AddStandardResilienceHandler();
    }
}
