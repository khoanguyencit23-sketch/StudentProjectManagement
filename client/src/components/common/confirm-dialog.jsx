import { useEffect, useState } from "react";

const EVENT_NAME = "cpms:confirm-dialog";

export function requestConfirm(message, options = {}) {
    return new Promise((resolve) => {
        window.dispatchEvent(new CustomEvent(EVENT_NAME, {
            detail: {
                message,
                title: options.title || "Please confirm",
                confirmText: options.confirmText || "Confirm",
                cancelText: options.cancelText || "Cancel",
                tone: options.tone || "default",
                resolve,
            },
        }));
    });
}

export default function ConfirmDialogHost() {
    const [dialog, setDialog] = useState(null);

    useEffect(() => {
        const openDialog = (event) => setDialog(event.detail);
        window.addEventListener(EVENT_NAME, openDialog);
        return () => window.removeEventListener(EVENT_NAME, openDialog);
    }, []);

    useEffect(() => {
        if (!dialog) return undefined;
        const handleKeyDown = (event) => {
            if (event.key === "Escape") {
                dialog.resolve(false);
                setDialog(null);
            }
            if (event.key === "Enter" && event.target?.tagName !== "TEXTAREA") {
                event.preventDefault();
                dialog.resolve(true);
                setDialog(null);
            }
        };
        document.addEventListener("keydown", handleKeyDown);
        return () => document.removeEventListener("keydown", handleKeyDown);
    }, [dialog]);

    if (!dialog) return null;

    const finish = (confirmed) => {
        dialog.resolve(confirmed);
        setDialog(null);
    };

    return (
        <div className="cp-confirm-overlay" role="presentation" onMouseDown={(event) => {
            if (event.target === event.currentTarget) finish(false);
        }}>
            <section className="cp-confirm-dialog" role="alertdialog" aria-modal="true" aria-labelledby="cp-confirm-title" aria-describedby="cp-confirm-message">
                <div className={`cp-confirm-icon ${dialog.tone === "danger" ? "is-danger" : ""}`} aria-hidden="true">
                    {dialog.tone === "danger" ? "!" : "?"}
                </div>
                <h2 id="cp-confirm-title">{dialog.title}</h2>
                <p id="cp-confirm-message">{dialog.message}</p>
                <div className="cp-confirm-actions">
                    <button type="button" className="cp-confirm-cancel" onClick={() => finish(false)}>{dialog.cancelText}</button>
                    <button type="button" className={`cp-confirm-accept ${dialog.tone === "danger" ? "is-danger" : ""}`} autoFocus onClick={() => finish(true)}>{dialog.confirmText}</button>
                </div>
            </section>
        </div>
    );
}
