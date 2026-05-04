import { TIME_OFF_TYPES } from '../utils/constants';

function TimeOffSection({ user, formState, requests, onChange, onSubmit, onCancelRequest }) {
    return (
        <section className="panel-card section-card">
            <div className="section-heading">
                <div>
                    <p className="eyebrow">Time Off</p>
                    <h2>Requests and Personal Schedule Conflicts</h2>
                </div>
                <span className="count-pill">{requests.length} request{requests.length === 1 ? '' : 's'}</span>
            </div>

            <div className="split-section">
                <div>
                    <h3>Submit Request</h3>
                    <form className="form-grid" onSubmit={onSubmit}>
                        <label>
                            Employment
                            <select
                                value={formState.employmentId}
                                onChange={(event) => onChange('employmentId', event.target.value)}
                                required
                            >
                                {user.employments.map((item) => (
                                    <option key={item.employmentId} value={item.employmentId}>
                                        {item.departmentName} · {item.jobRoleName}
                                    </option>
                                ))}
                            </select>
                        </label>

                        <div className="inline-fields">
                            <label>
                                Start Date
                                <input
                                    type="date"
                                    value={formState.startDate}
                                    onChange={(event) => onChange('startDate', event.target.value)}
                                    required
                                />
                            </label>

                            <label>
                                End Date
                                <input
                                    type="date"
                                    value={formState.endDate}
                                    onChange={(event) => onChange('endDate', event.target.value)}
                                    required
                                />
                            </label>
                        </div>

                        <label>
                            Type
                            <select value={formState.type} onChange={(event) => onChange('type', event.target.value)}>
                                {TIME_OFF_TYPES.map((item) => (
                                    <option key={item} value={item}>
                                        {item}
                                    </option>
                                ))}
                            </select>
                        </label>

                        <label>
                            Reason
                            <textarea
                                value={formState.reason}
                                onChange={(event) => onChange('reason', event.target.value)}
                                placeholder="Optional context for the manager reviewing this request."
                            />
                        </label>

                        <button type="submit">Submit Request</button>
                    </form>
                </div>

                <div>
                    <h3>My Requests</h3>
                    <div className="request-list">
                        {requests.length === 0 && <p className="empty-state">No requests yet.</p>}

                        {requests.map((request) => (
                            <article key={request.id} className="request-row">
                                <div className="request-copy">
                                    <p className="request-title">
                                        {request.type} · {request.status}
                                    </p>
                                    <p>
                                        {request.startDate} - {request.endDate}
                                    </p>
                                    {request.reason && <p className="muted">{request.reason}</p>}
                                </div>

                                {request.status === 'PENDING' && (
                                    <button type="button" className="secondary-button" onClick={() => onCancelRequest(request.id)}>
                                        Cancel
                                    </button>
                                )}
                            </article>
                        ))}
                    </div>
                </div>
            </div>
        </section>
    );
}

export default TimeOffSection;
