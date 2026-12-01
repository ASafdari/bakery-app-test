/** Mirrors Bakery.SharedKernel.Permissions; the token's `permissions` claim carries these. */
export const Permissions = {
	CounterRead: 'counter.read',
	CounterWrite: 'counter.write',
	AdminCatalog: 'admin.catalog',
	AdminSchedule: 'admin.schedule',
	AdminSettings: 'admin.settings',
	AdminOrders: 'admin.orders',
	AdminStaff: 'admin.staff'
} as const;
