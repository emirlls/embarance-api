// Baseline load test: reviewers browsing claims and the review queue while documents keep arriving.
// It creates its own tenant and prints the tenant's pilot report at the end, so the processing times under load are
// measured by the system itself. No pass targets are set (spec §17): it records a baseline.
//
// Run with the k6 image (from the repository root):
//   docker run --rm -v "$PWD:/work" -e API=http://host.docker.internal:5090 -e ADMIN_PASSWORD=... \
//     grafana/k6 run /work/load/k6/pilot-load.js
// (on Linux add --add-host=host.docker.internal:host-gateway)
// Options: DURATION (default 5m), READERS (requests per second of browsing, default 5), UPLOADS_PER_MINUTE
// (default 12, below the per-address upload limit; raise RequestLimits__UploadPermitsPerMinute to go higher).
import http from 'k6/http';
import { check, fail, sleep } from 'k6';
import { Trend } from 'k6/metrics';

const API = __ENV.API || 'http://127.0.0.1:5090';
const DURATION = __ENV.DURATION || '5m';
const READERS = Number(__ENV.READERS || 5);
const UPLOADS_PER_MINUTE = Number(__ENV.UPLOADS_PER_MINUTE || 12);
const report = open('../../scripts/pilot/samples/accident-report.pdf', 'b');

const uploadDuration = new Trend('embarance_upload_duration', true);

export const options = {
  scenarios: {
    browse: {
      executor: 'constant-arrival-rate', exec: 'browse', rate: READERS, timeUnit: '1s', duration: DURATION,
      preAllocatedVUs: 10, maxVUs: 50,
    },
    upload: {
      executor: 'constant-arrival-rate', exec: 'upload', rate: UPLOADS_PER_MINUTE, timeUnit: '1m', duration: DURATION,
      preAllocatedVUs: 2, maxVUs: 10,
    },
  },
  // Not targets: a run with errors is not a baseline worth keeping.
  thresholds: { http_req_failed: ['rate<0.01'] },
  setupTimeout: '2m',
  teardownTimeout: '30m',
};

function token(username, password, tenant) {
  const headers = tenant ? { __tenant: tenant } : {};
  const res = http.post(`${API}/connect/token`, {
    grant_type: 'password', client_id: 'Embarance_Web', scope: 'Embarance', username, password,
  }, { headers });
  if (res.status !== 200) {
    fail(`sign-in as ${username} answered ${res.status} (a 429 means this address used its sign-in budget: wait a minute)`);
  }
  return res.json('access_token');
}

export function setup() {
  const hostToken = token('admin', __ENV.ADMIN_PASSWORD);
  const password = `Ld1!${Math.random().toString(36).slice(2)}${Date.now()}`;
  const name = `load-${Date.now()}`;
  const tenant = http.post(`${API}/api/multi-tenancy/tenants`,
    JSON.stringify({ name, adminEmailAddress: `admin@${name}.test`, adminPassword: password }),
    { headers: { Authorization: `Bearer ${hostToken}`, 'Content-Type': 'application/json' } }).json('id');
  if (!tenant) {
    fail('the load tenant could not be created');
  }
  const auth = { Authorization: `Bearer ${token('admin', password, tenant)}`, __tenant: tenant };

  const claims = [];
  for (let i = 0; i < 20; i++) {
    const res = http.post(`${API}/api/app/claims`, JSON.stringify({ policyNumber: `LD-${i}`, plateNumber: '34 ABC 123' }),
      { headers: { ...auth, 'Content-Type': 'application/json' } });
    claims.push(res.json('id'));
  }
  return { auth, claims, startedAt: new Date().toISOString() };
}

export function browse(data) {
  const claim = data.claims[Math.floor(Math.random() * data.claims.length)];
  const params = { headers: data.auth };
  const responses = http.batch([
    ['GET', `${API}/api/app/claims?maxResultCount=20`, null, { ...params, tags: { name: 'claims list' } }],
    ['GET', `${API}/api/app/claims/${claim}`, null, { ...params, tags: { name: 'claim detail' } }],
    ['GET', `${API}/api/app/claims/${claim}/documents`, null, { ...params, tags: { name: 'claim documents' } }],
    ['GET', `${API}/api/app/review-queue?maxResultCount=20`, null, { ...params, tags: { name: 'review queue' } }],
  ]);
  responses.forEach((r) => check(r, { 'read ok': (x) => x.status === 200 }));
}

export function upload(data) {
  const claim = data.claims[Math.floor(Math.random() * data.claims.length)];
  const res = http.post(`${API}/api/app/claims/${claim}/documents`,
    { file: http.file(report, `report-${__VU}-${__ITER}.pdf`, 'application/pdf') },
    { headers: data.auth, tags: { name: 'upload' } });
  check(res, { 'uploaded': (r) => r.status === 200 });
  uploadDuration.add(res.timings.duration);
}

// Waits for the queue to drain, then prints what the system measured about processing under this load.
export function teardown(data) {
  for (let i = 0; i < 360; i++) {
    const pending = data.claims.some((claim) => {
      const docs = http.get(`${API}/api/app/claims/${claim}/documents`, { headers: data.auth }).json('items') || [];
      return docs.some((d) => d.status <= 2);
    });
    if (!pending) break;
    sleep(5);
  }
  const to = new Date(Date.now() + 86400000).toISOString();
  const res = http.get(`${API}/api/app/reports/pilot-metrics?from=${data.startedAt}&to=${to}`, { headers: data.auth });
  console.log(`pilot report under load: ${res.body}`);
}
