import { useCallback, useEffect, useState } from "react";
import { Activity, AlertCircle, CalendarClock, CheckCircle2, CircleHelp, ClipboardList, Clock3, History, Info, MessageSquare, Pencil, RefreshCw, ShieldCheck, UserRound, Users } from "lucide-react";
import { progressApi, topicApi } from "../../../services/api";
import "./TaskProgressPanel.css";

const unwrap = (response) => response?.data?.data ?? response?.data ?? null;
const unwrapCollection = (response) => {
    const payload = unwrap(response);
    if (Array.isArray(payload)) return payload;
    if (Array.isArray(payload?.items)) return payload.items;
    if (Array.isArray(payload?.registrations)) return payload.registrations;
    return [];
};
const statusLabel = (status) => ({
    0: "To do", 1: "In progress", 2: "Completed", 3: "Uncomplete", 4: "Blocked",
    ToDo: "To do", InProgress: "In progress", Completed: "Completed", Uncomplete: "Uncomplete", Blocked: "Blocked",
}[status] ?? String(status));
const isCompleted = (status) => status === 2 || status === "Completed";
const isUncomplete = (status) => status === 3 || status === "Uncomplete";
const milestoneStatusLabel = (status) => ({ 0: "Planned", 1: "In progress", 2: "Completed" }[status] || String(status ?? "Planned"));
const toLocalDateTime = (value) => {
    const date = new Date(value);
    if (Number.isNaN(date.getTime())) return "";
    return new Date(date.getTime() - date.getTimezoneOffset() * 60000).toISOString().slice(0, 16);
};

export default function LecturerTaskManagementPanel({ topicId }) {
    const [progress, setProgress] = useState(null);
    const [contributions, setContributions] = useState([]);
    const [history, setHistory] = useState([]);
    const [feedbackByTask, setFeedbackByTask] = useState({});
    const [feedbackInputs, setFeedbackInputs] = useState({});
    const [students, setStudents] = useState([]);
    const [assigneeChoices, setAssigneeChoices] = useState({});
    const [editingTaskId, setEditingTaskId] = useState("");
    const [taskEdits, setTaskEdits] = useState({});
    const [loading, setLoading] = useState(false);
    const [busyTaskId, setBusyTaskId] = useState("");
    const [error, setError] = useState("");
    const [message, setMessage] = useState("");

    const loadData = useCallback(async () => {
        if (!topicId) return;
        setLoading(true);
        setError("");
        try {
            const [progressResult, registrationsResult, contributionsResult, historyResult] = await Promise.allSettled([
                progressApi.getProjectProgress(topicId),
                topicApi.getRegistrations(topicId),
                progressApi.getContributions(topicId),
                progressApi.getProgressHistory(topicId),
            ]);
            if (progressResult.status === "fulfilled") {
                const progressPayload = unwrap(progressResult.value);
                setProgress(progressPayload);
                const projectTasks = (progressPayload?.milestones ?? []).flatMap((milestone) => milestone.tasks ?? []);
                const feedbackResults = await Promise.allSettled(projectTasks.map((task) => progressApi.getFeedback(task.id)));
                const feedbackMap = {};
                feedbackResults.forEach((result, index) => {
                    if (result.status === "fulfilled") feedbackMap[projectTasks[index].id] = unwrapCollection(result.value);
                });
                setFeedbackByTask(feedbackMap);
            } else throw progressResult.reason;
            if (contributionsResult.status === "fulfilled") setContributions(unwrapCollection(contributionsResult.value));
            else setContributions([]);
            if (historyResult.status === "fulfilled") setHistory(unwrapCollection(historyResult.value));
            else setHistory([]);
            if (registrationsResult.status === "fulfilled") {
                const approved = unwrapCollection(registrationsResult.value)
                    .filter((x) => x.studentId && (x.status === 1 || String(x.status).toLowerCase() === "approved"))
                    .map((x) => ({ studentId: x.studentId, name: x.studentName || x.student?.fullName || x.fullName || x.studentEmail || x.studentId }));
                setStudents(approved);
            } else setStudents([]);
        } catch (requestError) {
            setError(requestError.response?.data?.message || "Unable to load project progress.");
        } finally {
            setLoading(false);
        }
    }, [topicId]);

    useEffect(() => { loadData(); }, [loadData]);

    const runAction = async (task, action, successMessage) => {
        setBusyTaskId(task.id);
        setError("");
        setMessage("");
        try {
            await action();
            setMessage(successMessage);
            await loadData();
            return true;
        } catch (requestError) {
            setError(requestError.response?.data?.message || requestError.message || "Unable to update task.");
            return false;
        } finally {
            setBusyTaskId("");
        }
    };

    const beginEditTask = (task) => {
        setEditingTaskId(task.id);
        setTaskEdits((current) => ({
            ...current,
            [task.id]: {
                title: task.title ?? "",
                description: task.description ?? "",
                deadline: toLocalDateTime(task.deadline),
            },
        }));
    };

    const handleSaveTask = async (event, task) => {
        event.preventDefault();
        const values = taskEdits[task.id] ?? {};
        if (!values.title?.trim() || !values.deadline) {
            setError("Task title and deadline are required.");
            return;
        }
        const succeeded = await runAction(task,
            () => progressApi.updateTask(task.id, {
                title: values.title.trim(),
                description: values.description?.trim() || null,
                deadline: new Date(values.deadline).toISOString(),
                rowVersion: task.rowVersion,
            }),
            "Task details updated.");
        if (succeeded) setEditingTaskId("");
    };

    const handleUncomplete = (task) => {
        const reason = window.prompt("Enter the reason this task is Uncomplete:");
        if (!reason?.trim()) return;
        return runAction(task,
            () => progressApi.markTaskUncomplete(task.id, { reason: reason.trim(), rowVersion: task.rowVersion }),
            "Task marked as Uncomplete. Group score has been recalculated.");
    };

    const handleReassign = (task) => {
        const studentId = assigneeChoices[task.id];
        if (!studentId) {
            setError("Choose an approved member before changing the assignee.");
            return;
        }
        return runAction(task,
            () => progressApi.reassignTask(task.id, { studentId, rowVersion: task.rowVersion }),
            "Task assignee updated.");
    };

    const handleUnblock = (task) => runAction(task,
        () => progressApi.unblockTask(task.id, { rowVersion: task.rowVersion }),
        "Task is approved to resume. Its status is now In progress.");

    const handleSendFeedback = (task) => {
        const content = (feedbackInputs[task.id] ?? "").trim();
        if (!content) return;
        return runAction(task,
            () => progressApi.addFeedback(task.id, { content }),
            "Supervisor feedback sent to the assigned member.");
    };

    const handleCompleteMilestone = (milestone) => {
        if (!(milestone.tasks ?? []).length || milestone.tasks.some((task) => !isCompleted(task.status))) return;
        setBusyTaskId(milestone.id);
        setError("");
        setMessage("");
        progressApi.completeMilestone(milestone.id)
            .then(async () => { setMessage("Milestone explicitly confirmed as Completed."); await loadData(); })
            .catch((requestError) => setError(requestError.response?.data?.message || "Unable to confirm milestone."))
            .finally(() => setBusyTaskId(""));
    };

    const taskGroups = progress?.milestones ?? [];
    const completionPercent = Math.max(0, Math.min(100, Number(progress?.completionPercent ?? 0)));

    const statusClass = (status) => {
        const value = typeof status === "string" ? status.toLowerCase() : Number(status);
        if (value === 2 || value === "completed") return "completed";
        if (value === 3 || value === "uncomplete") return "uncomplete";
        if (value === 4 || value === "blocked") return "blocked";
        if (value === 1 || value === "inprogress") return "in-progress";
        if (value === 0 || value === "todo") return "to-do";
        return "to-do";
    };
    const formatDate = (value) => value ? new Date(value).toLocaleString() : "Not set";

    return (
        <section className="task-progress-panel" aria-labelledby="task-progress-title">
            <header className="task-progress-panel__header">
                <div className="task-progress-panel__heading-group">
                    <span className="task-progress-panel__eyebrow">PROJECT WORKFLOW</span>
                    <h2 id="task-progress-title">Task &amp; Progress Management</h2>
                    <p>Monitor member contributions, review task status, and manage project progress.</p>
                </div>
                <button type="button" className="task-progress-panel__refresh" onClick={loadData} disabled={loading}>
                    <RefreshCw size={15} className={loading ? "task-progress-panel__spin" : ""} />
                    Refresh
                </button>
            </header>

            {error && (
                <div role="alert" className="task-progress-panel__notice task-progress-panel__notice--error">
                    <AlertCircle size={18} />
                    <div><strong>Unable to complete this action</strong><span>{error}</span></div>
                </div>
            )}
            {message && (
                <div role="status" className="task-progress-panel__notice task-progress-panel__notice--success">
                    <CheckCircle2 size={18} />
                    <span>{message}</span>
                </div>
            )}

            {progress && (
                <>
                    <div className="task-progress-panel__summary-grid">
                        <article className="task-progress-panel__summary-card">
                            <span className="task-progress-panel__summary-icon task-progress-panel__summary-icon--blue"><Activity size={19} /></span>
                            <div><span>Overall progress</span><strong>{completionPercent}%</strong></div>
                        </article>
                        <article className="task-progress-panel__summary-card">
                            <span className="task-progress-panel__summary-icon task-progress-panel__summary-icon--green"><CheckCircle2 size={19} /></span>
                            <div><span>Completed tasks</span><strong>{progress.completedTasks ?? 0}<small> / {progress.totalTasks ?? 0}</small></strong></div>
                        </article>
                        <article className="task-progress-panel__summary-card">
                            <span className="task-progress-panel__summary-icon task-progress-panel__summary-icon--amber"><AlertCircle size={19} /></span>
                            <div><span>Uncomplete tasks</span><strong>{progress.uncompleteTasks ?? 0}</strong></div>
                        </article>
                        <article className="task-progress-panel__summary-card">
                            <span className="task-progress-panel__summary-icon task-progress-panel__summary-icon--red"><Clock3 size={19} /></span>
                            <div><span>Overdue tasks</span><strong>{progress.overdueTasks ?? 0}</strong></div>
                        </article>
                    </div>

                    <div className="task-progress-panel__overall-progress">
                        <div className="task-progress-panel__overall-progress-heading">
                            <div><strong>Project completion</strong><span>Based on the completion of assigned tasks</span></div>
                            <strong>{completionPercent}%</strong>
                        </div>
                        <div className="task-progress-panel__progress-track" role="progressbar" aria-valuenow={completionPercent} aria-valuemin={0} aria-valuemax={100} aria-label="Project completion">
                            <span style={{ width: `${completionPercent}%` }} />
                        </div>
                        <div className="task-progress-panel__score-line">
                            <span>Group completion score</span>
                            <strong>{progress.groupCompletionScore ?? 100}/100</strong>
                        </div>
                    </div>
                </>
            )}

            {progress?.members?.length > 0 && (
                <details className="task-progress-panel__details" open>
                    <summary><span><Users size={17} /> Member progress &amp; contribution</span><span className="task-progress-panel__details-count">{progress.members.length} members</span></summary>
                    <div className="task-progress-panel__table-wrap">
                        <table className="task-progress-panel__table">
                            <thead><tr>
                                <th>Member</th><th>Assigned</th><th>Completed</th><th>Uncomplete</th><th>Progress</th><th>Base contribution</th>
                            </tr></thead>
                            <tbody>{progress.members.map((member) => {
                                const contribution = contributions.find((item) => String(item.studentId).toLowerCase() === String(member.studentId).toLowerCase());
                                return <tr key={member.studentId}>
                                    <td><span className="task-progress-panel__member-name"><UserRound size={15} />{member.studentName}</span></td>
                                    <td>{member.assignedTaskCount}</td>
                                    <td>{member.completedTaskCount}</td>
                                    <td>{member.uncompleteTaskCount}</td>
                                    <td><span className="task-progress-panel__member-progress">{member.completionPercent}%</span></td>
                                    <td>{contribution ? `${contribution.baseContributionPercent}%` : "—"}{contribution?.individualPenaltyPendingConfiguration ? <small className="task-progress-panel__pending-note">Penalty rule pending</small> : null}</td>
                                </tr>;
                            })}</tbody>
                        </table>
                    </div>
                    <p className="task-progress-panel__footnote"><CircleHelp size={13} /> Contribution is the equal base share. Individual penalty is not calculated until its rate is formally configured.</p>
                </details>
            )}

            <div className="task-progress-panel__role-note">
                <span className="task-progress-panel__role-note-icon"><Info size={18} /></span>
                <div>
                    <strong>Task creation is handled by the Group Leader</strong>
                    <p>The Group Leader creates unassigned tasks for approved members to select. As the assigned Supervisor, you can monitor progress, edit task details, reassign work, send feedback, and record Uncomplete decisions.</p>
                </div>
            </div>

            <section className="task-progress-panel__task-list-section" aria-labelledby="task-list-title">
                <div className="task-progress-panel__section-heading task-progress-panel__section-heading--list">
                    <div className="task-progress-panel__section-icon"><CheckCircle2 size={18} /></div>
                    <div><h3 id="task-list-title">Milestone tasks</h3><p>Review task status, assignment, deadlines and student feedback.</p></div>
                </div>
                {loading ? <div className="task-progress-panel__empty"><RefreshCw size={18} className="task-progress-panel__spin" />Loading project tasks...</div> : taskGroups.length === 0 ? (
                    <div className="task-progress-panel__empty"><ClipboardList size={24} /><strong>No tasks available yet</strong><span>Ask the Group Leader to create tasks for this project.</span></div>
                ) : (
                    <div className="task-progress-panel__list">
                        {taskGroups.map((milestone) => {
                            const tasks = milestone.tasks ?? [];
                            const canConfirm = tasks.length > 0 && tasks.every((task) => isCompleted(task.status));
                            return (
                                <article key={milestone.id} className="task-progress-panel__milestone">
                                    <header className="task-progress-panel__milestone-header">
                                        <div className="task-progress-panel__milestone-title-wrap">
                                            <span className="task-progress-panel__milestone-kicker">MILESTONE</span>
                                            <h4>{milestone.title}</h4>
                                            <span className={`task-progress-panel__status task-progress-panel__status--${String(milestone.status).toLowerCase()}`}>{milestoneStatusLabel(milestone.status)}</span>
                                        </div>
                                        <div className="task-progress-panel__milestone-progress">
                                            <strong>{milestone.completionPercent ?? 0}%</strong>
                                            <span>{tasks.filter((task) => isCompleted(task.status)).length} of {tasks.length} completed</span>
                                            <div className="task-progress-panel__progress-track"><span style={{ width: `${Math.max(0, Math.min(100, Number(milestone.completionPercent ?? 0)))}%` }} /></div>
                                        </div>
                                        {milestone.status !== 2 && milestone.status !== "Completed" && (
                                            <button type="button" className="task-progress-panel__confirm-button" disabled={!canConfirm || busyTaskId === milestone.id} onClick={() => handleCompleteMilestone(milestone)}>
                                                <ShieldCheck size={15} /> Confirm completed
                                            </button>
                                        )}
                                    </header>

                                    {tasks.length === 0 ? <div className="task-progress-panel__milestone-empty">No tasks have been added to this milestone.</div> : (
                                        <div className="task-progress-panel__task-list">
                                            {tasks.map((task) => (
                                                <article key={task.id} className="task-progress-panel__task-card">
                                                    <div className="task-progress-panel__task-main">
                                                        <div className="task-progress-panel__task-title-row">
                                                            <h5>{task.title}</h5>
                                                            <span className={`task-progress-panel__status task-progress-panel__status--${statusClass(task.status)}`}>{statusLabel(task.status)}</span>
                                                        </div>
                                                        {task.description && <p className="task-progress-panel__task-description">{task.description}</p>}
                                                        <div className="task-progress-panel__task-meta">
                                                            <span><UserRound size={14} />{task.assignees?.[0]?.studentName || "Unassigned"}</span>
                                                            <span><CalendarClock size={14} />{formatDate(task.deadline)}</span>
                                                            <span><Activity size={14} />{task.completionPercent ?? 0}% complete</span>
                                                        </div>
                                                        {task.isOverdue && <div className="task-progress-panel__reason task-progress-panel__reason--danger">Overdue · Deadline passed</div>}
                                                        {task.uncompleteReason && <div className="task-progress-panel__reason task-progress-panel__reason--danger">Uncomplete reason: {task.uncompleteReason}</div>}
                                                        {task.blockedReason && <div className="task-progress-panel__reason task-progress-panel__reason--warning">Blocked reason: {task.blockedReason}</div>}
                                                    </div>

                                                    {(feedbackByTask[task.id] ?? []).length > 0 && (
                                                        <div className="task-progress-panel__feedback-list">
                                                            <strong><MessageSquare size={14} /> Feedback history</strong>
                                                            {(feedbackByTask[task.id] ?? []).map((feedback) => (
                                                                <div key={feedback.id} className="task-progress-panel__feedback-item">
                                                                    <p>{feedback.content}</p><small>{formatDate(feedback.createdAt)}</small>
                                                                </div>
                                                            ))}
                                                        </div>
                                                    )}

                                                    {task.assignees?.length === 1 && (
                                                        <form className="task-progress-panel__feedback-form" onSubmit={async (event) => { event.preventDefault(); if (await handleSendFeedback(task)) setFeedbackInputs((current) => ({ ...current, [task.id]: "" })); }}>
                                                            <input aria-label={`Feedback for ${task.title}`} maxLength={2000} placeholder="Write feedback to the assigned student..." value={feedbackInputs[task.id] ?? ""} onChange={(event) => setFeedbackInputs((current) => ({ ...current, [task.id]: event.target.value }))} />
                                                            <button type="submit" disabled={!feedbackInputs[task.id]?.trim() || busyTaskId === task.id}><MessageSquare size={14} /> Send</button>
                                                        </form>
                                                    )}

                                                    {editingTaskId === task.id && (
                                                        <form onSubmit={(event) => handleSaveTask(event, task)} className="task-progress-panel__edit-form">
                                                            <label className="task-progress-panel__field"><span>Task title</span><input value={taskEdits[task.id]?.title ?? ""} maxLength={250} required onChange={(event) => setTaskEdits((current) => ({ ...current, [task.id]: { ...current[task.id], title: event.target.value } }))} /></label>
                                                            <label className="task-progress-panel__field"><span>Deadline</span><input type="datetime-local" value={taskEdits[task.id]?.deadline ?? ""} required onChange={(event) => setTaskEdits((current) => ({ ...current, [task.id]: { ...current[task.id], deadline: event.target.value } }))} /></label>
                                                            <label className="task-progress-panel__field task-progress-panel__field--description"><span>Description</span><textarea rows={2} maxLength={2000} value={taskEdits[task.id]?.description ?? ""} onChange={(event) => setTaskEdits((current) => ({ ...current, [task.id]: { ...current[task.id], description: event.target.value } }))} /></label>
                                                            <div className="task-progress-panel__edit-actions"><button type="submit" className="task-progress-panel__primary-button" disabled={busyTaskId === task.id}>Save changes</button><button type="button" className="task-progress-panel__secondary-button" disabled={busyTaskId === task.id} onClick={() => setEditingTaskId("")}>Cancel</button></div>
                                                        </form>
                                                    )}

                                                    <footer className="task-progress-panel__task-actions">
                                                        {editingTaskId !== task.id && <button type="button" className="task-progress-panel__secondary-button" disabled={busyTaskId === task.id} onClick={() => beginEditTask(task)}><Pencil size={14} /> Edit task</button>}
                                                        {task.assignees?.length > 0 && !isCompleted(task.status) && (
                                                            <div className="task-progress-panel__reassign">
                                                                <select aria-label={`Reassign ${task.title}`} value={assigneeChoices[task.id] ?? task.assignees[0].studentId} onChange={(event) => setAssigneeChoices((current) => ({ ...current, [task.id]: event.target.value }))}>
                                                                    {students.map((student) => <option key={student.studentId} value={student.studentId}>{student.name}</option>)}
                                                                </select>
                                                                <button type="button" className="task-progress-panel__secondary-button" disabled={busyTaskId === task.id} onClick={() => handleReassign(task)}>Change assignee</button>
                                                            </div>
                                                        )}
                                                        {(Number(task.status) === 4 || task.status === "Blocked") && <button type="button" className="task-progress-panel__approve-button" disabled={busyTaskId === task.id} onClick={() => handleUnblock(task)}>Approve resume</button>}
                                                        {!isUncomplete(task.status) && task.assignees?.length === 1 && <button type="button" className="task-progress-panel__danger-button" disabled={busyTaskId === task.id} onClick={() => handleUncomplete(task)}>Mark Uncomplete</button>}
                                                    </footer>
                                                </article>
                                            ))}
                                        </div>
                                    )}
                                </article>
                            );
                        })}
                    </div>
                )}
            </section>

            {history.length > 0 && (
                <details className="task-progress-panel__details task-progress-panel__history">
                    <summary><span><History size={17} /> Progress history</span><span className="task-progress-panel__details-count">{history.length} events</span></summary>
                    <div className="task-progress-panel__history-list">
                        {history.slice(0, 20).map((item) => (
                            <article key={item.id} className="task-progress-panel__history-item">
                                <span className="task-progress-panel__history-dot" />
                                <div><strong>{item.action}</strong><p>{item.actorName || item.actorId} · {formatDate(item.createdAt)}</p>{item.previousValue && <small>Before: {item.previousValue}</small>}{item.newValue && <small>After: {item.newValue}</small>}</div>
                            </article>
                        ))}
                    </div>
                </details>
            )}
        </section>
    );
}
