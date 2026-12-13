import { connect, type ClientOptions } from './connection.ts';
import { groups } from './generated/groups.ts';

export const createClient = (options: ClientOptions) => groups(connect(options));

export type VisibeamClient = ReturnType<typeof createClient>;
export type { ClientOptions } from './connection.ts';
export type * from './generated/models.ts';
export type * from './generated/queries.ts';
export { createCollector, type BatchResult, type CollectorOptions, type CollectResult, type ServerEvent } from './collector.ts';
export { VisibeamError } from './errors.ts';
export { readAll, type Page } from './pages.ts';
