import { useCallback, useState } from 'react';
import AppHeader from './components/AppHeader';
import FeedbackBanner from './components/FeedbackBanner';
import LoginScreen from './components/LoginScreen';
import PendingApprovalsSection from './components/PendingApprovalsSection';
import ReportsSection from './components/ReportsSection';
import ScheduleDashboard from './components/ScheduleDashboard';
import TimeOffSection from './components/TimeOffSection';
import { useSchedulerData } from './hooks/useSchedulerData';
import { useSessionState } from './hooks/useSessionState';
import { normalizeErrorMessage } from './lib/apiClient';
import './styles/app.css';
import './styles/calendar.css';

function App() {
    const [feedback, setFeedback] = useState({ status: '', error: '' });

    const handleStatus = useCallback((message) => {
        if (!message) {
            return;
        }

        setFeedback({ status: message, error: '' });
    }, []);

    const handleError = useCallback((error) => {
        const message = normalizeErrorMessage(error);
        if (!message) {
            return;
        }

        setFeedback({ status: '', error: message });
    }, []);

    const clearFeedback = useCallback(() => {
        setFeedback({ status: '', error: '' });
    }, []);

    const {
        session,
        user,
        isHydrating,
        isAuthenticating,
        canRetrySessionRestore,
        login,
        register,
        retrySessionRestore,
        logout
    } = useSessionState({
        onStatus: handleStatus,
        onError: handleError
    });

    const scheduler = useSchedulerData({
        session,
        user,
        onStatus: handleStatus,
        onError: handleError,
        onResetFeedback: clearFeedback
    });

    if (!session || !user) {
        return (
            <LoginScreen
                feedback={feedback}
                isBusy={isHydrating || isAuthenticating}
                canRetrySessionRestore={canRetrySessionRestore}
                isRestoringSession={Boolean(session) && isHydrating}
                onClearFeedback={clearFeedback}
                onLogin={login}
                onRegister={register}
                onRetrySession={retrySessionRestore}
            />
        );
    }

    return (
        <main className="app-shell">
            <AppHeader isManager={scheduler.isManager} onLogout={logout} user={user} />
            <FeedbackBanner feedback={feedback} onDismiss={clearFeedback} />

            <ScheduleDashboard
                calendarProps={{
                    canManage: scheduler.isManager,
                    days: scheduler.days,
                    hours: scheduler.hours,
                    isLoading: scheduler.loading,
                    onSelectShift: scheduler.selectShift,
                    onSelectSlot: scheduler.openCreateShiftFromSlot,
                    selectedShiftId: scheduler.selectedShiftId,
                    shifts: scheduler.calendarShifts
                }}
                inspectorProps={{
                    canManage: scheduler.isManager,
                    formError: scheduler.shiftFormError,
                    mode: scheduler.inspectorMode,
                    onChange: scheduler.updateShiftFormField,
                    onClose: scheduler.closeInspector,
                    onDelete: scheduler.deleteShift,
                    onSubmit: scheduler.submitShift,
                    formState: scheduler.shiftForm,
                    selectedShift: scheduler.selectedShift,
                    teamEmployments: scheduler.teamEmployments
                }}
                onCurrentWeek={scheduler.goToCurrentWeek}
                onNewShift={scheduler.openCreateShift}
                onNextWeek={scheduler.goToNextWeek}
                onPreviousWeek={scheduler.goToPreviousWeek}
                weekEnd={scheduler.workweekEnd}
                weekStart={scheduler.weekStart}
            />

            <TimeOffSection
                formState={scheduler.timeOffForm}
                onCancelRequest={scheduler.cancelTimeOff}
                onChange={scheduler.updateTimeOffFormField}
                onSubmit={scheduler.submitTimeOff}
                requests={scheduler.timeOffRequests}
                user={user}
            />

            {scheduler.isManager && (
                <PendingApprovalsSection
                    conflictingRequestIds={scheduler.conflictingRequestIds}
                    requests={scheduler.pendingTimeOffRequests}
                    onReview={scheduler.reviewTimeOff}
                />
            )}

            {scheduler.isManager && (
                <ReportsSection session={session} weekStart={scheduler.weekStart} />
            )}
        </main>
    );
}

export default App;
