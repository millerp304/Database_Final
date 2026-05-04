function AppHeader({ user, isManager, onLogout }) {
    return (
        <header className="topbar panel-card">
            <div className="topbar-copy">
                <p className="eyebrow">Shift Planning Center</p>
                <h1>Workforce Scheduler</h1>
                <p className="topbar-meta">
                    {user.firstName} {user.lastName} · {user.email}
                </p>
            </div>

            <div className="topbar-actions">
                <span className={`badge ${isManager ? 'badge-manager' : 'badge-employee'}`}>
                    {isManager ? 'Manager Access' : 'Employee Access'}
                </span>
                <button type="button" className="secondary-button" onClick={onLogout}>
                    Clear Session
                </button>
            </div>
        </header>
    );
}

export default AppHeader;
