using System;
using System.Collections.Generic;
using System.Text;

namespace ARA.Domain.Interfaces
{
    public interface IServiceMesh
    {
        // The Domain doesn't care if it's Istio, Linkerd, or Nginx.
        // It just commands: "Throttle this tenant."
        Task ApplyIsolationPolicyAsync(string tenantId);

        // Command: "Remove restrictions."
        Task RemoveIsolationPolicyAsync(string tenantId);
    }
}
