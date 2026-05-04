import ShiftDetailsPanel from './ShiftDetailsPanel';
import ScheduleToolbar from './ScheduleToolbar';
import WeeklyShiftCalendar from './WeeklyShiftCalendar';

function ScheduleDashboard({
    weekStart,
    weekEnd,
    onPreviousWeek,
    onNextWeek,
    onCurrentWeek,
    onNewShift,
    calendarProps,
    inspectorProps
}) {
    return (
        <section className="dashboard-main">
            <div className="dashboard-primary panel-card">
                <ScheduleToolbar
                    canManage={calendarProps.canManage}
                    onCurrentWeek={onCurrentWeek}
                    onNewShift={onNewShift}
                    onNextWeek={onNextWeek}
                    onPreviousWeek={onPreviousWeek}
                    weekEnd={weekEnd}
                    weekStart={weekStart}
                />

                <WeeklyShiftCalendar {...calendarProps} />
            </div>

            <ShiftDetailsPanel {...inspectorProps} />
        </section>
    );
}

export default ScheduleDashboard;
