import { formatDateRangeLabel } from '../utils/date';

function ScheduleToolbar({
    weekStart,
    weekEnd,
    canManage,
    onPreviousWeek,
    onNextWeek,
    onCurrentWeek,
    onNewShift
}) {
    return (
        <div className="schedule-toolbar">
            <div>
                <p className="eyebrow">Workweek View</p>
                <h2>{formatDateRangeLabel(weekStart, weekEnd)}</h2>
            </div>

            <div className="toolbar-actions">
                <button type="button" className="secondary-button" onClick={onPreviousWeek}>
                    Previous
                </button>
                <button type="button" className="ghost-outline-button" onClick={onCurrentWeek}>
                    Current Week
                </button>
                <button type="button" className="secondary-button" onClick={onNextWeek}>
                    Next
                </button>
                {canManage && (
                    <button type="button" onClick={onNewShift}>
                        New Shift
                    </button>
                )}
            </div>
        </div>
    );
}

export default ScheduleToolbar;
