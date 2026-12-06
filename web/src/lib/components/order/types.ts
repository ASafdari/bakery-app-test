import type { components } from '#lib/api/schema.js';
import type { Bakery } from '#lib/server/admin.ts';

/** What customer pages know about the bakery: the admin formats plus the public contact details. */
export type CustomerBakery = Bakery & { address: string; phone: string; timeZone: string; privacyNotice: string };
export type Product = components['schemas']['ProductDto'];
export type PublicSchedule = components['schemas']['PublicScheduleDto'];
export type Confirmation = components['schemas']['ConfirmationDto'];
