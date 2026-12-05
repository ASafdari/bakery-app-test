import { defineConfig } from '@playwright/test';

const env = (globalThis as { process?: { env: Record<string, string | undefined> } }).process?.env ?? {};

export default defineConfig({
	projects: [
		// End-to-end tests run against the full Compose stack (deploy/compose.yaml) at E2E_BASE_URL.
		{
			name: 'e2e',
			testDir: 'e2e',
			use: { browserName: 'chromium', baseURL: env.E2E_BASE_URL ?? 'https://localhost', ignoreHTTPSErrors: true }
		},
		// @visual tests screenshot the component harness; baselines are rendered only in tests/visual/run.sh.
		{ name: 'visual', testDir: 'visual', use: { browserName: 'chromium', baseURL: 'http://127.0.0.1:4173' } }
	],
	// The harness server is only for the visual project; e2e runs (E2E_BASE_URL set) don't start it.
	webServer: env.E2E_BASE_URL
		? undefined
		: { command: 'bun run visual', url: 'http://127.0.0.1:4173', reuseExistingServer: true }
});
