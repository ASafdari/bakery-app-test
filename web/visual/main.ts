// Visual-test harness: renders one screen state with fixture data (no backend, no login).
// Not part of the app build; vite.visual.config.ts serves it for Playwright @visual tests.
import { mount } from 'svelte';
import '../src/app.css';
import Harness from './Harness.svelte';

const params = new URLSearchParams(location.search);
if (params.get('text') === '200') document.documentElement.style.fontSize = '200%';
const target = document.getElementById('app');
if (!target) throw new Error('#app missing');
mount(Harness, { target, props: { screen: params.get('screen') ?? '' } });
