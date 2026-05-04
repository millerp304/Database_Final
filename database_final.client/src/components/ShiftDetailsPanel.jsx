import { SHIFT_STATUSES } from '../utils/constants';
import { formatLongDateTime, formatTimeRange } from '../utils/date';

function ShiftDetailsPanel({
    mode,
    canManage,
    selectedShift,
    teamEmployments,
    formError,
    formState,
    onChange,
    onSubmit,
    onDelete,
    onClose
}) {
    const isCreateMode = mode === 'create';
    const isEditMode = mode === 'edit';
    const isViewMode = mode === 'view';
    const employmentOptions = teamEmployments ?? [];

    return (
        <aside className="panel-card details-panel">
            <div className="details-panel-header">
                <div>
                    <p className="eyebrow">Inspector</p>
                    <h2>
                        {isCreateMode && 'Create Shift'}
                        {isEditMode && 'Edit Shift'}
                        {isViewMode && 'Shift Details'}
                        {mode === 'closed' && (canManage ? 'Shift Details' : 'Selected Shift')}
                    </h2>
                </div>

                {(mode === 'create' || mode === 'edit') && (
                    <button type="button" className="ghost-outline-button" onClick={onClose}>
                        Close
                    </button>
                )}
            </div>

            {!canManage && !selectedShift && (
                <p className="empty-state">
                    Select a shift on the calendar to review its time, department, and role details.
                </p>
            )}

            {!canManage && selectedShift && (
                <div className="details-summary">
                    <p className="details-title">{selectedShift.employeeName}</p>
                    <p>{formatLongDateTime(selectedShift.startDateTime)}</p>
                    <p>{formatTimeRange(selectedShift.startDateTime, selectedShift.endDateTime)}</p>
                    <p>{selectedShift.departmentName} · {selectedShift.jobRoleName}</p>
                    <p className="muted">Status: {selectedShift.status}</p>
                    {selectedShift.notes && <p className="details-note">{selectedShift.notes}</p>}
                </div>
            )}

            {canManage && mode === 'closed' && (
                <p className="empty-state">
                    Choose a shift block to edit it, or use <strong>New Shift</strong> to schedule someone on the current workweek.
                </p>
            )}

            {canManage && (isCreateMode || isEditMode) && (
                <form className="form-grid details-form" onSubmit={onSubmit}>
                    {formError && (
                        <p className="form-inline-error" role="alert">
                            {formError}
                        </p>
                    )}

                    <label>
                        Employment
                        <select
                            value={formState.employmentId}
                            onChange={(event) => onChange('employmentId', event.target.value)}
                            required
                        >
                            {employmentOptions.length === 0 && <option value="">No active employments</option>}
                            {employmentOptions.map((item) => (
                                <option key={item.employmentId} value={item.employmentId}>
                                    {item.employeeName} · {item.departmentName} · {item.jobRoleName}
                                </option>
                            ))}
                        </select>
                    </label>

                    <label>
                        Start
                        <input
                            type="datetime-local"
                            value={formState.startDateTime}
                            onChange={(event) => onChange('startDateTime', event.target.value)}
                            required
                        />
                    </label>

                    <label>
                        End
                        <input
                            type="datetime-local"
                            value={formState.endDateTime}
                            onChange={(event) => onChange('endDateTime', event.target.value)}
                            required
                        />
                    </label>

                    {isEditMode && (
                        <label>
                            Status
                            <select
                                value={formState.status}
                                onChange={(event) => onChange('status', event.target.value)}
                            >
                                {SHIFT_STATUSES.map((status) => (
                                    <option key={status} value={status}>
                                        {status}
                                    </option>
                                ))}
                            </select>
                        </label>
                    )}

                    <label>
                        Notes
                        <textarea
                            value={formState.notes}
                            onChange={(event) => onChange('notes', event.target.value)}
                            placeholder="Add reminders, coverage notes, or task context."
                        />
                    </label>

                    <div className="panel-footnote">
                        <p className="muted">Shift blocks can extend outside the visible 6 AM to 10 PM view if needed.</p>
                    </div>

                    <div className="row-actions">
                        <button type="submit">{isCreateMode ? 'Create Shift' : 'Save Shift'}</button>
                        {isEditMode && (
                            <button type="button" className="danger" onClick={onDelete}>
                                Cancel Shift
                            </button>
                        )}
                    </div>
                </form>
            )}
        </aside>
    );
}

export default ShiftDetailsPanel;
