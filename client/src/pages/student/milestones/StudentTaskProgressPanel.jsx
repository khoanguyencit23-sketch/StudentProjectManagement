import { useCallback, useEffect, useState } from "react";
import { progressApi } from "../../../services/api";

const unwrap = (response) => response?.data?.data ?? response?.data ?? null;

const statusLabel = (status) => {
    const labels = {
        0: "To do",
        1: "In progress",
        2: "Submitted for review",
        3: "Revision required",
        4: "Completed",
        5: "Blocked",
        6: "Overdue",
        ToDo: "To do",
        InProgress: "In progress",
        SubmittedForReview: "Submitted for review",
        RevisionRequired: "Revision required",
        Completed: "Completed",
        Blocked: "Blocked",
        Overdue: "Overdue",
    };
    return labels[status] ?? String(status);
};

export default function StudentTaskProgressPanel({ topicId }) {
    const [progress, setProgress] = useState(null);
    const [values, setValues] = useState({});
    const [statuses, setStatuses] = useState({});
    const [blockedReasons, setBlockedReasons] = useState({});
    const [loading, setLoading] = useState(true);
    const [busyTaskId, setBusyTaskId] = useState("");
    const [error, setError] = useState("");
    const [message, setMessage] = useState("");

    const loadProgress = useCallback(async () => {
        if (!topicId) return;
        setLoading(true);
        setError("");
        try {
            const response = await progressApi.getProjectProgress(topicId);
            setProgress(unwrap(response));
        } catch (requestError) {
            setError(requestError.response?.data?.message || "Unable to load assigned tasks.");
        } finally {
            setLoading(false);
        }
    }, [topicId]);

    useEffect(() => {
        loadProgress();
    }, [loadProgress]);

    const handleUpdate = async (event, task) => {
        event.preventDefault();
        setBusyTaskId(task.id);
        setError("");
        setMessage("");
        try {
            const completionPercent = Number(values[task.id] ?? task.completionPercent);
            const status = Number(statuses[task.id] ?? 1);
            const blockedReason = (blockedReasons[task.id] ?? "").trim();
            if (status === 5 && !blockedReason)
                throw new Error("Provide a reason before reporting this task as Blocked.");

            await progressApi.updateTaskProgress(task.id, {
                status,
                completionPercent,
                result: task.result ?? null,
                evidenceUrl: task.evidenceUrl ?? null,
                blockedReason: status === 5 ? blockedReason : null,
                rowVersion: task.rowVersion,
            });
            setMessage("Task progress updated.");
            await loadProgress();
        } catch (requestError) {
            setError(requestError.response?.data?.message || "Unable to update task progress.");
        } finally {
            setBusyTaskId("");
        }
    };

    const handleSubmitForReview = async (task) => {
        setBusyTaskId(task.id);
        setError("");
        setMessage("");
        try {
            await progressApi.submitTaskForReview(task.id);
            setMessage("Task submitted to your supervisor for review.");
            await loadProgress();
        } catch (requestError) {
            setError(requestError.response?.data?.message || "Unable to submit this task for review.");
        } finally {
            setBusyTaskId("");
        }
    };

    const tasks = (progress?.milestones ?? []).flatMap((milestone) =>
        (milestone.tasks ?? []).map((task) => ({ ...task, milestoneTitle: milestone.title }))
    );

    return (
        <section style={{ marginTop: 24, background: "#fff", border: "1px solid #e2e8f0", borderRadius: 12, padding: 20 }}>
            <div style={{ display: "flex", justifyContent: "space-between", alignItems: "center", gap: 12, flexWrap: "wrap" }}>
                <div>
                    <h2 style={{ margin: 0, color: "#0f172a", fontSize: 20 }}>Assigned Tasks & Progress</h2>
                    <p style={{ margin: "6px 0 0", color: "#64748b", fontSize: 13 }}>Update tasks assigned to you and submit completed work for supervisor review.</p>
                </div>
                <button type="button" onClick={loadProgress} disabled={loading} style={{ border: "1px solid #cbd5e1", borderRadius: 8, padding: "8px 12px", background: "#fff", cursor: "pointer" }}>Refresh</button>
            </div>

            {error && <p role="alert" style={{ color: "#b91c1c", marginBottom: 8 }}>{error}</p>}
            {message && <p role="status" style={{ color: "#047857", marginBottom: 8 }}>{message}</p>}
            {loading ? <p style={{ color: "#64748b" }}>Loading assigned tasks...</p> : tasks.length === 0 ? (
                <p style={{ color: "#64748b", marginBottom: 0 }}>No tasks have been assigned to you for this project yet.</p>
            ) : (
                <div style={{ display: "grid", gap: 12, marginTop: 16 }}>
                    {tasks.map((task) => {
                        const isCompleted = task.status === 4 || task.status === "Completed";
                        const isBlocked = task.status === 5 || task.status === "Blocked";
                        const isSubmitted = task.status === 2 || task.status === "SubmittedForReview";
                        return (
                            <article key={task.id} style={{ border: "1px solid #e2e8f0", borderRadius: 10, padding: 14 }}>
                                <div style={{ display: "flex", justifyContent: "space-between", alignItems: "flex-start", gap: 12, flexWrap: "wrap" }}>
                                    <div>
                                        <strong style={{ color: "#0f172a" }}>{task.title}</strong>
                                        <div style={{ fontSize: 12, color: "#64748b", marginTop: 4 }}>{task.milestoneTitle} · Due {new Date(task.deadline).toLocaleString()}</div>
                                    </div>
                                    <span style={{ fontSize: 12, padding: "4px 9px", borderRadius: 999, background: isCompleted ? "#dcfce7" : isBlocked ? "#fee2e2" : "#eff6ff", color: isCompleted ? "#166534" : isBlocked ? "#b91c1c" : "#1d4ed8" }}>{statusLabel(task.status)}</span>
                                </div>
                                {task.description && <p style={{ color: "#475569", fontSize: 13 }}>{task.description}</p>}
                                {isBlocked ? (
                                    <p style={{ color: "#b91c1c", fontSize: 13, marginBottom: 0 }}>
                                        Blocked: {task.blockedReason || "No reason was supplied."} Supervisor review is required before this task can return to In Progress.
                                    </p>
                                ) : (
                                <form onSubmit={(event) => handleUpdate(event, task)} style={{ display: "flex", alignItems: "end", gap: 10, flexWrap: "wrap", marginTop: 12 }}>
                                    <label style={{ display: "grid", gap: 5, fontSize: 12, color: "#475569" }}>
                                        Task status
                                        <select value={statuses[task.id] ?? 1} onChange={(event) => setStatuses((current) => ({ ...current, [task.id]: event.target.value }))} disabled={isCompleted || isSubmitted || busyTaskId === task.id} style={{ border: "1px solid #cbd5e1", borderRadius: 7, padding: "8px 10px" }}>
                                            <option value="1">In Progress</option>
                                            <option value="5">Blocked</option>
                                        </select>
                                    </label>
                                    {Number(statuses[task.id] ?? 1) === 5 && (
                                        <label style={{ display: "grid", gap: 5, fontSize: 12, color: "#475569", minWidth: 220 }}>
                                            Reason for blocking
                                            <input value={blockedReasons[task.id] ?? ""} onChange={(event) => setBlockedReasons((current) => ({ ...current, [task.id]: event.target.value }))} maxLength={1000} required style={{ border: "1px solid #cbd5e1", borderRadius: 7, padding: "8px 10px" }} />
                                        </label>
                                    )}
                                    <label style={{ display: "grid", gap: 5, fontSize: 12, color: "#475569" }}>
                                        Completion (%)
                                        <input type="number" min="0" max="100" step="1" required disabled={isCompleted || isSubmitted || busyTaskId === task.id} value={values[task.id] ?? task.completionPercent} onChange={(event) => setValues((current) => ({ ...current, [task.id]: event.target.value }))} style={{ width: 120, border: "1px solid #cbd5e1", borderRadius: 7, padding: "8px 10px" }} />
                                    </label>
                                    <button type="submit" disabled={isCompleted || isSubmitted || busyTaskId === task.id} style={{ border: 0, borderRadius: 7, padding: "9px 13px", background: "#1d4ed8", color: "#fff", cursor: "pointer" }}>{busyTaskId === task.id ? "Saving..." : "Save progress"}</button>
                                    {Number(values[task.id] ?? task.completionPercent) >= 100 && !isCompleted && !isBlocked && !isSubmitted && (
                                        <button type="button" onClick={() => handleSubmitForReview(task)} disabled={busyTaskId === task.id} style={{ border: 0, borderRadius: 7, padding: "9px 13px", background: "#047857", color: "#fff", cursor: "pointer" }}>Submit for review</button>
                                    )}
                                </form>
                                )}
                                {task.isOverdue && <p style={{ color: "#b91c1c", fontSize: 12, marginBottom: 0 }}>This task is overdue. Contact your supervisor if the deadline needs to be adjusted.</p>}
                            </article>
                        );
                    })}
                </div>
            )}
        </section>
    );
}
