import { ROUTES } from "../routes";
import {
  localizeCode,
  localizeMessage,
  MSG_FORBIDDEN,
  MSG_GENERIC,
  MSG_NETWORK,
  MSG_RATE_LIMIT,
  MSG_SERVER,
  MSG_UNAUTHORIZED,
} from "./messages";

const API_BASE = (
  process.env.NEXT_PUBLIC_API_BASE_URL ?? ""
).replace(/\/+$/, "");

export const TOKEN_KEY = "sejily_token";

export function getToken(): string | null {
  if (typeof window === "undefined") return null;
  try {
    return sessionStorage.getItem(TOKEN_KEY);
  } catch {
    return null;
  }
}

export function clearToken() {
  try {
    if (typeof window !== "undefined") {
      window.sessionStorage.removeItem(TOKEN_KEY);
      window.localStorage.removeItem(TOKEN_KEY);
    }
  } catch {

  }
}

const isPublicPath = (url: string) => /\/api\/auth\//i.test(url);

export class ApiError extends Error {
  readonly status: number;
  readonly body: unknown;
  readonly messages: string[];
  readonly raw: string[];

  constructor(status: number, body: unknown, messages: string[], raw: string[]) {
    super(messages[0] ?? MSG_GENERIC);
    this.name = "ApiError";
    this.status = status;
    this.body = body;
    this.messages = messages;
    this.raw = raw;
  }
}

async function readBody(res: Response): Promise<unknown> {
  const text = await res.text();
  if (!text) return null;
  try {
    return JSON.parse(text);
  } catch {
    return text;
  }
}

function extract(body: unknown): { messages: string[]; raw: string[] } {
  const messages: string[] = [];
  const raw: string[] = [];
  const push = (m: unknown, code?: unknown) => {
    if (typeof m !== "string" || !m.trim()) return;
    raw.push(m);
    if (typeof code === "string") raw.push(code);
    messages.push((typeof code === "string" && localizeCode(code)) || localizeMessage(m));
  };

  if (typeof body === "string") {
    if (!/^\s*</.test(body)) push(body);
  } else if (Array.isArray(body)) {
    for (const item of body) {
      if (typeof item === "string") push(item);
      else if (item && typeof item === "object") {
        const o = item as { code?: unknown; description?: unknown };
        push(o.description, o.code);
      }
    }
  } else if (body && typeof body === "object") {
    const o = body as { message?: unknown; errors?: unknown; title?: unknown; detail?: unknown };
    const hasErrors = o.errors && (Array.isArray(o.errors) || typeof o.errors === "object");
    if (hasErrors) {
      const list = Array.isArray(o.errors) ? o.errors : Object.values(o.errors as object).flat();
      for (const e of list) push(e);
    }
    if (!messages.length) push(o.message);
    if (!messages.length) push(o.detail);
    if (!messages.length) push(o.title);
  }
  return { messages, raw };
}

function fallbackFor(status: number): string {
  if (status === 0) return MSG_NETWORK;
  if (status === 401) return MSG_UNAUTHORIZED;
  if (status === 403) return MSG_FORBIDDEN;
  if (status === 429) return MSG_RATE_LIMIT;
  if (status >= 500) return MSG_SERVER;
  return MSG_GENERIC;
}

async function toError(res: Response): Promise<ApiError> {
  const body = await readBody(res);
  const { messages, raw } = extract(body);
  const list = res.status >= 500 || !messages.length ? [fallbackFor(res.status)] : messages;
  return new ApiError(res.status, body, list, raw);
}

function onUnauthorized() {
  clearToken();
  if (typeof window !== "undefined") {
    const base = process.env.NEXT_PUBLIC_BASE_PATH ?? "";
    const loginPath = `${base}${ROUTES.login}`.replace(/\/+$/, "") || "/";
    if (window.location.pathname.replace(/\/+$/, "") !== loginPath) {
      window.location.assign(`${base}${ROUTES.login}`);
    }
  }
}

export interface RequestOptions {
  method?: "GET" | "POST" | "PUT" | "PATCH" | "DELETE";
  body?: unknown;
  signal?: AbortSignal;
}

export async function request<T>(url: string, { method = "GET", body, signal }: RequestOptions = {}): Promise<T> {
  const token = isPublicPath(url) ? null : getToken();
  const headers: Record<string, string> = {
    "ngrok-skip-browser-warning": "true",
  };
  const isFormData = typeof FormData !== "undefined" && body instanceof FormData;
  if (body !== undefined && !isFormData) headers["Content-Type"] = "application/json";
  if (token) headers.Authorization = `Bearer ${token}`;

  const requestBody: BodyInit | undefined = body === undefined
    ? undefined
    : isFormData
      ? body as FormData
      : JSON.stringify(body);

  let res: Response;
  try {
    res = await fetch(url, {
      method,
      signal,
      headers: Object.keys(headers).length ? headers : undefined,
      body: requestBody,
      cache: "no-store",
    });
  } catch (e) {
    if (e instanceof DOMException && e.name === "AbortError") throw e;
    throw new ApiError(0, null, [MSG_NETWORK], []);
  }
  if (!res.ok) {
    if (res.status === 401 && token) onUnauthorized();
    throw await toError(res);
  }
  return (await readBody(res)) as T;
}

export function apiFetch<T>(
  path: string,
  options?: RequestOptions
): Promise<T> {
  return request<T>(
    `${API_BASE}${path.startsWith("/") ? path : `/${path}`}`,
    options
  );
}

/**
 * GET a binary file (e.g. a PDF) with the Bearer token.
 * A plain <a href> / window.open can't send the Authorization header, so protected files go through here.
 */
export async function apiFetchBlob(path: string, { signal }: { signal?: AbortSignal } = {}): Promise<Blob> {
  const token = getToken();
  const headers: Record<string, string> = { "ngrok-skip-browser-warning": "true" };
  if (token) headers.Authorization = `Bearer ${token}`;

  let res: Response;
  try {
    res = await fetch(`${API_BASE}${path.startsWith("/") ? path : `/${path}`}`, {
      signal,
      headers,
      cache: "no-store",
    });
  } catch (e) {
    if (e instanceof DOMException && e.name === "AbortError") throw e;
    throw new ApiError(0, null, [MSG_NETWORK], []);
  }
  if (!res.ok) {
    if (res.status === 401 && token) onUnauthorized();
    throw await toError(res);
  }
  return res.blob();
}
