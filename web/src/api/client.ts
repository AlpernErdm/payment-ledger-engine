import type { ProblemDetails } from './types';

type QueryValue = string | number | boolean | null | undefined;

export interface RequestOptions {
  method?: 'GET' | 'POST' | 'PUT';
  body?: unknown;
  query?: Record<string, QueryValue>;
  headers?: Record<string, string>;
  signal?: AbortSignal;
}

export class ApiError extends Error {
  readonly status: number;
  readonly problem: ProblemDetails;

  constructor(status: number, problem: ProblemDetails) {
    super(problem.detail ?? problem.title ?? `İstek başarısız oldu (${status})`);
    this.name = 'ApiError';
    this.status = status;
    this.problem = problem;
  }

  get code(): string | undefined {
    return this.problem.code;
  }

  fieldErrors(): Record<string, string> {
    return Object.fromEntries(
      Object.entries(this.problem.errors ?? {}).map(([field, messages]) => [field, messages[0] ?? '']),
    );
  }
}

interface ClientHooks {
  getToken: () => string | null;
  onUnauthorized: () => void;
}

let hooks: ClientHooks = { getToken: () => null, onUnauthorized: () => undefined };

export function configureApiClient(next: ClientHooks): void {
  hooks = next;
}

function buildUrl(path: string, query?: Record<string, QueryValue>): string {
  const params = new URLSearchParams();
  for (const [key, value] of Object.entries(query ?? {})) {
    if (value !== undefined && value !== null && value !== '') {
      params.set(key, String(value));
    }
  }

  const search = params.toString();
  return search ? `${path}?${search}` : path;
}

async function readBody(response: Response): Promise<unknown> {
  if (response.status === 204) {
    return undefined;
  }

  const contentType = response.headers.get('Content-Type') ?? '';
  return contentType.includes('json') ? response.json() : response.text();
}

function isProblem(value: unknown): value is ProblemDetails {
  return typeof value === 'object' && value !== null && ('title' in value || 'code' in value);
}

export async function send<T>(path: string, options: RequestOptions = {}): Promise<{ data: T; headers: Headers }> {
  const token = hooks.getToken();
  const headers = new Headers(options.headers);
  headers.set('Accept', 'application/json');

  if (token) {
    headers.set('Authorization', `Bearer ${token}`);
  }

  if (options.body !== undefined) {
    headers.set('Content-Type', 'application/json');
  }

  let response: Response;
  try {
    response = await fetch(buildUrl(path, options.query), {
      method: options.method ?? 'GET',
      headers,
      body: options.body === undefined ? undefined : JSON.stringify(options.body),
      signal: options.signal,
    });
  } catch (error) {
    if (error instanceof DOMException && error.name === 'AbortError') {
      throw error;
    }

    throw new ApiError(0, { title: 'Sunucuya ulaşılamadı', code: 'NETWORK_ERROR' });
  }

  const payload = await readBody(response);

  if (!response.ok) {
    if (response.status === 401 && token) {
      hooks.onUnauthorized();
    }

    throw new ApiError(
      response.status,
      isProblem(payload) ? payload : { status: response.status, title: response.statusText },
    );
  }

  return { data: payload as T, headers: response.headers };
}

export async function request<T>(path: string, options?: RequestOptions): Promise<T> {
  const { data } = await send<T>(path, options);
  return data;
}
