// Neutral import target — all code imports `environment` from here. Angular's
// build swaps this file per configuration via `fileReplacements` in angular.json
// (development → environment.Development.ts, production → environment.Production.ts).
// The values below are the development defaults / fallback.
export const environment = {
  production: false,
  // Base URL of the .NET backend API. Override per environment.
  apiBaseUrl: 'http://localhost:5301/api',
};
