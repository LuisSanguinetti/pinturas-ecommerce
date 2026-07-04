# Core

App-wide logic with no UI: services, guards, interceptors. Provided once at
the root — never imported by Shared or Features for their own re-export.

Examples that belong here: an `AuthService`/session-token interceptor talking
to the backend's GUID token auth, route guards, a global error interceptor.
