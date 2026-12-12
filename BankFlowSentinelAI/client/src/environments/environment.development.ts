import type { DemoLogin } from '../app/core/models/auth.models';

export const environment = {
  apiUrl: '/api',
  // Match the people created by DemoDataSeeder and Database:DemoPassword in the API.
  demoLogins: [
    { label: 'Customer', email: 'amelia@bankflow.example', password: 'bankflow-demo-1' },
    { label: 'Fraud analyst', email: 'analyst@bankflow.example', password: 'bankflow-demo-1' },
  ] as DemoLogin[],
};
