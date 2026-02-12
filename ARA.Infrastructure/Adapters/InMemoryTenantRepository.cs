using ARA.Domain.Entities;
using ARA.Domain.Interfaces;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Text;

namespace ARA.Infrastructure.Adapters
{
    public class InMemoryTenantRepository : ITenantRepository
    {
        // Best Practice: Use ConcurrentDictionary for thread safety in background workers
        private static readonly ConcurrentDictionary<string, Tenant> _store = new();

        public Task<Tenant?> GetByIdAsync(string tenantId)
        {
            if (_store.TryGetValue(tenantId, out var tenant))
            {
                return Task.FromResult<Tenant?>(tenant);
            }
            return Task.FromResult<Tenant?>(null);
        }

        public Task UpdateAsync(Tenant tenant)
        {
            // Update or Add (Upsert)
            _store.AddOrUpdate(tenant.TenantId, tenant, (key, existing) => tenant);
            return Task.CompletedTask;
        }

        public Task<IEnumerable<Tenant>> GetAllAsync()
        {
            return Task.FromResult<IEnumerable<Tenant>>(_store.Values);
        }
    }
}
