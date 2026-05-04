import { useCallback, useEffect, useRef, useState } from 'react';
import {
    CALENDAR_BODY_HEIGHT,
    PIXELS_PER_HOUR,
    SLOT_ROUNDING_MINUTES,
    VISIBLE_END_MINUTES,
    VISIBLE_START_MINUTES
} from '../utils/calendar';
import { formatCalendarDateLabel, formatCalendarDayLabel, formatTimeRange, formatTimeLabel } from '../utils/date';

function WeeklyShiftCalendar({ days, hours, shifts, selectedShiftId, onSelectShift, onSelectSlot, canManage, isLoading }) {
    const [drag, setDrag] = useState(null);
    const dragRef = useRef(null);
    const onSelectSlotRef = useRef(onSelectSlot);
    const bodyScrollRef = useRef(null);

    useEffect(() => { onSelectSlotRef.current = onSelectSlot; }, [onSelectSlot]);

    useEffect(() => {
        if (bodyScrollRef.current) {
            bodyScrollRef.current.scrollTop = 6 * PIXELS_PER_HOUR;
        }
    }, []);

    const computeMinutes = useCallback((gridElement, clientY) => {
        const bounds = gridElement.getBoundingClientRect();
        const pixelsFromTop = Math.max(0, Math.min(clientY - bounds.top, CALENDAR_BODY_HEIGHT));
        const rawMinutes = Math.round((pixelsFromTop / PIXELS_PER_HOUR) * 60 / SLOT_ROUNDING_MINUTES) * SLOT_ROUNDING_MINUTES;
        return VISIBLE_START_MINUTES + rawMinutes;
    }, []);

    useEffect(() => {
        function handleMouseMove(event) {
            if (!dragRef.current) return;
            const { gridElement, startMinutes } = dragRef.current;
            const current = computeMinutes(gridElement, event.clientY);
            const endMinutes = Math.min(
                VISIBLE_END_MINUTES,
                Math.max(current, startMinutes + SLOT_ROUNDING_MINUTES)
            );
            dragRef.current = { ...dragRef.current, endMinutes };
            setDrag({ ...dragRef.current });
        }

        function handleMouseUp() {
            if (!dragRef.current) return;
            const { day, startMinutes, endMinutes } = dragRef.current;
            dragRef.current = null;
            setDrag(null);
            onSelectSlotRef.current?.(day, startMinutes, endMinutes);
        }

        document.addEventListener('mousemove', handleMouseMove);
        document.addEventListener('mouseup', handleMouseUp);
        return () => {
            document.removeEventListener('mousemove', handleMouseMove);
            document.removeEventListener('mouseup', handleMouseUp);
        };
    }, [computeMinutes]);

    function handleGridMouseDown(day, event) {
        if (!canManage || !onSelectSlot) return;
        event.preventDefault();
        const startMinutes = Math.min(
            computeMinutes(event.currentTarget, event.clientY),
            VISIBLE_END_MINUTES - SLOT_ROUNDING_MINUTES
        );
        const state = {
            day,
            gridElement: event.currentTarget,
            startMinutes,
            endMinutes: Math.min(startMinutes + 60, VISIBLE_END_MINUTES)
        };
        dragRef.current = state;
        setDrag(state);
    }

    return (
        <div className="calendar-shell">
            <div className="calendar-summary">
                <p>
                    Click a shift block to inspect it.
                    {canManage && ' Click or drag on the grid to create a new shift.'}
                </p>
            </div>

            <div className="calendar-scroller">
                <div className="calendar-board">
                    <div className="calendar-header">
                        <div className="calendar-time-heading">Time</div>
                        {days.map((day) => (
                            <div key={day.toISOString()} className="calendar-day-heading">
                                <span>{formatCalendarDayLabel(day)}</span>
                                <strong>{formatCalendarDateLabel(day)}</strong>
                            </div>
                        ))}
                    </div>

                    <div className="calendar-body-scroll" ref={bodyScrollRef}>
                        <div className="calendar-body">
                            <div className="calendar-time-column">
                                {hours.slice(0, -1).map((hour) => (
                                    <div key={hour} className="calendar-time-cell">
                                        {formatTimeLabel(hour)}
                                    </div>
                                ))}
                            </div>

                            {days.map((day, dayIndex) => {
                                const dayShifts = shifts.filter((shift) => shift.dayIndex === dayIndex);
                                const isDragDay = drag !== null && drag.day.toISOString() === day.toISOString();
                                const ghostTop = isDragDay
                                    ? ((drag.startMinutes - VISIBLE_START_MINUTES) / 60) * PIXELS_PER_HOUR
                                    : 0;
                                const ghostHeight = isDragDay
                                    ? ((drag.endMinutes - drag.startMinutes) / 60) * PIXELS_PER_HOUR
                                    : 0;

                                return (
                                    <div key={day.toISOString()} className="calendar-day-column">
                                        <div
                                            className={`calendar-day-grid ${canManage ? 'calendar-day-grid-manageable' : ''}`}
                                            onMouseDown={(event) => handleGridMouseDown(day, event)}
                                            role={canManage ? 'button' : undefined}
                                            tabIndex={canManage ? 0 : undefined}
                                        >
                                            {dayShifts.length === 0 && !isDragDay && (
                                                <p className="calendar-empty-note">
                                                    No shifts scheduled
                                                </p>
                                            )}

                                            {isDragDay && (
                                                <div
                                                    className="calendar-drag-ghost"
                                                    style={{ top: `${ghostTop}px`, height: `${ghostHeight}px` }}
                                                />
                                            )}

                                            {dayShifts.map((shift) => (
                                                <button
                                                    key={shift.segmentId}
                                                    type="button"
                                                    className={[
                                                        'calendar-shift',
                                                        shift.id === selectedShiftId ? 'calendar-shift-selected' : '',
                                                        shift.isClippedStart ? 'calendar-shift-clipped-start' : '',
                                                        shift.isClippedEnd ? 'calendar-shift-clipped-end' : ''
                                                    ].filter(Boolean).join(' ')}
                                                    style={{
                                                        top: `${shift.top}px`,
                                                        height: `${shift.height}px`,
                                                        left: `calc(${(shift.lane / shift.laneCount) * 100}% + 4px)`,
                                                        width: `calc(${100 / shift.laneCount}% - 8px)`,
                                                        '--shift-bg': shift.theme.background,
                                                        '--shift-border': shift.theme.border,
                                                        '--shift-text': shift.theme.text,
                                                        '--shift-accent': shift.theme.accent
                                                    }}
                                                    onMouseDown={(event) => event.stopPropagation()}
                                                    onClick={(event) => {
                                                        event.stopPropagation();
                                                        onSelectShift?.(shift.event);
                                                    }}
                                                >
                                                    <span className="calendar-shift-time">
                                                        {formatTimeRange(shift.event.startDateTime, shift.event.endDateTime)}
                                                    </span>
                                                    <strong className="calendar-shift-title">{shift.event.employeeName}</strong>
                                                    <span className="calendar-shift-subtitle">
                                                        {shift.event.departmentName} · {shift.event.jobRoleName}
                                                    </span>
                                                </button>
                                            ))}
                                        </div>
                                    </div>
                                );
                            })}
                        </div>
                    </div>

                    {isLoading && <div className="calendar-loading">Loading schedule...</div>}
                </div>
            </div>
        </div>
    );
}

export default WeeklyShiftCalendar;
