import pg from 'pg';
import { config } from './runtime-config.ts';

let pool: InstanceType<typeof pg.Pool> | undefined;

/** The BFF's own connection pool; it only touches the `web_sessions` schema. */
export function db(): InstanceType<typeof pg.Pool> {
	pool ??= new pg.Pool({ connectionString: config().databaseUrl, max: 5 });
	return pool;
}
