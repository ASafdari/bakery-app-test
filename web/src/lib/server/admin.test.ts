import { describe, expect, it } from 'vitest';
import { bakeryFrom } from './admin.ts';

const settings = {
	bakeryName: 'Mill Lane Bakery',
	address: '',
	phone: '',
	timeZone: 'Europe/Amsterdam',
	dateFormat: 'day-month-year-dash',
	timeFormat: '12h',
	priceFormat: 'comma-euro',
	privacyNotice: ''
};

describe('bakeryFrom', () => {
	it('takes the name and formats from the public settings', () => {
		expect(bakeryFrom(settings)).toEqual({
			name: 'Mill Lane Bakery',
			dateFormat: 'day-month-year-dash',
			timeFormat: '12h',
			priceFormat: 'comma-euro'
		});
	});

	it('falls back to the default format for a key it does not know', () => {
		expect(bakeryFrom({ ...settings, dateFormat: 'newer', timeFormat: '', priceFormat: 'x' })).toMatchObject({
			dateFormat: 'weekday-day-month',
			timeFormat: '24h',
			priceFormat: 'euro-dot'
		});
	});
});
