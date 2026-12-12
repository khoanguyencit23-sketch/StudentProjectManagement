import { useEffect } from "react";
import { requestConfirm } from "./confirm-dialog";

const ACTION_WORDS = /\b(add|create|edit|delete|remove|save|update)\b/i;
const FORM_ACTION_WORDS = /\b(add|create|save|update|submit)\b/i;

function getLabel(element) {
    const candidates = [
        element?.innerText,
        element?.value,
        element?.getAttribute?.("aria-label"),
        element?.title,
    ];
    return (candidates.find((value) => typeof value === "string" && value.trim()) || "")
        .replace(/\s+/g, " ")
        .trim();
}

function isSubmitControl(element) {
    return element?.matches?.('button[type="submit"], input[type="submit"]');
}

/** Confirms important CRUD actions across the application. */
export default function ConfirmActionGuard() {
    useEffect(() => {
        const handleClick = (event) => {
            const control = event.target?.closest?.("button, input[type='button'], input[type='submit']");
            if (!control || control.disabled) return;
            if (control.dataset.confirmBypass === "true") { delete control.dataset.confirmBypass; return; }
            if (control.dataset.skipConfirm === "true") return;
            if (isSubmitControl(control)) return;

            const label = getLabel(control);
            if (!ACTION_WORDS.test(label)) return;

            const isEdit = /\b(edit)\b/i.test(label);
            const isDelete = /\b(delete|remove)\b/i.test(label);
            // Add/Create buttons usually open a form; confirmation is shown at form submission.
            if (!isEdit && !isDelete) return;

            const message = isDelete
                ? `Are you sure you want to ${label.toLowerCase()}? This action may not be reversible.`
                : `Are you sure you want to ${label.toLowerCase()}?`;

            event.preventDefault();
            event.stopPropagation();
            event.stopImmediatePropagation?.();
            requestConfirm(message, { title: isDelete ? "Delete this item?" : "Confirm action", tone: isDelete ? "danger" : "default" }).then((confirmed) => {
                if (!confirmed || !control.isConnected) return;
                control.dataset.confirmBypass = "true";
                control.click();
            });
        };

        const handleSubmit = (event) => {
            const form = event.target;
            if (!(form instanceof HTMLFormElement) || form.dataset.skipConfirm === "true") return;
            if (form.dataset.confirmBypass === "true") { delete form.dataset.confirmBypass; return; }
            const submitter = event.submitter;
            const submitLabel = getLabel(submitter) || getLabel(form.querySelector('button[type="submit"], input[type="submit"]'));
            if (!FORM_ACTION_WORDS.test(submitLabel)) return;

            event.preventDefault();
            event.stopPropagation();
            event.stopImmediatePropagation?.();
            requestConfirm(`Are you sure you want to ${submitLabel.toLowerCase()}?`, { title: "Confirm submission" }).then((confirmed) => {
                if (!confirmed || !form.isConnected) return;
                form.dataset.confirmBypass = "true";
                form.requestSubmit(submitter || undefined);
            });
        };

        document.addEventListener("click", handleClick, true);
        document.addEventListener("submit", handleSubmit, true);
        return () => {
            document.removeEventListener("click", handleClick, true);
            document.removeEventListener("submit", handleSubmit, true);
        };
    }, []);

    return null;
}
