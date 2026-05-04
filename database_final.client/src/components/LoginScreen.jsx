import { useState } from 'react';
import FeedbackBanner from './FeedbackBanner';

function LoginScreen({
    onLogin,
    onRegister,
    onRetrySession,
    feedback,
    onClearFeedback,
    isBusy,
    isRestoringSession,
    canRetrySessionRestore
}) {
    const [mode, setMode] = useState('login');
    const [loginFormState, setLoginFormState] = useState({ email: '', password: '' });
    const [registrationFormState, setRegistrationFormState] = useState({
        firstName: '',
        lastName: '',
        email: '',
        password: '',
        confirmPassword: ''
    });
    const [localError, setLocalError] = useState('');

    async function handleLoginSubmit(event) {
        event.preventDefault();
        setLocalError('');
        try {
            await onLogin(loginFormState);
        } catch (error) {
            setLocalError(error instanceof Error ? error.message : 'Login failed. Please try again.');
        }
        setLoginFormState((current) => ({
            email: current.email,
            password: ''
        }));
    }

    async function handleRegisterSubmit(event) {
        event.preventDefault();
        setLocalError('');

        if (registrationFormState.password !== registrationFormState.confirmPassword) {
            setLocalError('Passwords must match before creating the account.');
            return;
        }

        try {
            await onRegister({
                firstName: registrationFormState.firstName,
                lastName: registrationFormState.lastName,
                email: registrationFormState.email,
                password: registrationFormState.password
            });
        } catch (error) {
            setLocalError(error instanceof Error ? error.message : 'Registration failed. Please try again.');
        }

        setRegistrationFormState((current) => ({
            ...current,
            password: '',
            confirmPassword: ''
        }));
    }

    function updateLoginField(field, value) {
        onClearFeedback?.();
        setLocalError('');
        setLoginFormState((current) => ({
            ...current,
            [field]: value
        }));
    }

    function updateRegistrationField(field, value) {
        onClearFeedback?.();
        setLocalError('');
        setRegistrationFormState((current) => ({
            ...current,
            [field]: value
        }));
    }

    function switchMode(nextMode) {
        onClearFeedback?.();
        setLocalError('');
        setMode(nextMode);
    }

    return (
        <main className="login-shell">
            <section className="login-hero">
                <p className="eyebrow">Shift Planning Center</p>
                <h1>Workforce Scheduler</h1>
                <p className="login-copy">
                    Build weekly shift coverage, resolve overlaps quickly, and keep time-off approvals close to the live schedule.
                </p>
            </section>

            <section className="panel-card login-card">
                <div className="login-card-header">
                    <div className="login-switcher">
                        <button
                            type="button"
                            className={`login-switch-button ${mode === 'login' ? 'login-switch-button-active' : ''}`}
                            onClick={() => switchMode('login')}
                        >
                            Sign In
                        </button>
                        <button
                            type="button"
                            className={`login-switch-button ${mode === 'register' ? 'login-switch-button-active' : ''}`}
                            onClick={() => switchMode('register')}
                        >
                            Create Account
                        </button>
                    </div>
                    <h2>{mode === 'login' ? 'Sign in' : 'Create account'}</h2>
                    <p>
                        {isRestoringSession
                            ? 'Restoring your saved session...'
                            : mode === 'login'
                                ? 'Use your business account to open the scheduler dashboard.'
                                : 'Create a new account to sign in to the scheduler.'}
                    </p>
                </div>

                <FeedbackBanner feedback={feedback} onDismiss={onClearFeedback} />
                {localError && <p className="login-inline-error">{localError}</p>}

                {mode === 'login' && (
                    <form className="form-grid" onSubmit={handleLoginSubmit}>
                        <label>
                            Email
                            <input
                                autoComplete="username"
                                type="email"
                                value={loginFormState.email}
                                onChange={(event) => updateLoginField('email', event.target.value)}
                                required
                            />
                        </label>

                        <label>
                            Password
                            <input
                                autoComplete="current-password"
                                type="password"
                                value={loginFormState.password}
                                onChange={(event) => updateLoginField('password', event.target.value)}
                                required
                            />
                        </label>

                        <button type="submit" disabled={isBusy}>
                            {isRestoringSession ? 'Loading...' : isBusy ? 'Working...' : 'Login'}
                        </button>
                    </form>
                )}

                {mode === 'register' && (
                    <form className="form-grid" onSubmit={handleRegisterSubmit}>
                        <div className="inline-fields">
                            <label>
                                First Name
                                <input
                                    autoComplete="given-name"
                                    type="text"
                                    value={registrationFormState.firstName}
                                    onChange={(event) => updateRegistrationField('firstName', event.target.value)}
                                    required
                                />
                            </label>

                            <label>
                                Last Name
                                <input
                                    autoComplete="family-name"
                                    type="text"
                                    value={registrationFormState.lastName}
                                    onChange={(event) => updateRegistrationField('lastName', event.target.value)}
                                    required
                                />
                            </label>
                        </div>

                        <label>
                            Email
                            <input
                                autoComplete="email"
                                type="email"
                                value={registrationFormState.email}
                                onChange={(event) => updateRegistrationField('email', event.target.value)}
                                required
                            />
                        </label>

                        <label>
                            Password
                            <input
                                autoComplete="new-password"
                                type="password"
                                minLength="8"
                                value={registrationFormState.password}
                                onChange={(event) => updateRegistrationField('password', event.target.value)}
                                required
                            />
                        </label>

                        <label>
                            Confirm Password
                            <input
                                autoComplete="new-password"
                                type="password"
                                minLength="8"
                                value={registrationFormState.confirmPassword}
                                onChange={(event) => updateRegistrationField('confirmPassword', event.target.value)}
                                required
                            />
                        </label>

                        <p className="muted">
                            New accounts are created in the default development business configured on the server.
                        </p>

                        <button type="submit" disabled={isBusy}>
                            {isBusy ? 'Working...' : 'Create Account'}
                        </button>
                    </form>
                )}

                {canRetrySessionRestore && (
                    <button type="button" className="secondary-button login-retry-button" onClick={onRetrySession}>
                        Retry Saved Session
                    </button>
                )}
            </section>
        </main>
    );
}

export default LoginScreen;
