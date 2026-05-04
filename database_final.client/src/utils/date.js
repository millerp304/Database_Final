export function startOfDay(input) {
    const date = new Date(input);
    date.setHours(0, 0, 0, 0);
    return date;
}

export function addDays(input, days) {
    const date = new Date(input);
    date.setDate(date.getDate() + days);
    return date;
}

export function addMinutes(input, minutes) {
    const date = new Date(input);
    date.setMinutes(date.getMinutes() + minutes);
    return date;
}

export function getWorkweekStart(input) {
    const date = startOfDay(input);
    const day = date.getDay();
    const offset = day === 0 ? -6 : 1 - day;
    date.setDate(date.getDate() + offset);
    return date;
}

export function getWorkweekDays(weekStart) {
    return Array.from({ length: 5 }, (_, index) => addDays(weekStart, index));
}

export function toDateKey(value) {
    const date = new Date(value);
    const year = date.getFullYear();
    const month = String(date.getMonth() + 1).padStart(2, '0');
    const day = String(date.getDate()).padStart(2, '0');

    return `${year}-${month}-${day}`;
}

export function formatCalendarDayLabel(value) {
    return new Date(value).toLocaleDateString(undefined, { weekday: 'long' });
}

export function formatCalendarDateLabel(value) {
    return new Date(value).toLocaleDateString(undefined, { month: 'short', day: 'numeric' });
}

export function formatTimeLabel(hour) {
    return new Date(2000, 0, 1, hour).toLocaleTimeString([], {
        hour: 'numeric',
        minute: '2-digit'
    });
}

export function formatTimeRange(startRaw, endRaw) {
    const start = new Date(startRaw);
    const end = new Date(endRaw);

    return `${start.toLocaleTimeString([], { hour: 'numeric', minute: '2-digit' })} - ${end.toLocaleTimeString([], {
        hour: 'numeric',
        minute: '2-digit'
    })}`;
}

export function formatLongDateTime(value) {
    return new Date(value).toLocaleString(undefined, {
        weekday: 'short',
        month: 'short',
        day: 'numeric',
        hour: 'numeric',
        minute: '2-digit'
    });
}

export function formatDateRangeLabel(start, end) {
    const formattedStart = new Date(start).toLocaleDateString(undefined, {
        month: 'short',
        day: 'numeric',
        year: 'numeric'
    });
    const formattedEnd = new Date(end).toLocaleDateString(undefined, {
        month: 'short',
        day: 'numeric',
        year: 'numeric'
    });

    return `${formattedStart} - ${formattedEnd}`;
}

export function combineDateAndMinutes(day, minutes) {
    const date = startOfDay(day);
    const hour = Math.floor(minutes / 60);
    const minute = minutes % 60;
    date.setHours(hour, minute, 0, 0);
    return date;
}

export function toDateTimeInputValue(value) {
    const date = new Date(value);
    const year = date.getFullYear();
    const month = String(date.getMonth() + 1).padStart(2, '0');
    const day = String(date.getDate()).padStart(2, '0');
    const hour = String(date.getHours()).padStart(2, '0');
    const minute = String(date.getMinutes()).padStart(2, '0');

    return `${year}-${month}-${day}T${hour}:${minute}`;
}
