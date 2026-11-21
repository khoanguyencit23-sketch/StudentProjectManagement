import { useCallback, useEffect, useState } from "react";
import { progressApi } from "../../../services/api";
import "./TaskProgressPanel.css";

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
            const taskValues = values[task.id] ?? {};
            const completionPercent = Number(taskValues.completionPercent ?? task.completionPercent);
            const status = Number(taskValues.status ?? task.status);
            const blockedReason = (taskValues.blockedReason ?? task.blockedReason ?? "").trim();
            if (status === 5 && !blockedReason) throw new Error("Enter a reason before marking this task as Blocked.");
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
        <section className="task-progress-panel">
            <div className="task-progress-panel__header">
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
                            <article key={task.id} className="task-progress-panel__task">
                                <div style={{ display: "flex", justifyContent: "space-between", alignItems: "flex-start", gap: 12, flexWrap: "wrap" }}>
                                    <div>
                                        <strong style={{ color: "#0f172a" }}>{task.title}</strong>
                                        <div style={{ fontSize: 12, color: "#64748b", marginTop: 4 }}>{task.milestoneTitle} · Due {new Date(task.deadline).toLocaleString()}</div>
                                    </div>
                                    <span style={{ fontSize: 12, padding: "4px 9px", borderRadius: 999, background: isCompleted ? "#dcfce7" : isBlocked ? "#fee2e2" : "#eff6ff", color: isCompleted ? "#166534" : isBlocked ? "#b91c1c" : "#1d4ed8" }}>{statusLabel(task.status)}</span>
                                </div>
                                {task.description && <p style={{ color: "#475569", fontSize: 13 }}>{task.description}</p>}
                                <form onSubmit={(event) => handleUpdate(event, task)} style={{ display: "flex", alignItems: "end", gap: 10, flexWrap: "wrap", marginTop: 12 }}>
                                    <label style={{ display: "grid", gap: 5, fontSize: 12, color: "#475569" }}>
                                        Completion (%)
                                        <input type="number" min="0" max="100" step="1" required disabled={isCompleted || isSubmitted || busyTaskId === task.id} value={values[task.id]?.completionPercent ?? task.completionPercent} onChange={(event) => setValues((current) => ({ ...current, [task.id]: { ...current[task.id], completionPercent: event.target.value } }))} style={{ width: 120, border: "1px solid #cbd5e1", borderRadius: 7, padding: "8px 10px" }} />
                                    </label>
                                    <label>
                                        Workflow status
                                        <select disabled={isCompleted || isSubmitted || busyTaskId === task.id} value={values[task.id]?.status ?? task.status} onChange={(event) => setValues((current) => ({ ...current, [task.id]: { ...current[task.id], status: event.target.value } }))}>
                                            <option value={0}>To do</option><option value={1}>In progress</option><option value={3}>Revision required</option><option value={5}>Blocked</option>
                                        </select>
                                    </label>
                                    {(Number(values[task.id]?.status ?? task.status) === 5) && (
                                        <label>
                                            Blocked reason
                                            <input maxLength={1000} required value={values[task.id]?.blockedReason ?? task.blockedReason ?? ""} onChange={(event) => setValues((current) => ({ ...current, [task.id]: { ...current[task.id], blockedReason: event.target.value } }))} />
                                        </label>
                                    )}
                                    <button type="submit" className="task-progress-panel__primary" disabled={isCompleted || isSubmitted || busyTaskId === task.id}>{busyTaskId === task.id ? "Saving..." : "Save progress"}</button>
                                    {Number(values[task.id]?.completionPercent ?? task.completionPercent) >= 100 && !isCompleted && !isBlocked && !isSubmitted && (
                                        <button type="button" className="task-progress-panel__success" onClick={() => handleSubmitForReview(task)} disabled={busyTaskId === task.id}>Submit for review</button>
                                    )}
                                </form>
                                {task.isOverdue && <p style={{ color: "#b91c1c", fontSize: 12, marginBottom: 0 }}>This task is overdue. Contact your supervisor if the deadline needs to be adjusted.</p>}
                            </article>
                        );
                    })}
                </div>
            )}
        </section>
    );
}
