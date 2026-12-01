import { defineConfig } from '@playwright/test';

// End-to-end tests run against the full Compose stack (deploy/compose.yaml) at E2E_BASE_URL.
export default defineConfig({
	testDir: 'e2e',
	use: {
		baseURL:
			(globalThis as { process?: { env: Record<string, string | undefined> } }).process?.env.E2E_BASE_URL ??
			'https://localhost',
		ignoreHTTPSErrors: true
	},
	projects: [{ name: 'chromium', use: { browserName: 'chromium' } }]
});
