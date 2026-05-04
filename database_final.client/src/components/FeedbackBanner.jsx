function FeedbackBanner({ feedback, onDismiss }) {
    if (!feedback?.status && !feedback?.error) {
        return null;
    }

    return (
        <section className="feedback-stack" aria-live="polite">
            {feedback.error && (
                <div className="feedback-banner feedback-banner-error" role="alert">
                    <span>{feedback.error}</span>
                    <button type="button" className="ghost-button" onClick={onDismiss}>
                        Dismiss
                    </button>
                </div>
            )}

            {feedback.status && (
                <div className="feedback-banner feedback-banner-status">
                    <span>{feedback.status}</span>
                    <button type="button" className="ghost-button" onClick={onDismiss}>
                        Dismiss
                    </button>
                </div>
            )}
        </section>
    );
}

export default FeedbackBanner;
