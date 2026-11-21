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
    const [isAssigneeDropdownOpen, setIsAssigneeDropdownOpen] = useState(false);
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
    const selectedStudents = students.filter((student) =>
        assigneeIds.some((id) => normalizeId(id) === normalizeId(student.studentId))
    );
    const handleAssigneeToggle = (studentId) => {
        setAssigneeIds((current) => {
            const alreadySelected = current.some((id) => normalizeId(id) === normalizeId(studentId));
            const next = alreadySelected
                ? current.filter((id) => normalizeId(id) !== normalizeId(studentId))
                : [...current, studentId];

            setMainAssigneeId((currentMain) => {
                if (next.some((id) => normalizeId(id) === normalizeId(currentMain))) return currentMain;
                return next[0] || "";
            });
            return next;
        });
    };

    return (
        <section className="task-progress-panel">
            <div className="task-progress-panel__header">
                <div>
                    <h2 style={{ margin: 0, color: "#0f172a", fontSize: 20 }}>Task & Progress Management</h2>
                    <p style={{ margin: "6px 0 0", color: "#64748b", fontSize: 13 }}>Assign work to approved team members, monitor progress and review submitted tasks.</p>
                </div>
                <button type="button" onClick={loadData} disabled={loading} style={{ border: "1px solid #cbd5e1", borderRadius: 8, padding: "8px 12px", background: "#fff", cursor: "pointer" }}>Refresh</button>
            </div>

            {error && <p role="alert" className="task-progress-panel__message task-progress-panel__error">{error}</p>}
            {message && <p role="status" className="task-progress-panel__message task-progress-panel__success-message">{message}</p>}
            {!loading && students.length === 0 && (
                <div className="task-progress-panel__alert" role="status">
                    <span className="task-progress-panel__alert-icon" aria-hidden="true">i</span>
                    <div>
                        <strong>No approved students for this Topic</strong>
                        <p>
                            Approve a student in Topic → Applications before assigning tasks.
                            {registrationCounts.pending > 0 ? ` ${registrationCounts.pending} registration(s) are still pending.` : ""}
                        </p>
                    </div>
                </div>
            )}

            <form onSubmit={handleCreateTask} className="task-progress-panel__form">
                <div className="task-progress-panel__form-row task-progress-panel__form-row--three">
                    <label className="task-progress-panel__field">
                        Milestone
                        <select value={milestoneId} onChange={(event) => setMilestoneId(event.target.value)} required>
                            <option value="">Select milestone</option>
                            {milestones.map((item) => <option key={item.id} value={item.id}>{item.title}</option>)}
                        </select>
                    </label>
                    <label className="task-progress-panel__field">
                        Task title
                        <input value={title} onChange={(event) => setTitle(event.target.value)} maxLength={250} required placeholder="Enter task title" />
                    </label>
                    <label className="task-progress-panel__field">
                        Deadline
                        <input type="datetime-local" value={deadline} onChange={(event) => setDeadline(event.target.value)} required />
                    </label>
                </div>

                <div className="task-progress-panel__form-row task-progress-panel__form-row--two">
                    <div className="task-progress-panel__field task-progress-panel__assignee-field">
                        <span>Approved students</span>
                        <div className="task-progress-panel__multi-select">
                            <button
                                type="button"
                                className="task-progress-panel__multi-select-trigger"
                                disabled={loading || students.length === 0}
                                aria-expanded={isAssigneeDropdownOpen}
                                aria-haspopup="true"
                                onClick={() => setIsAssigneeDropdownOpen((isOpen) => !isOpen)}
                            >
                                <span className={selectedStudents.length ? "task-progress-panel__multi-select-value" : "task-progress-panel__multi-select-placeholder"}>
                                    {selectedStudents.length
                                        ? selectedStudents.length === 1
                                            ? (selectedStudents[0].studentName || selectedStudents[0].studentEmail || "1 student selected")
                                            : `${selectedStudents.length} students selected`
                                        : "Select approved students"}
                                </span>
                                <span className="task-progress-panel__multi-select-chevron" aria-hidden="true">▾</span>
                            </button>
                            {isAssigneeDropdownOpen && students.length > 0 && (
                                <div className="task-progress-panel__multi-select-menu">
                                    <div className="task-progress-panel__multi-select-menu-heading">
                                        <strong>Select project members</strong>
                                        <span>{selectedStudents.length} of {students.length} selected</span>
                                    </div>
                                    <div className="task-progress-panel__multi-select-options">
                                        {students.map((student) => {
                                            const selected = assigneeIds.some((id) => normalizeId(id) === normalizeId(student.studentId));
                                            return (
                                                <label key={student.studentId} className="task-progress-panel__multi-select-option">
                                                    <input
                                                        type="checkbox"
                                                        checked={selected}
                                                        onChange={() => handleAssigneeToggle(student.studentId)}
                                                    />
                                                    <span>
                                                        <strong>{student.studentName || student.studentEmail || student.studentId}</strong>
                                                        {student.studentEmail && student.studentName && <small>{student.studentEmail}</small>}
                                                    </span>
                                                </label>
                                            );
                                        })}
                                    </div>
                                    <div className="task-progress-panel__multi-select-footer">
                                        <button type="button" onClick={() => setIsAssigneeDropdownOpen(false)}>Done</button>
                                        <button type="button" onClick={() => { setAssigneeIds([]); setMainAssigneeId(""); }}>Clear selection</button>
                                    </div>
                                </div>
                            )}
                        </div>
                    </div>

                    <label className="task-progress-panel__field">
                        Main assignee
                        <select value={mainAssigneeId} onChange={(event) => setMainAssigneeId(event.target.value)} required disabled={selectedStudents.length === 0}>
                            <option value="">Select main assignee</option>
                            {selectedStudents.map((student) => <option key={student.studentId} value={student.studentId}>{student.studentName || student.studentEmail || student.studentId}</option>)}
                        </select>
                    </label>
                </div>

                <label className="task-progress-panel__field task-progress-panel__field--full">
                    Description
                    <textarea value={description} onChange={(event) => setDescription(event.target.value)} maxLength={2000} rows={1} placeholder="Add task requirements or instructions" />
                </label>

                <div className="task-progress-panel__form-footer">
                    <span>Select project members, then choose exactly one main assignee.</span>
                    <button type="submit" className="task-progress-panel__create-button" disabled={saving || !milestones.length || !students.length}>
                        {saving ? "Creating..." : "Create task"}
                    </button>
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
