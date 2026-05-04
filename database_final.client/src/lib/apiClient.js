const DEFAULT_DEV_API_BASE_URL = 'https://localhost:7032';

export class ApiError extends Error {
    constructor(message, { status, code, details, cause } = {}) {
        super(message, cause ? { cause } : undefined);
        this.name = 'ApiError';
        this.status = status ?? 500;
        this.code = code ?? 'API_ERROR';
        this.details = details ?? null;
    }
}

export class ApiUnavailableError extends Error {
    constructor(message, cause) {
        super(message, cause ? { cause } : undefined);
        this.name = 'ApiUnavailableError';
        this.code = 'API_UNAVAILABLE';
    }
}

function resolveApiUrl(path) {
    if (!import.meta.env.DEV || !path.startsWith('/')) {
        return path;
    }

    const configuredBaseUrl = import.meta.env.VITE_API_BASE_URL || DEFAULT_DEV_API_BASE_URL;
    return new URL(path, `${configuredBaseUrl}/`).toString();
}

export async function apiFetch(path, options = {}, session) {
    const headers = {
        'Content-Type': 'application/json',
        ...(options.headers ?? {})
    };

    if (session) {
        headers['X-User-Id'] = String(session.userId);
        headers['X-Business-Id'] = String(session.businessId);
        headers['X-User-Email'] = session.email;
    }

    let response;

    try {
        response = await fetch(resolveApiUrl(path), {
            ...options,
            headers
        });
    } catch (error) {
        throw new ApiUnavailableError('Unable to reach the API. Start Database_Final.Server and try again.', error);
    }

    if (!response.ok) {
        let message = `Request failed with status ${response.status}`;
        let code = 'API_ERROR';
        let details = null;

        try {
            const payload = await response.json();
            message = payload?.error?.message ?? message;
            code = payload?.error?.code ?? code;
            details = payload?.error?.details ?? details;
        } catch {
            // Ignore parse failures and keep fallback message.
        }

        throw new ApiError(message, {
            status: response.status,
            code,
            details
        });
    }

    if (response.status === 204) {
        return null;
    }

    return response.json();
}

export function isApiUnavailableError(error) {
    return error instanceof ApiUnavailableError || error?.code === 'API_UNAVAILABLE';
}

export function matchesApiErrorCode(error, ...codes) {
    if (!error?.code || codes.length === 0) {
        return false;
    }

    return codes.includes(error.code);
}

export function normalizeErrorMessage(error) {
    if (!error) {
        return '';
    }

    return error instanceof Error ? error.message : String(error);
}
