function PendingApprovalsSection({ requests, onReview, conflictingRequestIds }) {
    return (
        <section className="panel-card section-card">
            <div className="section-heading">
                <div>
                    <p className="eyebrow">Manager Queue</p>
                    <h2>Pending Time-Off Approvals</h2>
                </div>
                <span className="count-pill">{requests.length} pending</span>
            </div>

            <div className="request-list">
                {requests.length === 0 && <p className="empty-state">No pending requests right now.</p>}

                {requests.map((request) => (
                    <article key={request.id} className="request-row">
                        <div className="request-copy">
                            <p className="request-title">
                                {request.employeeName} · {request.departmentName} · {request.jobRoleName}
                            </p>
                            <p>
                                {request.type}: {request.startDate} - {request.endDate}
                            </p>
                            {request.reason && <p className="muted">{request.reason}</p>}
                            {conflictingRequestIds?.has(request.id) && (
                                <p className="conflict-warning">Conflicts with a scheduled shift</p>
                            )}
                        </div>

                        <div className="row-actions">
                            <button type="button" onClick={() => onReview(request.id, 'approve')}>
                                Approve
                            </button>
                            <button
                                type="button"
                                className="danger"
                                onClick={() => onReview(request.id, 'reject')}
                            >
                                Reject
                            </button>
                        </div>
                    </article>
                ))}
            </div>
        </section>
    );
}

export default PendingApprovalsSection;
