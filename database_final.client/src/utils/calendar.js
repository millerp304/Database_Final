import { addDays, startOfDay, toDateKey } from './date';

export const CALENDAR_START_HOUR = 0;
export const CALENDAR_END_HOUR = 24;
export const SLOT_ROUNDING_MINUTES = 30;
export const PIXELS_PER_HOUR = 68;
export const VISIBLE_START_MINUTES = CALENDAR_START_HOUR * 60;
export const VISIBLE_END_MINUTES = CALENDAR_END_HOUR * 60;
export const CALENDAR_BODY_HEIGHT = ((VISIBLE_END_MINUTES - VISIBLE_START_MINUTES) / 60) * PIXELS_PER_HOUR;
export const CALENDAR_HOURS = Array.from(
    { length: CALENDAR_END_HOUR - CALENDAR_START_HOUR + 1 },
    (_, index) => CALENDAR_START_HOUR + index
);

const SHIFT_THEMES = [
    { background: '#94c9dd', border: '#5f9cb7', accent: '#2f6279', text: '#183447' },
    { background: '#d983e8', border: '#b551c9', accent: '#7b2f90', text: '#4e165f' },
    { background: '#f7c24c', border: '#d69f1f', accent: '#8c6111', text: '#573d0c' },
    { background: '#f6f55b', border: '#c7c41a', accent: '#87840a', text: '#4f5002' },
    { background: '#ffb39c', border: '#e07f61', accent: '#9d482d', text: '#5b2718' },
    { background: '#b8e3b0', border: '#7fbb73', accent: '#43703b', text: '#203c1e' }
];

function getThemeIndex(value) {
    const input = value ?? '';
    let hash = 0;

    for (let index = 0; index < input.length; index += 1) {
        hash = (hash * 31 + input.charCodeAt(index)) >>> 0;
    }

    return hash % SHIFT_THEMES.length;
}

function getShiftTheme(event) {
    const userKey = event.userId ? String(event.userId) : event.employeeName;
    return SHIFT_THEMES[getThemeIndex(userKey)];
}

function getMinutesIntoDay(dayStart, value) {
    return Math.round((value.getTime() - dayStart.getTime()) / 60000);
}

function withLayout(segments) {
    if (segments.length === 0) {
        return [];
    }

    const sorted = [...segments].sort((left, right) =>
        left.visibleStartMinutes - right.visibleStartMinutes
        || left.visibleEndMinutes - right.visibleEndMinutes
        || left.id - right.id
    );

    const groups = [];
    let currentGroup = [];
    let currentMaxEnd = -1;

    for (const segment of sorted) {
        if (currentGroup.length === 0 || segment.visibleStartMinutes < currentMaxEnd) {
            currentGroup.push(segment);
            currentMaxEnd = Math.max(currentMaxEnd, segment.visibleEndMinutes);
            continue;
        }

        groups.push(currentGroup);
        currentGroup = [segment];
        currentMaxEnd = segment.visibleEndMinutes;
    }

    if (currentGroup.length > 0) {
        groups.push(currentGroup);
    }

    return groups.flatMap((group) => {
        const laneEndTimes = [];
        let maxLanes = 0;

        for (const segment of group) {
            let lane = laneEndTimes.findIndex((endMinute) => endMinute <= segment.visibleStartMinutes);

            if (lane === -1) {
                lane = laneEndTimes.length;
                laneEndTimes.push(segment.visibleEndMinutes);
            } else {
                laneEndTimes[lane] = segment.visibleEndMinutes;
            }

            segment.lane = lane;
            maxLanes = Math.max(maxLanes, laneEndTimes.length);
        }

        return group.map((segment) => ({
            ...segment,
            laneCount: maxLanes,
            top: ((segment.visibleStartMinutes - VISIBLE_START_MINUTES) / 60) * PIXELS_PER_HOUR,
            height: Math.max(((segment.visibleEndMinutes - segment.visibleStartMinutes) / 60) * PIXELS_PER_HOUR, 54)
        }));
    });
}

export function buildCalendarShifts(events, days) {
    const segmentsByDay = days.map(() => []);

    for (const event of events) {
        const start = new Date(event.startDateTime);
        const end = new Date(event.endDateTime);

        if (!(end > start)) {
            continue;
        }

        days.forEach((day, dayIndex) => {
            const dayStart = startOfDay(day);
            const dayEnd = addDays(dayStart, 1);
            const segmentStart = start > dayStart ? start : dayStart;
            const segmentEnd = end < dayEnd ? end : dayEnd;

            if (!(segmentEnd > segmentStart)) {
                return;
            }

            const actualStartMinutes = getMinutesIntoDay(dayStart, segmentStart);
            const actualEndMinutes = getMinutesIntoDay(dayStart, segmentEnd);
            const visibleStartMinutes = Math.max(actualStartMinutes, VISIBLE_START_MINUTES);
            const visibleEndMinutes = Math.min(actualEndMinutes, VISIBLE_END_MINUTES);

            if (visibleEndMinutes <= visibleStartMinutes) {
                return;
            }

            segmentsByDay[dayIndex].push({
                id: event.id,
                segmentId: `${event.id}-${toDateKey(day)}-${dayIndex}`,
                event,
                dayIndex,
                visibleStartMinutes,
                visibleEndMinutes,
                isClippedStart: actualStartMinutes < VISIBLE_START_MINUTES || start < dayStart,
                isClippedEnd: actualEndMinutes > VISIBLE_END_MINUTES || end > dayEnd,
                theme: getShiftTheme(event)
            });
        });
    }

    return segmentsByDay.flatMap((segments) => withLayout(segments));
}
