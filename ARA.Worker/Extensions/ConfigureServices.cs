using ARA.Domain.Interfaces;
using ARA.Infrastructure.Adapters;
using k8s;
using System;
using System.Collections.Generic;
using System.Text;

namespace ARA.Worker.Extensions
{
    public static class ConfigureServices
    {
        public static IHostApplicationBuilder AddWorkerServices(this IHostApplicationBuilder builder)
        {
            // 1. Layer: Infrastructure (Adapters)
            // Best Practice: Use AddHttpClient for resilience and connection pooling
            builder.Services.AddHttpClient();
            builder.Services.AddHttpClient<IMetricsProvider, PrometheusMetricsProvider>();

            // Kubernetes Client (for Istio)
            // Best Practice: Load KubeConfig from default location (~/.kube/config)
            builder.Services.AddSingleton<IKubernetes>(sp =>
            {
                var config = KubernetesClientConfiguration.BuildDefaultConfig();
                return new Kubernetes(config);
            });

            // Istio Adapter
            builder.Services.AddSingleton<IServiceMesh, IstioServiceMesh>();

            // Repository (State)
            // Best Practice: Singleton because we are using In-Memory storage 
            // (If using Redis, Scoped or Singleton is fine depending on client lifecycle)
            builder.Services.AddSingleton<ITenantRepository, InMemoryTenantRepository>();
            builder.Services.AddSingleton<IMetricsRepository, CsvMetricsRepository>();

            // 2. Layer: Application (Use Cases)
            // We will register your handlers here later (e.g., builder.Services.AddScoped<IsolateTenantHandler>();)
            builder.Services.AddTransient<ARA.Application.UseCases.IsolateTenantHandler>();

            // 3. Layer: Worker (Entry Point)
            // Registers the background loop
            builder.Services.AddHostedService<Worker>();

            return builder;
        }
    }
}
