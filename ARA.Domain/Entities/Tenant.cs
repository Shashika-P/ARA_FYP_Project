using System;
using System.Collections.Generic;
using System.Text;

namespace ARA.Domain.Entities
{
    public class Tenant
    {
        // Identification
        public string TenantId { get; private set; }
        public string Name { get; private set; }

        // State
        public TenantStatus Status { get; private set; }
        public int IsolationCount { get; private set; }
        public DateTime? LastIsolatedAtUtc { get; private set; }

        // Constructor ensures a valid state from creation
        public Tenant(string tenantId, string name)
        {
            if (string.IsNullOrWhiteSpace(tenantId))
                throw new ArgumentNullException(nameof(tenantId));

            TenantId = tenantId;
            Name = name;
            Status = TenantStatus.Active;
            IsolationCount = 0;
        }

        // Behavior: The logic to isolate a tenant
        public void Isolate()
        {
            if (Status == TenantStatus.Isolated) return;

            Status = TenantStatus.Isolated;
            LastIsolatedAtUtc = DateTime.UtcNow;
            IsolationCount++;
        }

        // Behavior: The logic to restore a tenant
        public void Restore()
        {
            if (Status == TenantStatus.Active) return;

            Status = TenantStatus.Active;
            // We keep the LastIsolatedAtUtc for audit history
        }

        // Behavior: Check if we are in cool-down
        public bool IsInCoolDown(TimeSpan coolDownPeriod)
        {
            if (Status != TenantStatus.Isolated) return false;
            if (!LastIsolatedAtUtc.HasValue) return false;

            // If time passed is greater than cooldown, we are ready to restore
            return (DateTime.UtcNow - LastIsolatedAtUtc.Value) < coolDownPeriod;
        }
    }
}
