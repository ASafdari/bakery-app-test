import { svelte } from '@sveltejs/vite-plugin-svelte';
import tailwindcss from '@tailwindcss/vite';
import { defineConfig } from 'vite';

// Serves the visual-test harness (web/visual/) only. The app itself builds with vite.config.ts.
export default defineConfig({
	root: 'visual',
	publicDir: '../static',
	plugins: [tailwindcss(), svelte()],
	server: { port: 4173, strictPort: true, host: '127.0.0.1' }
});
