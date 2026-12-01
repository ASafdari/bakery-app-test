// Minimal types for the parts of `pg` this app uses (avoids adding @types/pg as a dependency).
declare module 'pg' {
	export interface QueryResult<R> {
		rows: R[];
		rowCount: number | null;
	}
	export class Pool {
		constructor(config: { connectionString: string; max?: number });
		query<R = Record<string, unknown>>(text: string, values?: unknown[]): Promise<QueryResult<R>>;
		end(): Promise<void>;
	}
	const pg: { Pool: typeof Pool };
	export default pg;
}
