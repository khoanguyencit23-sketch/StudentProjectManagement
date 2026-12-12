import { useCallback, useEffect, useState } from "react";
import { groupApi, progressApi } from "../../../services/api";
import "./TaskProgressPanel.css";

const unwrap = (response) => response?.data?.data ?? response?.data ?? null;
const statusLabel = (status) => ({
    0: "To do", 1: "In progress", 2: "Completed", 3: "Uncomplete", 4: "Blocked",
    ToDo: "To do", InProgress: "In progress", Completed: "Completed", Uncomplete: "Uncomplete", Blocked: "Blocked",
}[status] ?? String(status));
const isStatus = (status, numeric, name) => status === numeric || status === name;

export default function StudentTaskProgressPanel({ topicId }) {
    const [progress, setProgress] = useState(null);
    const [myContribution, setMyContribution] = useState(null);
    const [group, setGroup] = useState(null);
    const [showCreateForm, setShowCreateForm] = useState(false);
    const [creatingTask, setCreatingTask] = useState(false);
    const [taskForm, setTaskForm] = useState({ milestoneId: "", title: "", description: "", deadline: "" });
    const [history, setHistory] = useState([]);
    const [feedbackByTask, setFeedbackByTask] = useState({});
    const [feedbackInputs, setFeedbackInputs] = useState({});
    const [values, setValues] = useState({});
    const [loading, setLoading] = useState(true);
    const [busyTaskId, setBusyTaskId] = useState("");
    const [error, setError] = useState("");
    const [message, setMessage] = useState("");
    const currentUser = (() => {
        try { return JSON.parse(localStorage.getItem("user") || "null"); }
        catch { return null; }
    })();

    const loadProgress = useCallback(async () => {
        if (!topicId) return;
        setLoading(true);
        setError("");
        try {
            const [progressResult, contributionResult, historyResult, groupResult] = await Promise.allSettled([
                progressApi.getProjectProgress(topicId),
                progressApi.getMyContribution(topicId),
                progressApi.getProgressHistory(topicId),
                groupApi.getMine(),
            ]);
            if (progressResult.status === "fulfilled") {
                const progressPayload = unwrap(progressResult.value);
                setProgress(progressPayload);
                setValues({});
                const projectMilestones = progressPayload?.milestones ?? [];
                setTaskForm((current) => ({
                    ...current,
                    milestoneId: projectMilestones.some((milestone) => milestone.id === current.milestoneId)
                        ? current.milestoneId
                        : projectMilestones[0]?.id ?? "",
                }));
                const projectTasks = (progressPayload?.milestones ?? []).flatMap((milestone) => milestone.tasks ?? []);
                const feedbackResults = await Promise.allSettled(projectTasks.map((task) => progressApi.getFeedback(task.id)));
                const feedbackMap = {};
                feedbackResults.forEach((result, index) => {
                    if (result.status === "fulfilled") {
                        const items = unwrap(result.value);
                        feedbackMap[projectTasks[index].id] = Array.isArray(items) ? items : [];
                    }
                });
                setFeedbackByTask(feedbackMap);
            } else throw progressResult.reason;
            if (contributionResult.status === "fulfilled") {
                const contributionPayload = unwrap(contributionResult.value);
                setMyContribution(Array.isArray(contributionPayload) ? contributionPayload[0] ?? null : contributionPayload);
            } else setMyContribution(null);
            if (historyResult.status === "fulfilled") setHistory(unwrap(historyResult.value) ?? []);
            else setHistory([]);
            if (groupResult.status === "fulfilled") {
                const groupPayload = unwrap(groupResult.value);
                const isLeaderForThisProject = groupPayload?.isCurrentUserLeader &&
                    String(groupPayload?.registeredTopicId ?? "").toLowerCase() === String(topicId).toLowerCase();
                setGroup(isLeaderForThisProject ? groupPayload : null);
            } else {
                // Fail closed: never show task-creation controls when group leadership cannot be verified.
                setGroup(null);
            }
        } catch (requestError) {
            setError(requestError.response?.data?.message || "Unable to load project progress.");
        } finally {
            setLoading(false);
        }
    }, [topicId]);

    useEffect(() => { loadProgress(); }, [loadProgress]);

    const runTaskAction = async (task, action, successMessage) => {
        setBusyTaskId(task.id);
        setError("");
        setMessage("");
        try {
            await action();
            setMessage(successMessage);
            await loadProgress();
            return true;
        } catch (requestError) {
            setError(requestError.response?.data?.message || requestError.message || "Unable to update this task.");
            return false;
        } finally {
            setBusyTaskId("");
        }
    };

    const canCreateTasks = Boolean(
        group?.isCurrentUserLeader &&
        String(group?.registeredTopicId ?? "").toLowerCase() === String(topicId).toLowerCase() &&
        (progress?.milestones ?? []).length > 0
    );

    const handleCreateTask = async (event) => {
        event.preventDefault();
        if (!canCreateTasks || creatingTask) return;

        const title = taskForm.title.trim();
        const deadline = new Date(taskForm.deadline);
        if (!taskForm.milestoneId || !title || !taskForm.deadline || Number.isNaN(deadline.getTime())) {
            setError("Select a milestone, enter a task title and choose a valid deadline.");
            return;
        }

        setCreatingTask(true);
        setError("");
        setMessage("");
        try {
            await progressApi.createTask(taskForm.milestoneId, {
                title,
                description: taskForm.description.trim() || null,
                deadline: deadline.toISOString(),
            });
            setMessage("Task created. Your approved group members can now select it.");
            setTaskForm((current) => ({ ...current, title: "", description: "", deadline: "" }));
            setShowCreateForm(false);
            await loadProgress();
        } catch (requestError) {
            setError(requestError.response?.data?.message || requestError.message || "Unable to create this task.");
        } finally {
            setCreatingTask(false);
        }
    };

    const handleSelect = (task) => runTaskAction(
        task,
        () => progressApi.selectTask(task.id, { rowVersion: task.rowVersion }),
        "You selected this task. You can now update its progress."
    );

    const handleUpdate = async (event, task) => {
        event.preventDefault();
        const taskValues = values[task.id] ?? {};
        const status = Number(taskValues.status ?? (isStatus(task.status, 4, "Blocked") ? 4 : 1));
        const completionPercent = Number(taskValues.completionPercent ?? task.completionPercent);
        const blockedReason = (taskValues.blockedReason ?? task.blockedReason ?? "").trim();
        if (status === 4 && !blockedReason) {
            setError("Enter a reason before marking this task as Blocked.");
            return;
        }
        await runTaskAction(task, () => progressApi.updateTaskProgress(task.id, {
            status,
            completionPercent,
            result: (taskValues.result ?? task.result ?? "").trim() || null,
            evidenceUrl: (taskValues.evidenceUrl ?? task.evidenceUrl ?? "").trim() || null,
            blockedReason: status === 4 ? blockedReason : null,
            rowVersion: task.rowVersion,
        }), "Task progress updated.");
    };

    const handleComplete = (task) => runTaskAction(
        task,
        () => progressApi.completeTask(task.id, { rowVersion: task.rowVersion }),
        "Task marked as Completed."
    );

    const handleFeedbackReply = (task) => {
        const content = (feedbackInputs[task.id] ?? "").trim();
        if (!content) return;
        return runTaskAction(task,
            () => progressApi.replyFeedback(task.id, { content }),
            "Your reply was added to the task feedback.");
    };

    const tasks = (progress?.milestones ?? []).flatMap((milestone) =>
        (milestone.tasks ?? []).map((task) => ({ ...task, milestoneTitle: milestone.title }))
    );
    const isAssignedToMe = (task) => task.assignees?.some((assignee) =>
        String(assignee.studentId).toLowerCase() === String(currentUser?.userId).toLowerCase()
    );

    return (
        <section className="task-progress-panel">
            <div className="task-progress-panel__header">
                <div>
                    <h2 style={{ margin: 0, color: "#0f172a", fontSize: 20 }}>Team Tasks & My Progress</h2>
                    <p style={{ margin: "6px 0 0", color: "#64748b", fontSize: 13 }}>Select an available task, update your work and mark it Completed. The Group Leader can also create tasks for the team.</p>
                </div>
                <button type="button" onClick={loadProgress} disabled={loading} style={{ border: "1px solid #cbd5e1", borderRadius: 8, padding: "8px 12px", background: "#fff", cursor: "pointer" }}>Refresh</button>
            </div>

            {progress && (
                <div className="task-progress-panel__stats" style={{ display: "flex", flexWrap: "wrap", gap: 10, margin: "14px 0" }}>
                    <span>Group progress: <strong>{progress.completionPercent ?? 0}%</strong></span>
                    <span>Group completion score: <strong>{progress.groupCompletionScore ?? 100}/100</strong></span>
                    <span>Completed: <strong>{progress.completedTasks ?? 0}/{progress.totalTasks ?? 0}</strong></span>
                    <span>Uncomplete: <strong>{progress.uncompleteTasks ?? 0}</strong></span>
                    {myContribution && <span>My base contribution: <strong>{myContribution.baseContributionPercent}%</strong></span>}
                </div>
            )}

            {error && <p role="alert" style={{ color: "#b91c1c", marginBottom: 8 }}>{error}</p>}
            {message && <p role="status" style={{ color: "#047857", marginBottom: 8 }}>{message}</p>}
            {history.length > 0 && (
                <details style={{ margin: "12px 0", border: "1px solid #e2e8f0", borderRadius: 8, padding: 12 }}>
                    <summary style={{ cursor: "pointer", color: "#334155", fontWeight: 600 }}>Progress history ({history.length})</summary>
                    <div style={{ display: "grid", gap: 8, marginTop: 12 }}>
                        {history.slice(0, 12).map((item) => (
                            <div key={item.id} style={{ borderTop: "1px solid #e2e8f0", paddingTop: 8, fontSize: 12, color: "#475569" }}>
                                <strong>{item.action}</strong> · {new Date(item.createdAt).toLocaleString()}
                                <div>Actor: {item.actorName || item.actorId}</div>
                                {item.previousValue && <div>Before: {item.previousValue}</div>}
                                {item.newValue && <div>After: {item.newValue}</div>}
                            </div>
                        ))}
                    </div>
                </details>
            )}

            {canCreateTasks && (
                <section className="task-progress-panel__create-section" aria-labelledby="create-task-heading">
                    <div className="task-progress-panel__create-heading">
                        <div>
                            <span className="task-progress-panel__create-eyebrow">GROUP LEADER</span>
                            <h3 id="create-task-heading">Create a task</h3>
                            <p>Create an unassigned task slot. Approved group members can select the work they want to take.</p>
                        </div>
                        <button
                            type="button"
                            className="task-progress-panel__primary"
                            onClick={() => setShowCreateForm((current) => !current)}
                            aria-expanded={showCreateForm}
                        >
                            {showCreateForm ? "Cancel" : "+ Create task"}
                        </button>
                    </div>
                    {showCreateForm && (
                        <form className="task-progress-panel__create-form" onSubmit={handleCreateTask}>
                            <label>
                                Milestone
                                <select
                                    required
                                    value={taskForm.milestoneId}
                                    onChange={(event) => setTaskForm((current) => ({ ...current, milestoneId: event.target.value }))}
                                >
                                    {(progress?.milestones ?? []).map((milestone) => (
                                        <option key={milestone.id} value={milestone.id}>{milestone.title}</option>
                                    ))}
                                </select>
                            </label>
                            <label>
                                Task title
                                <input
                                    required
                                    minLength={1}
                                    maxLength={250}
                                    value={taskForm.title}
                                    onChange={(event) => setTaskForm((current) => ({ ...current, title: event.target.value }))}
                                    placeholder="e.g. Design database schema"
                                />
                            </label>
                            <label className="task-progress-panel__create-description">
                                Description / requirements
                                <textarea
                                    rows={3}
                                    maxLength={2000}
                                    value={taskForm.description}
                                    onChange={(event) => setTaskForm((current) => ({ ...current, description: event.target.value }))}
                                    placeholder="Describe the expected output or requirements (optional)."
                                />
                            </label>
                            <label>
                                Deadline
                                <input
                                    type="datetime-local"
                                    required
                                    value={taskForm.deadline}
                                    onChange={(event) => setTaskForm((current) => ({ ...current, deadline: event.target.value }))}
                                />
                            </label>
                            <div className="task-progress-panel__create-actions">
                                <span>New tasks are created without an assignee.</span>
                                <button type="submit" className="task-progress-panel__primary" disabled={creatingTask}>
                                    {creatingTask ? "Creating..." : "Create task"}
                                </button>
                            </div>
                        </form>
                    )}
                </section>
            )}

            {loading ? <p style={{ color: "#64748b" }}>Loading project tasks...</p> : tasks.length === 0 ? (
                <p style={{ color: "#64748b", marginBottom: 0 }}>
                    {canCreateTasks
                        ? "No tasks have been created yet. Use Create a task above to add the first task."
                        : "No tasks have been created for this project yet. Ask your Group Leader to add tasks for the team."}
                </p>
            ) : (
                <div style={{ display: "grid", gap: 12, marginTop: 16 }}>
                    {tasks.map((task) => {
                        const mine = isAssignedToMe(task);
                        const unassigned = task.isUnassigned || (task.assignees ?? []).length === 0;
                        const completed = isStatus(task.status, 2, "Completed");
                        const uncomplete = isStatus(task.status, 3, "Uncomplete");
                        const blocked = isStatus(task.status, 4, "Blocked");
                        const editable = mine && !completed && !uncomplete;
                        return (
                            <article key={task.id} className="task-progress-panel__task">
                                <div style={{ display: "flex", justifyContent: "space-between", alignItems: "flex-start", gap: 12, flexWrap: "wrap" }}>
                                    <div>
                                        <strong style={{ color: "#0f172a" }}>{task.title}</strong>
                                        <div style={{ fontSize: 12, color: "#64748b", marginTop: 4 }}>{task.milestoneTitle} · Due {new Date(task.deadline).toLocaleString()}</div>
                                        <div style={{ fontSize: 12, color: "#64748b", marginTop: 4 }}>Assignee: {task.assignees?.[0]?.studentName || "Not selected yet"}</div>
                                    </div>
                                    <span style={{ fontSize: 12, padding: "4px 9px", borderRadius: 999, background: completed ? "#dcfce7" : uncomplete ? "#fee2e2" : blocked ? "#fef3c7" : "#eff6ff", color: completed ? "#166534" : uncomplete ? "#b91c1c" : blocked ? "#92400e" : "#1d4ed8" }}>{statusLabel(task.status)}</span>
                                </div>
                                {task.description && <p style={{ color: "#475569", fontSize: 13 }}>{task.description}</p>}
                                {task.uncompleteReason && <p style={{ color: "#b91c1c", fontSize: 12 }}>Supervisor note: {task.uncompleteReason}</p>}
                                {task.blockedReason && <p style={{ color: "#92400e", fontSize: 12 }}>Blocked reason: {task.blockedReason}</p>}
                                {task.isOverdue && <p style={{ color: "#b91c1c", fontSize: 12 }}>Overdue · This is a deadline warning; the Task status remains {statusLabel(task.status)}.</p>}

                                {unassigned && (
                                    <button type="button" className="task-progress-panel__primary task-progress-panel__select-task" onClick={() => handleSelect(task)} disabled={busyTaskId === task.id}>
                                        {busyTaskId === task.id ? "Selecting..." : "Select this task"}
                                    </button>
                                )}

                                {editable && (
                                    <>
                                        <form onSubmit={(event) => handleUpdate(event, task)} style={{ display: "flex", alignItems: "end", gap: 10, flexWrap: "wrap", marginTop: 12 }}>
                                            <label style={{ display: "grid", gap: 5, fontSize: 12, color: "#475569" }}>
                                                Completion (%)
                                                <input type="number" min="0" max="100" step="1" required value={values[task.id]?.completionPercent ?? task.completionPercent} onChange={(event) => setValues((current) => ({ ...current, [task.id]: { ...current[task.id], completionPercent: event.target.value } }))} style={{ width: 120, border: "1px solid #cbd5e1", borderRadius: 7, padding: "8px 10px" }} />
                                            </label>
                                            <label style={{ display: "grid", gap: 5, fontSize: 12, color: "#475569" }}>
                                                Workflow status
                                                <select disabled={blocked} value={values[task.id]?.status ?? (blocked ? 4 : 1)} onChange={(event) => setValues((current) => ({ ...current, [task.id]: { ...current[task.id], status: event.target.value } }))}>
                                                    <option value={1}>In progress</option><option value={4}>Blocked</option>
                                                </select>
                                            </label>
                                            {Number(values[task.id]?.status ?? (blocked ? 4 : 1)) === 4 && (
                                                <label style={{ display: "grid", gap: 5, fontSize: 12, color: "#475569" }}>
                                                    Blocked reason
                                                    <input maxLength={1000} required value={values[task.id]?.blockedReason ?? task.blockedReason ?? ""} onChange={(event) => setValues((current) => ({ ...current, [task.id]: { ...current[task.id], blockedReason: event.target.value } }))} />
                                                </label>
                                            )}
                                            <label style={{ display: "grid", gap: 5, fontSize: 12, color: "#475569", flex: "1 1 240px" }}>
                                                Work result / description
                                                <textarea rows={2} maxLength={2000} value={values[task.id]?.result ?? task.result ?? ""} onChange={(event) => setValues((current) => ({ ...current, [task.id]: { ...current[task.id], result: event.target.value } }))} />
                                            </label>
                                            <label style={{ display: "grid", gap: 5, fontSize: 12, color: "#475569", flex: "1 1 240px" }}>
                                                Evidence URL
                                                <input type="url" maxLength={1000} value={values[task.id]?.evidenceUrl ?? task.evidenceUrl ?? ""} onChange={(event) => setValues((current) => ({ ...current, [task.id]: { ...current[task.id], evidenceUrl: event.target.value } }))} placeholder="https://..." />
                                            </label>
                                            <button type="submit" className="task-progress-panel__primary" disabled={busyTaskId === task.id}>{busyTaskId === task.id ? "Saving..." : "Save progress"}</button>
                                        </form>
                                        {!blocked && (
                                            <button type="button" className="task-progress-panel__success" onClick={() => handleComplete(task)} disabled={busyTaskId === task.id} style={{ marginTop: 10 }}>
                                                {busyTaskId === task.id ? "Completing..." : "Mark Completed"}
                                            </button>
                                        )}
                                    </>
                                )}
                                {uncomplete && mine && (
                                    <button type="button" className="task-progress-panel__success" onClick={() => handleComplete(task)} disabled={busyTaskId === task.id} style={{ marginTop: 10 }}>
                                        {busyTaskId === task.id ? "Completing..." : "Mark Completed (recover)"}
                                    </button>
                                )}
                                {completed && <p style={{ color: "#166534", fontSize: 13, marginBottom: 0 }}>Completed by the assigned member.</p>}
                                {(feedbackByTask[task.id] ?? []).length > 0 && (
                                    <div style={{ marginTop: 12, padding: 10, background: "#f8fafc", borderRadius: 8 }}>
                                        <strong style={{ fontSize: 12, color: "#334155" }}>Supervisor feedback</strong>
                                        {(feedbackByTask[task.id] ?? []).map((feedback) => (
                                            <div key={feedback.id} style={{ marginTop: 8, fontSize: 12, color: "#475569" }}>
                                                <div>{feedback.content}</div>
                                                <small>{String(feedback.authorId).toLowerCase() === String(currentUser?.userId).toLowerCase() ? "You" : "Supervisor"} · {new Date(feedback.createdAt).toLocaleString()}</small>
                                            </div>
                                        ))}
                                    </div>
                                )}
                                {mine && (feedbackByTask[task.id] ?? []).some((feedback) => String(feedback.authorId).toLowerCase() !== String(currentUser?.userId).toLowerCase()) && (
                                    <form onSubmit={async (event) => { event.preventDefault(); if (await handleFeedbackReply(task)) setFeedbackInputs((current) => ({ ...current, [task.id]: "" })); }} style={{ display: "flex", gap: 8, marginTop: 10 }}>
                                        <input aria-label={`Reply to feedback for ${task.title}`} maxLength={2000} placeholder="Reply to supervisor feedback" value={feedbackInputs[task.id] ?? ""} onChange={(event) => setFeedbackInputs((current) => ({ ...current, [task.id]: event.target.value }))} style={{ flex: 1, minWidth: 0, border: "1px solid #cbd5e1", borderRadius: 7, padding: "8px 10px" }} />
                                        <button type="submit" disabled={!feedbackInputs[task.id]?.trim() || busyTaskId === task.id}>Reply</button>
                                    </form>
                                )}
                            </article>
                        );
                    })}
                </div>
            )}
        </section>
    );
}
