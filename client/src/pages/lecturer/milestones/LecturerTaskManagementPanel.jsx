import { useCallback, useEffect, useState } from "react";
import { progressApi, topicApi } from "../../../services/api";

const unwrap = (response) => response?.data?.data ?? response?.data ?? null;
const statusLabel = (status) => ({
    0: "To do", 1: "In progress", 2: "Submitted for review",
    3: "Revision required", 4: "Completed", 5: "Blocked", 6: "Overdue", 7: "Uncomplete",
    ToDo: "To do", InProgress: "In progress", SubmittedForReview: "Submitted for review",
    RevisionRequired: "Revision required", Completed: "Completed", Blocked: "Blocked", Overdue: "Overdue", Uncomplete: "Uncomplete",
}[status] ?? String(status));

export default function LecturerTaskManagementPanel({ topicId, milestones = [] }) {
    const [progress, setProgress] = useState(null);
    const [students, setStudents] = useState([]);
    const [milestoneId, setMilestoneId] = useState("");
    const [title, setTitle] = useState("");
    const [description, setDescription] = useState("");
    const [deadline, setDeadline] = useState("");
    const [assigneeId, setAssigneeId] = useState("");
    const [weight, setWeight] = useState("");
    const [loading, setLoading] = useState(false);
    const [saving, setSaving] = useState(false);
    const [busyTaskId, setBusyTaskId] = useState("");
    const [error, setError] = useState("");
    const [message, setMessage] = useState("");

    useEffect(() => {
        if (!milestoneId && milestones.length > 0) setMilestoneId(milestones[0].id);
    }, [milestones, milestoneId]);

    const loadData = useCallback(async () => {
        if (!topicId) return;
        setLoading(true);
        setError("");
        try {
            const [progressResponse, registrationResponse] = await Promise.all([
                progressApi.getProjectProgress(topicId),
                topicApi.getRegistrations(topicId),
            ]);
            setProgress(unwrap(progressResponse));
            const registrations = unwrap(registrationResponse) ?? [];
            setStudents(registrations.filter((item) => item.status === 1 || item.status === "Approved"));
        } catch (requestError) {
            setError(requestError.response?.data?.message || "Unable to load project tasks.");
        } finally {
            setLoading(false);
        }
    }, [topicId]);

    useEffect(() => {
        loadData();
    }, [loadData]);

    const handleCreateTask = async (event) => {
        event.preventDefault();
        setSaving(true);
        setError("");
        setMessage("");
        try {
            if (!milestoneId) throw new Error("Create a milestone before adding tasks.");
            if (!assigneeId) throw new Error("Select one approved project member.");
            await progressApi.createTask(milestoneId, {
                title: title.trim(),
                description: description.trim() || null,
                deadline: new Date(deadline).toISOString(),
                weight: weight.trim() ? Number(weight) : null,
                assignees: [{ studentId: assigneeId, isMainAssignee: true }],
            });
            setTitle("");
            setDescription("");
            setDeadline("");
            setAssigneeId("");
            setWeight("");
            setMessage("Task created and assigned.");
            await loadData();
        } catch (requestError) {
            setError(requestError.response?.data?.message || requestError.message || "Unable to create task.");
        } finally {
            setSaving(false);
        }
    };

    const handleReview = async (task, approve) => {
        const comment = approve ? "" : window.prompt("Enter a revision comment for the student:");
        if (!approve && !comment?.trim()) return;
        setBusyTaskId(task.id);
        setError("");
        setMessage("");
        try {
            await progressApi.reviewTask(task.id, { approve, comment: comment?.trim() || null });
            setMessage(approve ? "Task marked as completed." : "Revision requested and feedback recorded.");
            await loadData();
        } catch (requestError) {
            setError(requestError.response?.data?.message || "Unable to review task.");
        } finally {
            setBusyTaskId("");
        }
    };

    const handleMarkUncomplete = async (task) => {
        const reason = window.prompt("Why is this task Uncomplete? The reason is required.");
        if (!reason || !reason.trim()) return;
        setBusyTaskId(task.id);
        setError("");
        setMessage("");
        try {
            await progressApi.markTaskUncomplete(task.id, { reason: reason.trim() });
            setMessage("Task marked Uncomplete.");
            await loadData();
        } catch (requestError) {
            setError(requestError.response?.data?.message || "Unable to mark task Uncomplete.");
        } finally {
            setBusyTaskId("");
        }
    };

    const handleUnblock = async (task) => {
        setBusyTaskId(task.id);
        setError("");
        setMessage("");
        try {
            await progressApi.unblockTask(task.id);
            setMessage("Blocked task reopened as In Progress.");
            await loadData();
        } catch (requestError) {
            setError(requestError.response?.data?.message || "Unable to reopen blocked task.");
        } finally {
            setBusyTaskId("");
        }
    };

    const tasks = progress?.milestones ?? [];

    return (
        <section style={{ marginTop: 24, background: "#fff", border: "1px solid #e2e8f0", borderRadius: 12, padding: 20 }}>
            <div style={{ display: "flex", justifyContent: "space-between", alignItems: "center", gap: 12, flexWrap: "wrap" }}>
                <div>
                    <h2 style={{ margin: 0, color: "#0f172a", fontSize: 20 }}>Task & Progress Management</h2>
                    <p style={{ margin: "6px 0 0", color: "#64748b", fontSize: 13 }}>Assign work, monitor weighted progress, reopen blocked tasks and record Uncomplete decisions.</p>
                </div>
                <button type="button" onClick={loadData} disabled={loading} style={{ border: "1px solid #cbd5e1", borderRadius: 8, padding: "8px 12px", background: "#fff", cursor: "pointer" }}>Refresh</button>
            </div>

            {error && <p role="alert" style={{ color: "#b91c1c" }}>{error}</p>}
            {message && <p role="status" style={{ color: "#047857" }}>{message}</p>}

            <form onSubmit={handleCreateTask} style={{ display: "grid", gridTemplateColumns: "repeat(auto-fit, minmax(180px, 1fr))", gap: 10, padding: 14, background: "#f8fafc", borderRadius: 10, marginTop: 14 }}>
                <label style={{ display: "grid", gap: 5, fontSize: 12, color: "#475569" }}>
                    Milestone
                    <select value={milestoneId} onChange={(event) => setMilestoneId(event.target.value)} required style={{ border: "1px solid #cbd5e1", borderRadius: 7, padding: 9, background: "#fff" }}>
                        <option value="">Select milestone</option>
                        {milestones.map((item) => <option key={item.id} value={item.id}>{item.title}</option>)}
                    </select>
                </label>
                <label style={{ display: "grid", gap: 5, fontSize: 12, color: "#475569" }}>
                    Task title
                    <input value={title} onChange={(event) => setTitle(event.target.value)} maxLength={250} required style={{ border: "1px solid #cbd5e1", borderRadius: 7, padding: 9 }} />
                </label>
                <label style={{ display: "grid", gap: 5, fontSize: 12, color: "#475569" }}>
                    Deadline
                    <input type="datetime-local" value={deadline} onChange={(event) => setDeadline(event.target.value)} required style={{ border: "1px solid #cbd5e1", borderRadius: 7, padding: 9 }} />
                </label>
                <label style={{ display: "grid", gap: 5, fontSize: 12, color: "#475569" }}>
                    Task weight (optional)
                    <input type="number" min="0.01" max="1000" step="0.01" value={weight} onChange={(event) => setWeight(event.target.value)} placeholder="Equal weight when blank" style={{ border: "1px solid #cbd5e1", borderRadius: 7, padding: 9 }} />
                </label>
                <label style={{ display: "grid", gap: 5, fontSize: 12, color: "#475569" }}>
                    Approved student (one assignee)
                    <select value={assigneeId} onChange={(event) => setAssigneeId(event.target.value)} required style={{ minHeight: 42, border: "1px solid #cbd5e1", borderRadius: 7, padding: 6, background: "#fff" }}>
                        <option value="">Select one student</option>
                        {students.map((student) => <option key={student.studentId} value={student.studentId}>{student.studentName}</option>)}
                    </select>
                </label>
                <label style={{ display: "grid", gap: 5, fontSize: 12, color: "#475569", gridColumn: "1 / -1" }}>
                    Description
                    <textarea value={description} onChange={(event) => setDescription(event.target.value)} maxLength={2000} rows={2} style={{ border: "1px solid #cbd5e1", borderRadius: 7, padding: 9 }} />
                </label>
                <div style={{ gridColumn: "1 / -1", display: "flex", justifyContent: "space-between", alignItems: "center", gap: 10, flexWrap: "wrap" }}>
                    <span style={{ fontSize: 12, color: "#64748b" }}>Each task has exactly one primary assignee.</span>
                    <button type="submit" disabled={saving || !milestones.length || !students.length} style={{ border: 0, borderRadius: 7, padding: "9px 14px", background: "#1d4ed8", color: "#fff", cursor: "pointer" }}>{saving ? "Creating..." : "Create task"}</button>
                </div>
            </form>

            {!loading && progress && (
                <div style={{ display: "flex", gap: 18, flexWrap: "wrap", marginTop: 12, color: "#334155", fontSize: 13 }}>
                    <span>Weighted group progress: <strong>{progress.completionPercent ?? 0}%</strong></span>
                    <span>Group Completion Score: <strong>{progress.groupCompletionScore ?? 100}/100</strong></span>
                    <span>Uncomplete tasks: <strong>{progress.uncompleteTaskCount ?? 0}</strong></span>
                </div>
            )}
            {loading ? <p style={{ color: "#64748b" }}>Loading tasks...</p> : tasks.length === 0 ? (
                <p style={{ color: "#64748b", marginBottom: 0 }}>No milestones or tasks are available for this project yet.</p>
            ) : (
                <div style={{ display: "grid", gap: 14, marginTop: 16 }}>
                    {tasks.map((milestone) => (
                        <div key={milestone.id}>
                            <h3 style={{ color: "#0f172a", fontSize: 15, margin: "4px 0 8px" }}>{milestone.title} · {milestone.completionPercent ?? 0}%</h3>
                            {(milestone.tasks ?? []).length === 0 ? <p style={{ color: "#94a3b8", fontSize: 13 }}>No tasks in this milestone.</p> : (
                                <div style={{ display: "grid", gap: 8 }}>
                                    {milestone.tasks.map((task) => (
                                        <article key={task.id} style={{ display: "flex", justifyContent: "space-between", alignItems: "center", gap: 12, flexWrap: "wrap", border: "1px solid #e2e8f0", borderRadius: 9, padding: 12 }}>
                                            <div>
                                                <strong style={{ color: "#0f172a" }}>{task.title}</strong>
                                                <div style={{ color: "#64748b", fontSize: 12, marginTop: 4 }}>{statusLabel(task.status)} · {task.completionPercent}% · Weight: {task.weight ?? "Equal"} · {task.assignees?.map((x) => x.studentName).join(", ")}</div>
                                                {task.blockedReason && <div style={{ color: "#b91c1c", fontSize: 12, marginTop: 4 }}>Blocked reason: {task.blockedReason}</div>}
                                                {task.uncompleteReason && <div style={{ color: "#b91c1c", fontSize: 12, marginTop: 4 }}>Uncomplete reason: {task.uncompleteReason}</div>}
                                            </div>
                                            {((task.status === 7 || task.status === "Uncomplete") ? null : (
                                                <button type="button" disabled={busyTaskId === task.id || task.status === 5 || task.status === "Blocked"} onClick={() => handleMarkUncomplete(task)} style={{ border: "1px solid #b91c1c", borderRadius: 7, background: "#fff", color: "#b91c1c", padding: "7px 10px", cursor: "pointer" }}>Mark Uncomplete</button>
                                            ))}
                                            {((task.status === 5 || task.status === "Blocked") ? (
                                                <button type="button" disabled={busyTaskId === task.id} onClick={() => handleUnblock(task)} style={{ border: 0, borderRadius: 7, background: "#1d4ed8", color: "#fff", padding: "7px 10px", cursor: "pointer" }}>Reopen task</button>
                                            ) : null)}
                                            {(task.status === 2 || task.status === "SubmittedForReview") && (
                                                <div style={{ display: "flex", gap: 8 }}>
                                                    <button type="button" disabled={busyTaskId === task.id} onClick={() => handleReview(task, false)} style={{ border: "1px solid #cbd5e1", borderRadius: 7, background: "#fff", padding: "7px 10px", cursor: "pointer" }}>Request revision</button>
                                                    <button type="button" disabled={busyTaskId === task.id} onClick={() => handleReview(task, true)} style={{ border: 0, borderRadius: 7, background: "#047857", color: "#fff", padding: "7px 10px", cursor: "pointer" }}>Approve</button>
                                                </div>
                                            )}
                                        </article>
                                    ))}
                                </div>
                            )}
                        </div>
                    ))}
                </div>
            )}
        </section>
    );
}
