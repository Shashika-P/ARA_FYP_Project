using ARA.Domain.Interfaces;
using k8s;
using k8s.Models;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Text;

namespace ARA.Infrastructure.Adapters
{
    public class IstioServiceMesh : IServiceMesh
    {
        private readonly IKubernetes _kubernetes;
        private readonly ILogger<IstioServiceMesh> _logger;

        // Constants for Istio CRD (Custom Resource Definition)
        private const string Group = "networking.istio.io";
        private const string Version = "v1alpha3";
        private const string Plural = "virtualservices";
        private const string Namespace = "default"; // Configurable in real app
        private const string VictimServiceName = "victim-service-vs"; // The VS we are patching

        public IstioServiceMesh(IKubernetes kubernetes, ILogger<IstioServiceMesh> logger)
        {
            _kubernetes = kubernetes;
            _logger = logger;
        }

        public async Task ApplyIsolationPolicyAsync(string tenantId)
        {
            _logger.LogInformation("Enforcing ISTIO Policy: Throttling Tenant {TenantId}", tenantId);

            // In a real scenario, we would PATCH the existing VirtualService.
            // For the Stage 1 Prototype, we will construct a 'Fault Injection' rule.

            // This is the JSON Patch (Merge Patch) to inject a 429 Error (Too Many Requests)
            var patch = new
            {
                spec = new
                {
                    http = new object[]
                    {
                        // Rule 1: Match the Bad Tenant and Abort
                        new
                        {
                            match = new object[]
                            {
                                new { headers = new { x_tenant_id = new { exact = tenantId } } }
                            },
                            fault = new
                            {
                                abort = new
                                {
                                    httpStatus = 429,
                                    percentage = new { value = 100 }
                                }
                            },
                            route = new object[]
                            {
                                new { destination = new { host = "victim-service" } }
                            }
                        },
                        // Rule 2: Default Route (Good Tenants) - pass through
                        new
                        {
                            route = new object[]
                            {
                                new { destination = new { host = "victim-service" } }
                            }
                        }
                    }
                }
            };

            try
            {
                // Best Practice: Use PatchNamespacedCustomObjectAsync
                // We assume the VirtualService 'victim-service-vs' already exists (created by deployment)
                var patchJson = new V1Patch(patch, V1Patch.PatchType.MergePatch);

                await _kubernetes.CustomObjects.PatchNamespacedCustomObjectAsync(
                    patchJson, Group, Version, Namespace, Plural, VictimServiceName
                );
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to apply Istio Policy for {TenantId}", tenantId);
                // Don't throw; we want the worker loop to continue
            }
        }

        public async Task RemoveIsolationPolicyAsync(string tenantId)
        {
            _logger.LogInformation("Removing ISTIO Policy for Tenant {TenantId}", tenantId);

            // To remove, we overwrite with the "Clean" configuration (Only default route)
            var cleanPatch = new
            {
                spec = new
                {
                    http = new object[]
                    {
                        new
                        {
                            route = new object[]
                            {
                                new { destination = new { host = "victim-service" } }
                            }
                        }
                    }
                }
            };

            try
            {
                var patchJson = new V1Patch(cleanPatch, V1Patch.PatchType.MergePatch);

                await _kubernetes.CustomObjects.PatchNamespacedCustomObjectAsync(
                    patchJson, Group, Version, Namespace, Plural, VictimServiceName
                );
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to remove Istio Policy for {TenantId}", tenantId);
            }
        }
    }
}
