import { useCallback, useEffect, useState } from 'react';
import { apiFetch, isApiUnavailableError } from '../lib/apiClient';

const SESSION_KEY = 'scheduler.session';
const INITIAL_RESTORE_DELAY_MS = import.meta.env.DEV ? 1200 : 0;

function readStoredSession() {
    const raw = localStorage.getItem(SESSION_KEY);
    if (!raw) {
        return null;
    }

    try {
        return JSON.parse(raw);
    } catch {
        localStorage.removeItem(SESSION_KEY);
        return null;
    }
}

export function useSessionState({ onStatus, onError }) {
    const [session, setSession] = useState(readStoredSession);
    const [user, setUser] = useState(null);
    const [isHydrating, setIsHydrating] = useState(false);
    const [isAuthenticating, setIsAuthenticating] = useState(false);
    const [canRetrySessionRestore, setCanRetrySessionRestore] = useState(false);

    const clearStoredSession = useCallback(() => {
        localStorage.removeItem(SESSION_KEY);
        setSession(null);
        setUser(null);
    }, []);

    const hydrateSession = useCallback(async (activeSession, { defer = false } = {}) => {
        setIsHydrating(true);
        setCanRetrySessionRestore(false);

        try {
            if (defer && INITIAL_RESTORE_DELAY_MS > 0) {
                await new Promise((resolve) => window.setTimeout(resolve, INITIAL_RESTORE_DELAY_MS));
            }

            const me = await apiFetch('/api/auth/me', { method: 'GET' }, activeSession);
            setUser(me);
        } catch (error) {
            if (isApiUnavailableError(error)) {
                setUser(null);
                setCanRetrySessionRestore(true);
                onError?.(error);
                return;
            }

            clearStoredSession();
            onError?.(error);
        } finally {
            setIsHydrating(false);
        }
    }, [clearStoredSession, onError]);

    useEffect(() => {
        if (!session) {
            setUser(null);
            setCanRetrySessionRestore(false);
            return;
        }

        if (user) {
            return;
        }

        hydrateSession(session, { defer: true });
    }, [hydrateSession, session, user]);

    const login = useCallback(async (credentials) => {
        setIsAuthenticating(true);

        try {
            const result = await apiFetch('/api/auth/login', {
                method: 'POST',
                body: JSON.stringify(credentials)
            });

            const nextSession = {
                userId: result.user.userId,
                businessId: result.user.businessId,
                email: result.user.email
            };

            localStorage.setItem(SESSION_KEY, JSON.stringify(nextSession));
            setSession(nextSession);
            setUser(result.user);
            setCanRetrySessionRestore(false);
            onStatus?.('Welcome back.');
        } catch (error) {
            if (isApiUnavailableError(error)) {
                onError?.(error);
            } else {
                throw error;
            }
        } finally {
            setIsAuthenticating(false);
        }
    }, [onError, onStatus]);

    const register = useCallback(async (registration) => {
        setIsAuthenticating(true);

        try {
            const result = await apiFetch('/api/auth/register', {
                method: 'POST',
                body: JSON.stringify(registration)
            });

            const nextSession = {
                userId: result.user.userId,
                businessId: result.user.businessId,
                email: result.user.email
            };

            localStorage.setItem(SESSION_KEY, JSON.stringify(nextSession));
            setSession(nextSession);
            setUser(result.user);
            setCanRetrySessionRestore(false);
            onStatus?.('Account created.');
        } catch (error) {
            if (isApiUnavailableError(error)) {
                onError?.(error);
            } else {
                throw error;
            }
        } finally {
            setIsAuthenticating(false);
        }
    }, [onError, onStatus]);

    const retrySessionRestore = useCallback(async () => {
        if (!session) {
            return;
        }

        await hydrateSession(session);
    }, [hydrateSession, session]);

    const logout = useCallback(() => {
        clearStoredSession();
        setCanRetrySessionRestore(false);
        onStatus?.('Session cleared.');
    }, [clearStoredSession, onStatus]);

    return {
        session,
        user,
        isHydrating,
        isAuthenticating,
        canRetrySessionRestore,
        login,
        register,
        retrySessionRestore,
        logout
    };
}
