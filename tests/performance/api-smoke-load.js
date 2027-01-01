import { check, sleep } from 'k6';
import http from 'k6/http';
import { textSummary } from 'https://jslib.k6.io/k6-summary/0.0.1/index.js';

const defaultBaseUrl = 'https://popelnuh-api-bdecc4adc4cbgscf.ukwest-01.azurewebsites.net';
const baseUrl = (__ENV.BASE_URL || defaultBaseUrl).replace(/\/+$/, '');
const endpointUrl = `${baseUrl}/api/datasets/`;

export const options = {
  stages: [
    { duration: '5s', target: 5 },
    { duration: '15s', target: 5 },
    { duration: '5s', target: 0 },
  ],
  thresholds: {
    http_req_duration: ['p(95)<500'],
    http_req_failed: ['rate<0.01'],
    checks: ['rate>0.99'],
  },
};

export default function () {
  const response = http.get(endpointUrl);

  check(response, {
    'status is 200': (res) => res.status === 200,
    'response body is valid JSON': (res) => {
      try {
        JSON.parse(res.body);
        return true;
      } catch {
        return false;
      }
    },
  });

  sleep(1);
}

export function handleSummary(data) {
  const metrics = data.metrics;
  const thresholdResults = [];

  for (const [metricName, metric] of Object.entries(metrics)) {
    for (const [threshold, result] of Object.entries(metric.thresholds || {})) {
      thresholdResults.push(
        `| \`${metricName}: ${threshold}\` | ${result.ok ? 'PASS' : 'FAIL'} |`,
      );
    }
  }

  const markdown = [
    '# k6 Performance Test Summary',
    '',
    '| Metric | Result |',
    '| --- | ---: |',
    `| Endpoint | ${endpointUrl} |`,
    `| p95 latency | ${metrics.http_req_duration.values['p(95)'].toFixed(2)} ms |`,
    `| Error rate | ${(metrics.http_req_failed.values.rate * 100).toFixed(2)}% |`,
    `| Requests | ${metrics.http_reqs.values.count} |`,
    '',
    '## Thresholds',
    '',
    '| Gate | Result |',
    '| --- | --- |',
    ...thresholdResults,
    '',
  ].join('\n');

  return {
    stdout: textSummary(data, { indent: ' ', enableColors: true }),
    'k6-summary.md': markdown,
  };
}
