using System;
using System.Collections.Generic;
using System.Text;

namespace ARA.Domain.Entities
{
    public enum TenantStatus
    {
        Active = 0,     // Normal state
        Warning = 1,    // High resource usage detected
        Isolated = 2,   // Currently blocked/throttled
        CoolDown = 3    // In probation period before full restore
    }
}
