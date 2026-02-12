// import http from 'k6/http';
// import { sleep } from 'k6';

// export const options = {
//   scenarios: {
//     // 1. Model Citizen (Steady)
//     tenant_A: {
//       executor: 'constant-vus',
//       vus: 2,
//       duration: '10m', // Run for 10 mins to gather data
//       exec: 'tenantA_Flow',
//     },
//     // 2. The Spiky User (Bursts)
//     tenant_B: {
//       executor: 'ramping-vus',
//       startVUs: 0,
//       stages: [
//         { duration: '2m', target: 0 },
//         { duration: '10s', target: 5 }, // Spike!
//         { duration: '1m', target: 0 },  // Cool down
//         { duration: '10s', target: 5 }, // Spike!
//         { duration: '6m', target: 0 },
//       ],
//       exec: 'tenantB_Flow',
//     },
//     // 3. The Attacker (Heavy)
//     tenant_C: {
//       executor: 'ramping-vus',
//       startVUs: 0,
//       stages: [
//         { duration: '1m', target: 0 },
//         { duration: '30s', target: 15 }, // Attack starts
//         { duration: '8m', target: 20 },  // Sustained attack
//         { duration: '30s', target: 0 },
//       ],
//       exec: 'tenantC_Flow',
//     },
//     // 4. The Creeper (Slow Ramp)
//     tenant_D: {
//       executor: 'ramping-vus',
//       startVUs: 1,
//       stages: [
//         { duration: '10m', target: 8 }, // Slow, steady increase
//       ],
//       exec: 'tenantD_Flow',
//     },
//     // 5. The Idle (Noise)
//     tenant_E: {
//       executor: 'per-vu-iterations',
//       vus: 1,
//       iterations: 50,
//       maxDuration: '10m',
//       exec: 'tenantE_Flow',
//     },
//   },
// };

// const BASE_URL = 'http://localhost:5000/workload/heavy-process';

// export function tenantA_Flow() { makeRequest('tenant-A'); sleep(1); }
// export function tenantB_Flow() { makeRequest('tenant-B'); sleep(0.5); }
// export function tenantC_Flow() { makeRequest('tenant-C'); sleep(0.1); } // Aggressive
// export function tenantD_Flow() { makeRequest('tenant-D'); sleep(1); }
// export function tenantE_Flow() { makeRequest('tenant-E'); sleep(5); } // Lazy

// function makeRequest(id) {
//   http.get(BASE_URL, { headers: { 'x-tenant-id': id } });
// }

import http from 'k6/http';
import { check, sleep } from 'k6';

export const options = {
  scenarios: {
    // ====================================================
    // THE INNOCENT VICTIMS (A, C, D, E)
    // They represent legitimate business traffic.
    // They must SURVIVE in ARA mode, but will DIE in Global mode.
    // ====================================================
    tenant_A: {
      executor: 'constant-vus',
      vus: 20, // Increased to ensure good data density
      duration: '5m',
      exec: 'tenantA_Flow',
    },
    tenant_C: {
      executor: 'constant-vus',
      vus: 20,
      duration: '5m',
      exec: 'tenantC_Flow',
    },
    tenant_D: {
      executor: 'ramping-vus', // A growing business
      startVUs: 0,
      stages: [
        { duration: '2m', target: 20 },
        { duration: '3m', target: 20 },
      ],
      exec: 'tenantD_Flow',
    },
    tenant_E: {
      executor: 'per-vu-iterations', // Occasional user
      vus: 10,
      iterations: 100,
      maxDuration: '5m',
      exec: 'tenantE_Flow',
    },

    // ====================================================
    // THE NUCLEAR ATTACKER (Tenant B)
    // Goal: Force CPU > 90% to trigger Global Panic.
    // ====================================================
    tenant_B: {
      executor: 'ramping-vus',
      startVUs: 0,
      stages: [
        { duration: '30s', target: 0 },    // Phase 1: Calm
        { duration: '1m',  target: 300 },  // Phase 2: MASSIVE SPIKE (The Kill Zone)
        { duration: '2m',  target: 300 },  // Phase 3: Sustain the Crush
        { duration: '1m',  target: 0 },    // Phase 4: Cooldown
      ],
      exec: 'tenantB_Flow',
    },
  },
  
  // Failure Thresholds (Evidence of degradation)
  thresholds: {
    http_req_duration: ['p(95)<2000'], 
    http_req_failed: ['rate<0.01'], 
  },
};

const BASE_URL = 'http://localhost:5000/workload/heavy-process';

// --- FLOW DEFINITIONS ---

export function tenantA_Flow() { 
    const res = http.get(BASE_URL, { headers: { 'x-tenant-id': 'tenant_A' } });
    check(res, { 'Status is 200': (r) => r.status === 200 });
    sleep(1); 
}

export function tenantB_Flow() { 
    // THE ATTACK: No sleep, maximum throughput
    http.get(BASE_URL, { headers: { 'x-tenant-id': 'tenant_B' } });
    sleep(0.01); 
}

export function tenantC_Flow() { 
    const res = http.get(BASE_URL, { headers: { 'x-tenant-id': 'tenant_C' } });
    check(res, { 'Status is 200': (r) => r.status === 200 });
    sleep(1); 
}

export function tenantD_Flow() { 
    const res = http.get(BASE_URL, { headers: { 'x-tenant-id': 'tenant_D' } });
    check(res, { 'Status is 200': (r) => r.status === 200 });
    sleep(1); 
}

export function tenantE_Flow() { 
    const res = http.get(BASE_URL, { headers: { 'x-tenant-id': 'tenant_E' } });
    check(res, { 'Status is 200': (r) => r.status === 200 });
    sleep(5); // Slow user
}