import { useCallback, useEffect, useMemo, useState } from 'react';
import { apiFetch, matchesApiErrorCode } from '../lib/apiClient';
import { CALENDAR_HOURS, buildCalendarShifts } from '../utils/calendar';
import { TIME_OFF_TYPES } from '../utils/constants';
import {
    addDays,
    addMinutes,
    combineDateAndMinutes,
    getWorkweekDays,
    getWorkweekStart,
    toDateTimeInputValue
} from '../utils/date';

const DEFAULT_SHIFT_STATUS = 'SCHEDULED';

function createEmptyShiftForm(overrides = {}) {
    return {
        id: null,
        employmentId: '',
        startDateTime: '',
        endDateTime: '',
        notes: '',
        status: DEFAULT_SHIFT_STATUS,
        ...overrides
    };
}

function createEmptyTimeOffForm(overrides = {}) {
    return {
        employmentId: '',
        startDate: '',
        endDate: '',
        type: TIME_OFF_TYPES[0],
        reason: '',
        ...overrides
    };
}

function buildShiftFormFromEvent(event) {
    return createEmptyShiftForm({
        id: event.id,
        employmentId: String(event.employmentId),
        startDateTime: toDateTimeInputValue(event.startDateTime),
        endDateTime: toDateTimeInputValue(event.endDateTime),
        notes: event.notes ?? '',
        status: event.status
    });
}

function getDefaultEmploymentId(employments) {
    return employments.length > 0 ? String(employments[0].employmentId) : '';
}

function buildDefaultShiftWindow(weekStart) {
    const start = combineDateAndMinutes(weekStart, 9 * 60);
    const end = addMinutes(start, 60);

    return {
        startDateTime: toDateTimeInputValue(start),
        endDateTime: toDateTimeInputValue(end)
    };
}

function getShiftConflictMessage(error) {
    if (matchesApiErrorCode(error, 'TIMEOFF_CONFLICT')) {
        return 'This shift conflicts with approved time off. Choose another time or update the time-off request first.';
    }

    if (matchesApiErrorCode(error, 'SHIFT_OVERLAP')) {
        return 'This shift overlaps an existing schedule event. Choose another time window before saving.';
    }

    return '';
}

export function useSchedulerData({ session, user, onStatus, onError, onResetFeedback }) {
    const [weekStart, setWeekStart] = useState(() => getWorkweekStart(new Date()));
    const [events, setEvents] = useState([]);
    const [teamEmployments, setTeamEmployments] = useState([]);
    const [timeOffRequests, setTimeOffRequests] = useState([]);
    const [pendingTimeOffRequests, setPendingTimeOffRequests] = useState([]);
    const [conflictingRequestIds, setConflictingRequestIds] = useState(new Set());
    const [loading, setLoading] = useState(false);
    const [inspectorMode, setInspectorMode] = useState('closed');
    const [selectedShiftId, setSelectedShiftId] = useState(null);
    const [shiftFormError, setShiftFormError] = useState('');
    const [shiftForm, setShiftForm] = useState(() => createEmptyShiftForm(buildDefaultShiftWindow(getWorkweekStart(new Date()))));
    const [timeOffForm, setTimeOffForm] = useState(() => createEmptyTimeOffForm());

    const isManager = Boolean(user?.isManagerOrAdmin);
    const workweekEnd = useMemo(() => addDays(weekStart, 4), [weekStart]);
    const apiRangeEnd = useMemo(() => addDays(weekStart, 7), [weekStart]);
    const days = useMemo(() => getWorkweekDays(weekStart), [weekStart]);
    const hours = useMemo(() => CALENDAR_HOURS, []);
    const calendarShifts = useMemo(() => buildCalendarShifts(events, days), [days, events]);
    const selectedShift = useMemo(
        () => events.find((event) => event.id === selectedShiftId) ?? null,
        [events, selectedShiftId]
    );

    const loadSchedulerData = useCallback(async () => {
        if (!session || !user) {
            return;
        }

        setLoading(true);

        try {
            const startIso = weekStart.toISOString();
            const endIso = apiRangeEnd.toISOString();

            const tasks = [
                apiFetch(
                    `/api/schedule/events?start=${encodeURIComponent(startIso)}&end=${encodeURIComponent(endIso)}`,
                    { method: 'GET' },
                    session
                ),
                apiFetch('/api/timeoff/requests?mine=true', { method: 'GET' }, session)
            ];

            if (isManager) {
                tasks.push(apiFetch('/api/schedule/employments', { method: 'GET' }, session));
                tasks.push(apiFetch('/api/timeoff/requests?status=PENDING', { method: 'GET' }, session));
                tasks.push(apiFetch('/api/reports/timeoff-conflicts', { method: 'GET' }, session));
            }

            const [eventItems, myTimeOffItems, employmentsResult, pendingResult, conflictsResult] = await Promise.all(tasks);

            setEvents(eventItems ?? []);
            setTimeOffRequests(myTimeOffItems ?? []);
            setTeamEmployments(isManager ? employmentsResult ?? [] : []);
            setPendingTimeOffRequests(isManager ? pendingResult ?? [] : []);
            setConflictingRequestIds(
                isManager ? new Set((conflictsResult ?? []).map((c) => c.requestId)) : new Set()
            );
        } catch (error) {
            onError?.(error);
        } finally {
            setLoading(false);
        }
    }, [apiRangeEnd, isManager, onError, session, user, weekStart]);

    useEffect(() => {
        if (!session || !user) {
            setEvents([]);
            setTeamEmployments([]);
            setTimeOffRequests([]);
            setPendingTimeOffRequests([]);
            setConflictingRequestIds(new Set());
            setSelectedShiftId(null);
            setShiftFormError('');
            setInspectorMode('closed');
            return;
        }

        loadSchedulerData();
    }, [loadSchedulerData, session, user]);

    useEffect(() => {
        if (user?.employments?.length > 0) {
            setTimeOffForm((current) => ({
                ...current,
                employmentId: current.employmentId || String(user.employments[0].employmentId)
            }));
        }
    }, [user]);

    useEffect(() => {
        if (isManager && teamEmployments.length > 0) {
            setShiftForm((current) => ({
                ...current,
                employmentId: current.employmentId || getDefaultEmploymentId(teamEmployments)
            }));
        }
    }, [isManager, teamEmployments]);

    useEffect(() => {
        if (!selectedShiftId) {
            return;
        }

        const stillExists = events.some((event) => event.id === selectedShiftId);
        if (!stillExists) {
            setSelectedShiftId(null);
            setInspectorMode('closed');
        }
    }, [events, selectedShiftId]);

    const refresh = useCallback(async () => {
        await loadSchedulerData();
    }, [loadSchedulerData]);

    const goToPreviousWeek = useCallback(() => {
        setWeekStart((current) => addDays(current, -7));
    }, []);

    const goToNextWeek = useCallback(() => {
        setWeekStart((current) => addDays(current, 7));
    }, []);

    const goToCurrentWeek = useCallback(() => {
        setWeekStart(getWorkweekStart(new Date()));
    }, []);

    const closeInspector = useCallback(() => {
        setShiftFormError('');
        setInspectorMode('closed');
        setSelectedShiftId(null);
    }, []);

    const openCreateShift = useCallback(() => {
        const defaults = buildDefaultShiftWindow(weekStart);
        setShiftFormError('');
        onResetFeedback?.();
        setSelectedShiftId(null);
        setInspectorMode('create');
        setShiftForm(
            createEmptyShiftForm({
                employmentId: getDefaultEmploymentId(teamEmployments),
                ...defaults
            })
        );
    }, [onResetFeedback, teamEmployments, weekStart]);

    const openCreateShiftFromSlot = useCallback((day, startMinutes, endMinutes) => {
        const start = combineDateAndMinutes(day, startMinutes);
        const end = endMinutes != null ? combineDateAndMinutes(day, endMinutes) : addMinutes(start, 60);

        setShiftFormError('');
        onResetFeedback?.();
        setSelectedShiftId(null);
        setInspectorMode('create');
        setShiftForm(
            createEmptyShiftForm({
                employmentId: getDefaultEmploymentId(teamEmployments),
                startDateTime: toDateTimeInputValue(start),
                endDateTime: toDateTimeInputValue(end)
            })
        );
    }, [onResetFeedback, teamEmployments]);

    const selectShift = useCallback((event) => {
        setShiftFormError('');
        onResetFeedback?.();
        setSelectedShiftId(event.id);

        if (isManager) {
            setInspectorMode('edit');
            setShiftForm(buildShiftFormFromEvent(event));
            return;
        }

        setInspectorMode('view');
    }, [isManager, onResetFeedback]);

    const updateShiftFormField = useCallback((field, value) => {
        setShiftFormError('');
        setShiftForm((current) => ({
            ...current,
            [field]: value
        }));
    }, []);

    const updateTimeOffFormField = useCallback((field, value) => {
        setTimeOffForm((current) => ({
            ...current,
            [field]: value
        }));
    }, []);

    const submitShift = useCallback(async (event) => {
        event.preventDefault();

        if (!session || !user) {
            return;
        }

        const isEditing = inspectorMode === 'edit' && Boolean(shiftForm.id);

        try {
            setShiftFormError('');
            const payload = {
                employmentId: Number(shiftForm.employmentId),
                startDateTime: new Date(shiftForm.startDateTime).toISOString(),
                endDateTime: new Date(shiftForm.endDateTime).toISOString(),
                notes: shiftForm.notes,
                type: 'SHIFT',
                status: shiftForm.status || DEFAULT_SHIFT_STATUS,
                source: 'MANUAL'
            };

            const result = isEditing
                ? await apiFetch(`/api/schedule/events/${shiftForm.id}`, {
                    method: 'PUT',
                    body: JSON.stringify(payload)
                }, session)
                : await apiFetch('/api/schedule/events', {
                    method: 'POST',
                    body: JSON.stringify(payload)
                }, session);

            setSelectedShiftId(result.id);
            setInspectorMode('edit');
            setShiftForm(buildShiftFormFromEvent(result));
            onStatus?.(isEditing ? 'Shift updated.' : 'Shift created.');
            await refresh();
        } catch (error) {
            const conflictMessage = getShiftConflictMessage(error);
            if (conflictMessage) {
                setShiftFormError(conflictMessage);
                onResetFeedback?.();
                return;
            }

            onError?.(error);
        }
    }, [inspectorMode, onError, onResetFeedback, onStatus, refresh, session, shiftForm, user]);

    const deleteShift = useCallback(async () => {
        if (!session || !selectedShiftId) {
            return;
        }

        if (!window.confirm('Cancel this shift?')) {
            return;
        }

        try {
            await apiFetch(`/api/schedule/events/${selectedShiftId}`, { method: 'DELETE' }, session);
            setSelectedShiftId(null);
            setInspectorMode('closed');
            setShiftForm(createEmptyShiftForm({
                employmentId: getDefaultEmploymentId(teamEmployments),
                ...buildDefaultShiftWindow(weekStart)
            }));
            onStatus?.('Shift cancelled.');
            await refresh();
        } catch (error) {
            onError?.(error);
        }
    }, [onError, onStatus, refresh, selectedShiftId, session, teamEmployments, weekStart]);

    const submitTimeOff = useCallback(async (event) => {
        event.preventDefault();

        if (!session) {
            return;
        }

        try {
            await apiFetch('/api/timeoff/requests', {
                method: 'POST',
                body: JSON.stringify({
                    employmentId: Number(timeOffForm.employmentId),
                    startDate: timeOffForm.startDate,
                    endDate: timeOffForm.endDate,
                    type: timeOffForm.type,
                    reason: timeOffForm.reason
                })
            }, session);

            setTimeOffForm((current) => ({
                ...current,
                startDate: '',
                endDate: '',
                reason: ''
            }));
            onStatus?.('Time-off request submitted.');
            await refresh();
        } catch (error) {
            onError?.(error);
        }
    }, [onError, onStatus, refresh, session, timeOffForm]);

    const cancelTimeOff = useCallback(async (requestId) => {
        if (!session) {
            return;
        }

        try {
            await apiFetch(`/api/timeoff/requests/${requestId}/cancel`, { method: 'PATCH' }, session);
            onStatus?.('Time-off request cancelled.');
            await refresh();
        } catch (error) {
            onError?.(error);
        }
    }, [onError, onStatus, refresh, session]);

    const reviewTimeOff = useCallback(async (requestId, action) => {
        if (!session) {
            return;
        }

        try {
            await apiFetch(`/api/timeoff/requests/${requestId}/${action}`, { method: 'PATCH' }, session);
            onStatus?.(`Request ${action}d.`);
            await refresh();
        } catch (error) {
            onError?.(error);
        }
    }, [onError, onStatus, refresh, session]);

    return {
        isManager,
        conflictingRequestIds,
        loading,
        weekStart,
        workweekEnd,
        days,
        hours,
        calendarShifts,
        teamEmployments,
        selectedShiftId,
        selectedShift,
        inspectorMode,
        shiftFormError,
        shiftForm,
        timeOffForm,
        timeOffRequests,
        pendingTimeOffRequests,
        goToPreviousWeek,
        goToNextWeek,
        goToCurrentWeek,
        openCreateShift,
        openCreateShiftFromSlot,
        selectShift,
        updateShiftFormField,
        updateTimeOffFormField,
        closeInspector,
        submitShift,
        deleteShift,
        submitTimeOff,
        cancelTimeOff,
        reviewTimeOff
    };
}
