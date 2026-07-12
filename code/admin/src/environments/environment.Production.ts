// Production build swaps this in for environment.ts (see angular.json → build →
// configurations.production.fileReplacements).
export const environment = {
  production: true,
  // TODO: replace with the real production API base URL once the domain is decided.
  // Placeholder mirrors render.yaml. Must be set before a real production build.
  apiBaseUrl: 'https://pinturas-api.onrender.com/api',
};
