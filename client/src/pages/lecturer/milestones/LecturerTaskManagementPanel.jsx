import { useCallback, useEffect, useState } from "react";
import { progressApi, topicApi } from "../../../services/api";
import "./TaskProgressPanel.css";

const unwrap = (response) => response?.data?.data ?? response?.data ?? null;

const unwrapCollection = (response) => {
    const payload = unwrap(response);
    if (Array.isArray(payload)) return payload;
    if (Array.isArray(payload?.items)) return payload.items;
    if (Array.isArray(payload?.registrations)) return payload.registrations;
    if (Array.isArray(payload?.data)) return payload.data;
    return [];
};

const normalizeRegistration = (item) => ({
    studentId: item.studentId ?? item.StudentId ?? item.student?.id ?? item.Student?.Id ?? "",
    studentName: item.studentName ?? item.StudentName ?? item.student?.fullName ?? item.Student?.FullName ?? item.fullName ?? item.FullName ?? "",
    studentEmail: item.studentEmail ?? item.StudentEmail ?? item.student?.email ?? item.Student?.Email ?? "",
    status: item.status ?? item.Status
});

const isApprovedRegistration = (registration) => {
    const status = registration.status;
    return status === 1 || String(status).trim().toLowerCase() === "approved";
};

const normalizeId = (value) => String(value ?? "").trim().toLowerCase();

const statusLabel = (status) => ({
    0: "To do", 1: "In progress", 2: "Submitted for review",
    3: "Revision required", 4: "Completed", 5: "Blocked", 6: "Overdue",
    ToDo: "To do", InProgress: "In progress", SubmittedForReview: "Submitted for review",
    RevisionRequired: "Revision required", Completed: "Completed", Blocked: "Blocked", Overdue: "Overdue",
}[status] ?? String(status));

export default function LecturerTaskManagementPanel({ topicId, milestones = [] }) {
    const [progress, setProgress] = useState(null);
    const [students, setStudents] = useState([]);
    const [registrationCounts, setRegistrationCounts] = useState({ approved: 0, pending: 0, rejected: 0 });
    const [milestoneId, setMilestoneId] = useState("");
    const [title, setTitle] = useState("");
    const [description, setDescription] = useState("");
    const [deadline, setDeadline] = useState("");
    const [assigneeIds, setAssigneeIds] = useState([]);
    const [mainAssigneeId, setMainAssigneeId] = useState("");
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
            // Load the task progress and topic registrations independently.
            // A failure in one endpoint must not prevent the other result from rendering.
            const [progressResult, registrationResult] = await Promise.allSettled([
                progressApi.getProjectProgress(topicId),
                topicApi.getRegistrations(topicId),
            ]);

            const loadErrors = [];

            if (progressResult.status === "fulfilled") {
                setProgress(unwrap(progressResult.value));
            } else {
                setProgress(null);
                loadErrors.push(
                    progressResult.reason?.response?.data?.message ||
                    "Unable to load project task progress."
                );
            }

            if (registrationResult.status === "fulfilled") {
                const registrations = unwrapCollection(registrationResult.value)
                    .map(normalizeRegistration)
                    .filter((item) => item.studentId);

                const approvedStudents = registrations.filter(isApprovedRegistration);
                setStudents(approvedStudents);
                setRegistrationCounts({
                    approved: approvedStudents.length,
                    pending: registrations.filter((item) => String(item.status).trim().toLowerCase() === "pending" || item.status === 0).length,
                    rejected: registrations.filter((item) => String(item.status).trim().toLowerCase() === "rejected" || item.status === 2).length,
                });

                setAssigneeIds((current) =>
                    current.filter((id) => approvedStudents.some((student) => normalizeId(student.studentId) === normalizeId(id)))
                );
                setMainAssigneeId((current) =>
                    approvedStudents.some((student) => normalizeId(student.studentId) === normalizeId(current)) ? current : ""
                );
            } else {
                setStudents([]);
                setRegistrationCounts({ approved: 0, pending: 0, rejected: 0 });
                loadErrors.push(
                    registrationResult.reason?.response?.data?.message ||
                    "Unable to load approved students for this topic."
                );
            }

            setError(loadErrors.join(" "));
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
            if (assigneeIds.length === 0) throw new Error("Select at least one approved project member.");
            if (!mainAssigneeId || !assigneeIds.includes(mainAssigneeId)) throw new Error("Choose one main assignee from the selected members.");
            await progressApi.createTask(milestoneId, {
                title: title.trim(),
                description: description.trim() || null,
                deadline: new Date(deadline).toISOString(),
                assignees: assigneeIds.map((studentId) => ({ studentId, isMainAssignee: studentId === mainAssigneeId })),
            });
            setTitle("");
            setDescription("");
            setDeadline("");
            setAssigneeIds([]);
            setMainAssigneeId("");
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

    const tasks = progress?.milestones ?? [];

    return (
        <section className="task-progress-panel">
            <div className="task-progress-panel__header">
                <div>
                    <h2 style={{ margin: 0, color: "#0f172a", fontSize: 20 }}>Task & Progress Management</h2>
                    <p style={{ margin: "6px 0 0", color: "#64748b", fontSize: 13 }}>Assign work to approved team members, monitor progress and review submitted tasks.</p>
                </div>
                <button type="button" onClick={loadData} disabled={loading} style={{ border: "1px solid #cbd5e1", borderRadius: 8, padding: "8px 12px", background: "#fff", cursor: "pointer" }}>Refresh</button>
            </div>

            {error && <p role="alert" style={{ color: "#b91c1c" }}>{error}</p>}
            {message && <p role="status" style={{ color: "#047857" }}>{message}</p>}

            <form onSubmit={handleCreateTask} className="task-progress-panel__form">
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
                    Approved students (select multiple)
                    <select multiple value={assigneeIds} disabled={loading || students.length === 0} onChange={(event) => { const selected = Array.from(event.target.selectedOptions, (option) => option.value); setAssigneeIds(selected); setMainAssigneeId((current) => selected.some((id) => normalizeId(id) === normalizeId(current)) ? current : (selected[0] || "")); }}>
                        {students.length === 0
                            ? <option value="" disabled>No approved students found for this topic</option>
                            : students.map((student) => <option key={student.studentId} value={student.studentId}>{student.studentName || student.studentEmail || student.studentId}</option>)}
                    </select>
                    {students.length === 0 && !loading && (
                        <small style={{ color: "#b45309", lineHeight: 1.5 }}>
                            No student has an Approved registration for this Topic. Check Topic → Applications and approve a registration first.
                            {registrationCounts.pending > 0 ? ` ${registrationCounts.pending} registration(s) are still pending.` : ""}
                        </small>
                    )}
                </label>
                <label style={{ display: "grid", gap: 5, fontSize: 12, color: "#475569" }}>
                    Main assignee
                    <select value={mainAssigneeId} onChange={(event) => setMainAssigneeId(event.target.value)} required>
                        <option value="">Select main assignee</option>
                        {students.filter((student) => assigneeIds.some((id) => normalizeId(id) === normalizeId(student.studentId))).map((student) => <option key={student.studentId} value={student.studentId}>{student.studentName || student.studentEmail || student.studentId}</option>)}
                    </select>
                </label>
                <label style={{ display: "grid", gap: 5, fontSize: 12, color: "#475569", gridColumn: "1 / -1" }}>
                    Description
                    <textarea value={description} onChange={(event) => setDescription(event.target.value)} maxLength={2000} rows={2} style={{ border: "1px solid #cbd5e1", borderRadius: 7, padding: 9 }} />
                </label>
                <div style={{ gridColumn: "1 / -1", display: "flex", justifyContent: "space-between", alignItems: "center", gap: 10, flexWrap: "wrap" }}>
                    <span style={{ fontSize: 12, color: "#64748b" }}>
                        {students.length > 0
                            ? `${registrationCounts.approved} approved student(s) available. Select members and choose exactly one main assignee.`
                            : "Task assignment is disabled until at least one student is approved for this Topic."}
                    </span>
                    <button type="submit" disabled={saving || !milestones.length || !students.length} style={{ border: 0, borderRadius: 7, padding: "9px 14px", background: "#1d4ed8", color: "#fff", cursor: "pointer" }}>{saving ? "Creating..." : "Create task"}</button>
                </div>
            </form>

            {loading ? <p style={{ color: "#64748b" }}>Loading tasks...</p> : tasks.length === 0 ? (
                <p style={{ color: "#64748b", marginBottom: 0 }}>No milestones or tasks are available for this project yet.</p>
            ) : (
                <div style={{ display: "grid", gap: 14, marginTop: 16 }}>
                    {tasks.map((milestone) => (
                        <div key={milestone.id} className="task-progress-panel__group">
                            <h3 style={{ color: "#0f172a", fontSize: 15, margin: "4px 0 8px" }}>{milestone.title} · {milestone.completionPercent ?? 0}%</h3>
                            {(milestone.tasks ?? []).length === 0 ? <p style={{ color: "#94a3b8", fontSize: 13 }}>No tasks in this milestone.</p> : (
                                <div style={{ display: "grid", gap: 8 }}>
                                    {milestone.tasks.map((task) => (
                                        <article key={task.id} className="task-progress-panel__task" style={{ display: "flex", justifyContent: "space-between", alignItems: "center", gap: 12, flexWrap: "wrap" }}>
                                            <div>
                                                <strong style={{ color: "#0f172a" }}>{task.title}</strong>
                                                <div style={{ color: "#64748b", fontSize: 12, marginTop: 4 }}>{statusLabel(task.status)} · {task.completionPercent}% · {task.assignees?.map((x) => x.studentName).join(", ")}</div>
                                            </div>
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
