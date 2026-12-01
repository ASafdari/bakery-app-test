import * as env from '$app/env/private';
import { parseConfig, type Config } from './config.ts';

let cached: Config | undefined;

/** The validated server configuration, read once on first use. */
export function config(): Config {
	cached ??= parseConfig({ ...env });
	return cached;
}
