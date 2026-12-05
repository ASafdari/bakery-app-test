import { redirect } from '@sveltejs/kit';
import type { PageServerLoad } from './$types';

// The admin area opens on its first section. Each section checks its own permission.
export const load: PageServerLoad = () => redirect(303, '/admin/bread');
