import type { components } from '#lib/api/schema.js';
import {
	dateFormats,
	priceFormats,
	timeFormats,
	type DateFormat,
	type PriceFormat,
	type TimeFormat
} from '#lib/format.ts';

export type Bakery = { name: string; dateFormat: DateFormat; timeFormat: TimeFormat; priceFormat: PriceFormat };

const oneOf = <K extends string>(list: readonly { key: K }[], value: string): K =>
	// The first entry is the default (design: Slice 2 rules); every format list has one.
	list.find((f) => f.key === value)?.key ?? (list[0] as { key: K }).key;

/** The bakery name and formats every admin page uses (AC-026). An unknown key falls back to the default format. */
export function bakeryFrom(settings: components['schemas']['PublicSettingsDto']): Bakery {
	return {
		name: settings.bakeryName,
		dateFormat: oneOf(dateFormats, settings.dateFormat),
		timeFormat: oneOf(timeFormats, settings.timeFormat),
		priceFormat: oneOf(priceFormats, settings.priceFormat)
	};
}
