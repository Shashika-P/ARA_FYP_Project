using ARA.Domain.Entities;
using System;
using System.Collections.Generic;
using System.Text;

namespace ARA.Domain.Interfaces
{
    public interface ITenantRepository
    {
        Task<Tenant?> GetByIdAsync(string tenantId);
        Task UpdateAsync(Tenant tenant);
        Task<IEnumerable<Tenant>> GetAllAsync();
    }
}
