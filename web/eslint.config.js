import svelte from 'eslint-plugin-svelte';
import ts from 'typescript-eslint';

export default ts.config(
	{
		ignores: [
			'build/',
			'.svelte-kit/',
			'node_modules/',
			'src/lib/api/schema.d.ts',
			'test-results/',
			'playwright-report/'
		]
	},
	...ts.configs.strict,
	...svelte.configs.recommended,
	{
		files: ['**/*.svelte', '**/*.svelte.ts'],
		languageOptions: { parserOptions: { parser: ts.parser, projectService: true, extraFileExtensions: ['.svelte'] } }
	},
	{
		rules: {
			'@typescript-eslint/no-explicit-any': 'error',
			'@typescript-eslint/no-non-null-assertion': 'error',
			'@typescript-eslint/no-unused-vars': ['error', { varsIgnorePattern: '^_', destructuredArrayIgnorePattern: '^_' }]
		}
	},
	{
		// Shared components also render in the visual harness (web/visual/), which runs outside SvelteKit
		// where $app/paths' resolve() doesn't exist. The app has no base path. Routes keep the rule.
		files: ['src/lib/components/**', 'visual/**'],
		rules: { 'svelte/no-navigation-without-resolve': 'off' }
	}
);
