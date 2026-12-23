// The stack under test, shared by playwright.config.ts and the specs.

// HTTPS because WebKit does not keep a Secure __Host- cookie over http://localhost.
export const apiUrl = 'https://localhost:5199';
export const webUrl = 'https://localhost:4173';

// Test values only: traces and reports from these runs are public.
export const memberPassword = 'e2e-member-test-password';
export const adminPassword = 'e2e-admin-test-password';
