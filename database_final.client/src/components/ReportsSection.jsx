import { useReportsData } from '../hooks/useReportsData';

function ReportsSection({ session, weekStart }) {
    const { weeklyHours, unscheduled, coverage, timeOffSummary, isLoading } =
        useReportsData({ session, weekStart });

    return (
        <section className="panel-card section-card">
            <div className="section-heading">
                <div>
                    <p className="eyebrow">Manager Reports</p>
                    <h2>Weekly Overview</h2>
                </div>
                {isLoading && <span className="muted">Loading…</span>}
            </div>

            <div className="split-section">
                {/* Left column */}
                <div className="report-column">
                    <h3 className="report-subheading">Hours by Employee</h3>
                    {weeklyHours.length === 0 ? (
                        <p className="empty-state">No scheduled shifts for this week.</p>
                    ) : (
                        <table className="report-table">
                            <thead>
                                <tr>
                                    <th>Employee</th>
                                    <th>Department</th>
                                    <th>Shifts</th>
                                    <th>Hours</th>
                                </tr>
                            </thead>
                            <tbody>
                                {weeklyHours.map((row) => (
                                    <tr key={`${row.userId}-${row.department}`}>
                                        <td>{row.employeeName}</td>
                                        <td>{row.department}</td>
                                        <td>{row.shiftCount}</td>
                                        <td>{Number(row.totalHours).toFixed(1)}</td>
                                    </tr>
                                ))}
                            </tbody>
                        </table>
                    )}

                    <h3 className="report-subheading">Department Coverage</h3>
                    {coverage.length === 0 ? (
                        <p className="empty-state">No department data for this week.</p>
                    ) : (
                        <table className="report-table">
                            <thead>
                                <tr>
                                    <th>Department</th>
                                    <th>Staff</th>
                                    <th>Shifts</th>
                                    <th>Hours</th>
                                </tr>
                            </thead>
                            <tbody>
                                {coverage.map((row) => (
                                    <tr key={row.departmentId}>
                                        <td>{row.departmentName}</td>
                                        <td>{row.activeEmployeeCount}</td>
                                        <td>{row.totalShifts}</td>
                                        <td>{Number(row.totalHours).toFixed(1)}</td>
                                    </tr>
                                ))}
                            </tbody>
                        </table>
                    )}
                </div>

                {/* Right column */}
                <div className="report-column">
                    <h3 className="report-subheading">Unscheduled This Week</h3>
                    {unscheduled.length === 0 ? (
                        <p className="empty-state">Everyone is scheduled this week.</p>
                    ) : (
                        <div className="request-list">
                            {unscheduled.map((emp) => (
                                <article key={emp.employmentId} className="request-row">
                                    <div className="request-copy">
                                        <p className="request-title">{emp.employeeName}</p>
                                        <p className="muted">{emp.department} · {emp.jobRole}</p>
                                    </div>
                                </article>
                            ))}
                        </div>
                    )}

                    <h3 className="report-subheading">Time-Off by Type</h3>
                    {timeOffSummary.length === 0 ? (
                        <p className="empty-state">No time-off requests on record.</p>
                    ) : (
                        <table className="report-table">
                            <thead>
                                <tr>
                                    <th>Type</th>
                                    <th>Pending</th>
                                    <th>Approved</th>
                                    <th>Rejected</th>
                                    <th>Total</th>
                                </tr>
                            </thead>
                            <tbody>
                                {timeOffSummary.map((row) => (
                                    <tr key={row.type}>
                                        <td>{row.type}</td>
                                        <td>{row.pendingCount}</td>
                                        <td>{row.approvedCount}</td>
                                        <td>{row.rejectedCount}</td>
                                        <td>{row.total}</td>
                                    </tr>
                                ))}
                            </tbody>
                        </table>
                    )}
                </div>
            </div>
        </section>
    );
}

export default ReportsSection;
