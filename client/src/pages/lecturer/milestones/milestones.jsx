import { useState, useEffect, useCallback } from "react";
import { milestoneApi, topicApi } from "../../../services/api";
import LecturerTaskManagementPanel from "./LecturerTaskManagementPanel";
import "./milestones.css";

const MILESTONE_TYPES = [
    { value: 1, label: "Proposal" },
    { value: 2, label: "Midterm" },
    { value: 3, label: "Final" }
];

const getMilestoneTypeLabel = (type) =>
    MILESTONE_TYPES.find((option) => option.value === Number(type))?.label || "Unknown";

export default function LecturerMilestones() {
    const [topics, setTopics] = useState([]);
    const [selectedTopicId, setSelectedTopicId] = useState("");
    const [milestones, setMilestones] = useState([]);
    const [topicProgress, setTopicProgress] = useState(null);
    const [loading, setLoading] = useState(true);
    const [error, setError] = useState("");
    const [successMsg, setSuccessMsg] = useState("");
    const [search, setSearch] = useState("");

    // Modal Create / Edit Milestone
    const [isModalOpen, setIsModalOpen] = useState(false);
    const [editingMilestone, setEditingMilestone] = useState(null);
    const [modalTopicId, setModalTopicId] = useState("");
    const [title, setTitle] = useState("");
    const [description, setDescription] = useState("");
    const [deadline, setDeadline] = useState("");
    const [milestoneType, setMilestoneType] = useState("1");
    const [submitting, setSubmitting] = useState(false);

    const loadTopics = useCallback(async () => {
        setLoading(true);
        setError("");
        try {
            // This identity-scoped endpoint returns every topic assigned to the current
            // Lecturer, including Assigned/Closed topics that are no longer in the public catalogue.
            const res = await topicApi.getMySupervisedTopics();
            const payload = res.data?.data || res.data;
            const assignedTopics = Array.isArray(payload) ? payload : (payload?.items || []);

            setTopics(assignedTopics);
            if (assignedTopics.length > 0) {
                setSelectedTopicId((currentTopicId) => {
                    const currentSelectionExists = assignedTopics.some((topic) => topic.id === currentTopicId);
                    const nextTopicId = currentSelectionExists ? currentTopicId : assignedTopics[0].id;
                    setModalTopicId(nextTopicId);
                    return nextTopicId;
                });
            } else {
                setSelectedTopicId("");
                setModalTopicId("");
                setMilestones([]);
                setTopicProgress(null);
            }
        } catch (err) {
            setTopics([]);
            setSelectedTopicId("");
            setMilestones([]);
            setTopicProgress(null);
            setError(err.response?.data?.message || err.message || "Failed to load supervised topics.");
        } finally {
            setLoading(false);
        }
    }, []);

    const loadMilestones = async (topicId) => {
        setLoading(true);
        setError("");
        try {
            const res = await milestoneApi.getMilestones({ topicId });
            const data = res.data?.data || res.data || [];
            setMilestones(data);
        } catch (err) {
            const status = err.response?.status;
            setError(status === 403
                ? "You do not have access to this topic because it is not assigned to you as Supervisor. Contact Academic Staff Affair if the supervisor assignment is incorrect."
                : (err.response?.data?.message || "Failed to load milestones."));
            setMilestones([]);
        } finally {
            setLoading(false);
        }
    };

    const loadProgress = async (topicId) => {
        try {
            const res = await milestoneApi.getTopicProgress(topicId);
            const data = res.data?.data || res.data;
            setTopicProgress(data);
        } catch {
            setTopicProgress(null);
        }
    };

    useEffect(() => {
        loadTopics();
    }, [loadTopics]);

    useEffect(() => {
        if (selectedTopicId) {
            loadMilestones(selectedTopicId);
            loadProgress(selectedTopicId);
        } else {
            setMilestones([]);
            setTopicProgress(null);
        }
    }, [selectedTopicId]);

    const handleOpenModal = (m = null) => {
        setEditingMilestone(m);
        if (m) {
            setModalTopicId(m.topicId || selectedTopicId);
            setTitle(m.title);
            setDescription(m.description || "");
            setDeadline(m.deadline ? m.deadline.substring(0, 10) : "");
            setMilestoneType(String(m.type ?? 1));
        } else {
            const usedTypes = new Set(milestones.map((item) => Number(item.type)));
            const nextAvailableType = MILESTONE_TYPES.find((option) => !usedTypes.has(option.value));

            setModalTopicId(selectedTopicId);
            setTitle("");
            setDescription("");
            setDeadline("");
            setMilestoneType(nextAvailableType ? String(nextAvailableType.value) : "");
        }
        setIsModalOpen(true);
    };

    const handleSaveMilestone = async (e) => {
        e.preventDefault();
        setSubmitting(true);
        setError("");
        setSuccessMsg("");

        try {
            const payload = {
                topicId: modalTopicId,
                type: Number(milestoneType),
                title: title.trim(),
                description: description.trim(),
                deadline: new Date(`${deadline}T23:59:59`).toISOString()
            };

            if (editingMilestone) {
                // The update endpoint does not allow changing the milestone Type.
                await milestoneApi.updateMilestone(editingMilestone.id, {
                    title: payload.title,
                    description: payload.description,
                    deadline: payload.deadline,
                    lastModifiedAt: editingMilestone.lastModifiedAt
                });
                setSuccessMsg("Milestone updated successfully.");
            } else {
                await milestoneApi.createMilestone(payload);
                setSuccessMsg("Milestone created successfully.");
            }

            setIsModalOpen(false);
            loadMilestones(selectedTopicId);
            loadProgress(selectedTopicId);
        } catch (err) {
            setError(err.response?.data?.message || "Failed to save milestone.");
        } finally {
            setSubmitting(false);
        }
    };

    const handleDeleteMilestone = async (id) => {
        try {
            await milestoneApi.deleteMilestone(id);
            setSuccessMsg("Milestone deleted successfully.");
            loadMilestones(selectedTopicId);
            loadProgress(selectedTopicId);
        } catch (err) {
            setError(err.response?.data?.message || "Failed to delete milestone.");
        }
    };

    const filteredMilestones = milestones.filter(m =>
        m.title.toLowerCase().includes(search.toLowerCase()) ||
        (m.description && m.description.toLowerCase().includes(search.toLowerCase()))
    );
    const availableMilestoneTypes = MILESTONE_TYPES.filter(
        (option) => !milestones.some((milestone) => Number(milestone.type) === option.value)
    );
    const canCreateMilestone = Boolean(selectedTopicId) && availableMilestoneTypes.length > 0 && !loading;

    const overdueCount = milestones.filter((m) => Boolean(m.isOverdue)).length;
    const upcomingCount = milestones.length - overdueCount;
    const noAssignedTopics = !loading && !error && topics.length === 0;

    return (
        <div className="lecturer-milestones">
            <div className="lm-page-header">
                <div>
                    <h1>Manage Milestones</h1>
                    <p>Configure project stages, submission deadlines, and monitor student completion progress.</p>
                </div>
                {topics.length > 0 && (
                    <button
                        className="lm-filter-btn active"
                        style={{ background: "#2563eb", color: "white", padding: "10px 18px", border: "none", borderRadius: "8px", cursor: "pointer", fontWeight: "600" }}
                        onClick={() => handleOpenModal(null)}
                        disabled={!canCreateMilestone}
                        title={availableMilestoneTypes.length === 0 ? "This topic already has Proposal, Midterm and Final milestones." : ""}
                    >
                        + Create Milestone
                    </button>
                )}
            </div>

            {error && (
                <div style={{ padding: "12px 16px", background: "#fee2e2", color: "#b91c1c", borderRadius: "8px", marginBottom: "20px" }}>
                    {error}
                </div>
            )}
            {successMsg && (
                <div style={{ padding: "12px 16px", background: "#dcfce7", color: "#15803d", borderRadius: "8px", marginBottom: "20px" }}>
                    {successMsg}
                </div>
            )}

            {noAssignedTopics ? (
                <div className="lm-overview-card lm-assignment-empty">
                    <div className="lm-assignment-empty__icon">◎</div>
                    <div>
                        <h2>No supervised topics assigned</h2>
                        <p>You can manage milestones and project progress only for topics where you are the assigned Supervisor.</p>
                        <p className="lm-assignment-empty__hint">Ask Academic Staff Affair to assign a topic to your Lecturer account. Once assigned, it will appear here automatically.</p>
                    </div>
                </div>
            ) : topics.length > 0 ? (
                <>
            <div className="lm-stat-grid">
                <div className="lm-stat-card">
                    <div className="lm-stat-icon blue">◷</div>
                    <div>
                        <p>Total Milestones</p>
                        <h2>{milestones.length}</h2>
                    </div>
                </div>
                <div className="lm-stat-card">
                    <div className="lm-stat-icon green">✓</div>
                    <div>
                        <p>Approved Submissions</p>
                        <h2>{topicProgress?.studentsProgress?.reduce((acc, s) => acc + s.completedMilestones, 0) || 0}</h2>
                    </div>
                </div>
                <div className="lm-stat-card">
                    <div className="lm-stat-icon orange">⏳</div>
                    <div>
                        <p>Active / Upcoming</p>
                        <h2>{upcomingCount}</h2>
                    </div>
                </div>
                <div className="lm-stat-card">
                    <div className="lm-stat-icon red">⚠</div>
                    <div>
                        <p>Passed Deadline</p>
                        <h2>{overdueCount}</h2>
                    </div>
                </div>
            </div>

            <div className="lm-table-card">
                <div style={{ display: "flex", justifyContent: "space-between", alignItems: "center", marginBottom: "20px", flexWrap: "wrap", gap: "15px" }}>
                    <div style={{ display: "flex", alignItems: "center", gap: "12px" }}>
                        <label style={{ fontWeight: "600", fontSize: "14px", color: "#334155" }}>Topic:</label>
                        <select
                            value={selectedTopicId}
                            onChange={(e) => setSelectedTopicId(e.target.value)}
                            style={{ padding: "8px 12px", border: "1px solid #cbd5e1", borderRadius: "6px", minWidth: "260px" }}
                        >
                            {topics.map(t => (
                                <option key={t.id} value={t.id}>{t.title}</option>
                            ))}
                        </select>
                    </div>

                    <div style={{ display: "flex", alignItems: "center", gap: "10px" }}>
                        <input
                            type="text"
                            placeholder="Search milestones..."
                            value={search}
                            onChange={(e) => setSearch(e.target.value)}
                            style={{ padding: "8px 12px", border: "1px solid #cbd5e1", borderRadius: "6px", width: "220px" }}
                        />
                    </div>
                </div>

                {loading ? (
                    <p style={{ color: "#64748b" }}>Loading milestones...</p>
                ) : filteredMilestones.length === 0 ? (
                    <div style={{ textAlign: "center", padding: "40px 20px" }}>
                        <p style={{ color: "#64748b", margin: 0 }}>No milestones found for this capstone topic.</p>
                        {availableMilestoneTypes.length > 0 ? (
                            <button
                                onClick={() => handleOpenModal(null)}
                                style={{ marginTop: "14px", background: "#2563eb", color: "white", border: "none", padding: "8px 16px", borderRadius: "6px", cursor: "pointer" }}
                            >
                                Create First Milestone
                            </button>
                        ) : (
                            <p style={{ color: "#64748b", marginTop: "12px", fontSize: "13px" }}>
                                This topic already has all three milestone types: Proposal, Midterm and Final.
                            </p>
                        )}
                    </div>
                ) : (
                    <table style={{ width: "100%", borderCollapse: "collapse" }}>
                        <thead>
                            <tr style={{ background: "#f8fafc", textAlign: "left", color: "#475569", fontSize: "13px" }}>
                                <th style={{ padding: "12px 14px", borderBottom: "1px solid #e2e8f0" }}>Type</th>
                                <th style={{ padding: "12px 14px", borderBottom: "1px solid #e2e8f0" }}>Milestone Title</th>
                                <th style={{ padding: "12px 14px", borderBottom: "1px solid #e2e8f0" }}>Description</th>
                                <th style={{ padding: "12px 14px", borderBottom: "1px solid #e2e8f0" }}>Deadline</th>
                                <th style={{ padding: "12px 14px", borderBottom: "1px solid #e2e8f0" }}>Status</th>
                                <th style={{ padding: "12px 14px", borderBottom: "1px solid #e2e8f0" }}>Actions</th>
                            </tr>
                        </thead>
                        <tbody>
                            {filteredMilestones.map((m) => {
                                const isPassed = Boolean(m.isOverdue);
                                return (
                                    <tr key={m.id} style={{ borderBottom: "1px solid #f1f5f9", fontSize: "14px" }}>
                                        <td style={{ padding: "12px 14px", color: "#64748b" }}>{getMilestoneTypeLabel(m.type)}</td>
                                        <td style={{ padding: "12px 14px" }}><strong>{m.title}</strong></td>
                                        <td style={{ padding: "12px 14px", color: "#64748b", maxWidth: "250px" }}>{m.description || "—"}</td>
                                        <td style={{ padding: "12px 14px" }}>
                                            {new Date(m.deadline).toLocaleDateString()}
                                        </td>
                                        <td style={{ padding: "12px 14px" }}>
                                            <span style={{
                                                padding: "3px 8px",
                                                borderRadius: "4px",
                                                fontSize: "12px",
                                                fontWeight: "600",
                                                background: Number(m.status) === 2 ? "#dcfce7" : "#eff6ff",
                                                color: Number(m.status) === 2 ? "#166534" : "#2563eb"
                                            }}>
                                                {({ 0: "Planned", 1: "In Progress", 2: "Completed" })[m.status] || m.status || "Planned"}
                                            </span>
                                            {isPassed && <span style={{ marginLeft: 6, color: "#b91c1c", fontSize: 12 }}>Overdue warning</span>}
                                        </td>
                                        <td style={{ padding: "12px 14px" }}>
                                            <button
                                                onClick={() => handleOpenModal(m)}
                                                style={{ background: "#f1f5f9", border: "none", padding: "5px 10px", borderRadius: "4px", cursor: "pointer", marginRight: "6px", fontSize: "12px" }}
                                            >
                                                Edit
                                            </button>
                                            <button
                                                onClick={() => handleDeleteMilestone(m.id)}
                                                style={{ background: "#fee2e2", color: "#b91c1c", border: "none", padding: "5px 10px", borderRadius: "4px", cursor: "pointer", fontSize: "12px" }}
                                            >
                                                Delete
                                            </button>
                                        </td>
                                    </tr>
                                );
                            })}
                        </tbody>
                    </table>
                )}
            </div>

            {/* Topic Progress Overview */}
            {topicProgress?.studentsProgress && topicProgress.studentsProgress.length > 0 && (
                <div className="lm-overview-card" style={{ marginTop: "20px" }}>
                    <h3 style={{ margin: "0 0 16px 0", color: "#1e293b", fontSize: "16px" }}>Student Completion Progress</h3>
                    <div style={{ display: "grid", gridTemplateColumns: "repeat(auto-fit, minmax(280px, 1fr))", gap: "16px" }}>
                        {topicProgress.studentsProgress.map((sp) => (
                            <div key={sp.studentId} style={{ background: "#f8fafc", padding: "16px", borderRadius: "8px", border: "1px solid #e2e8f0" }}>
                                <div style={{ display: "flex", justifyContent: "space-between", marginBottom: "8px" }}>
                                    <strong>{sp.studentName}</strong>
                                    <span style={{ color: "#2563eb", fontWeight: "700" }}>{sp.completionPercentage}%</span>
                                </div>
                                <div style={{ background: "#e2e8f0", height: "8px", borderRadius: "4px", overflow: "hidden", marginBottom: "8px" }}>
                                    <div style={{ background: "#2563eb", height: "100%", width: `${sp.completionPercentage}%` }}></div>
                                </div>
                                <div style={{ fontSize: "12px", color: "#64748b" }}>
                                    Completed: {sp.completedMilestones} / {topicProgress.totalMilestones} milestones
                                </div>
                            </div>
                        ))}
                    </div>
                </div>
            )}

            {/* Modal Create/Edit */}
            {isModalOpen && (
                <div style={{ position: "fixed", top: 0, left: 0, right: 0, bottom: 0, background: "rgba(15, 23, 42, 0.45)", display: "flex", alignItems: "center", justifyContent: "center", zIndex: 1000, padding: "20px" }}>
                    <div style={{ background: "white", padding: "24px", borderRadius: "12px", width: "100%", maxWidth: "500px", boxShadow: "0 20px 25px -5px rgba(0,0,0,0.1)" }}>
                        <div style={{ display: "flex", justifyContent: "space-between", alignItems: "center", marginBottom: "16px", borderBottom: "1px solid #e2e8f0", paddingBottom: "10px" }}>
                            <h2 style={{ margin: 0, fontSize: "18px", color: "#1e293b" }}>
                                {editingMilestone ? "Edit Milestone" : "New Milestone"}
                            </h2>
                            <button onClick={() => setIsModalOpen(false)} style={{ background: "transparent", border: "none", fontSize: "18px", cursor: "pointer", color: "#94a3b8" }}>✕</button>
                        </div>
                        <form onSubmit={handleSaveMilestone}>
                            <div style={{ marginBottom: "14px" }}>
                                <label style={{ display: "block", fontSize: "13px", fontWeight: "600", marginBottom: "6px", color: "#334155" }}>Topic</label>
                                <select
                                    disabled={!!editingMilestone}
                                    value={modalTopicId}
                                    onChange={(e) => setModalTopicId(e.target.value)}
                                    style={{ width: "100%", padding: "8px 10px", border: "1px solid #cbd5e1", borderRadius: "6px", boxSizing: "border-box" }}
                                >
                                    {topics.map(t => (
                                        <option key={t.id} value={t.id}>{t.title}</option>
                                    ))}
                                </select>
                            </div>

                            <div style={{ marginBottom: "14px" }}>
                                <label style={{ display: "block", fontSize: "13px", fontWeight: "600", marginBottom: "6px", color: "#334155" }}>Milestone Type *</label>
                                <select
                                    required
                                    value={milestoneType}
                                    disabled={!!editingMilestone}
                                    onChange={(e) => setMilestoneType(e.target.value)}
                                    style={{ width: "100%", padding: "8px 10px", border: "1px solid #cbd5e1", borderRadius: "6px", boxSizing: "border-box" }}
                                >
                                    <option value="" disabled>Select a milestone type</option>
                                    {MILESTONE_TYPES.map((option) => {
                                        const alreadyExists = milestones.some((milestone) => Number(milestone.type) === option.value);
                                        return (
                                            <option key={option.value} value={option.value} disabled={!editingMilestone && alreadyExists}>
                                                {option.label}{!editingMilestone && alreadyExists ? " (already created)" : ""}
                                            </option>
                                        );
                                    })}
                                </select>
                                {editingMilestone && (
                                    <small style={{ display: "block", color: "#64748b", marginTop: "5px" }}>
                                        Milestone type cannot be changed after creation.
                                    </small>
                                )}
                            </div>

                            <div style={{ marginBottom: "14px" }}>
                                <label style={{ display: "block", fontSize: "13px", fontWeight: "600", marginBottom: "6px", color: "#334155" }}>Milestone Title *</label>
                                <input
                                    type="text"
                                    required
                                    value={title}
                                    onChange={(e) => setTitle(e.target.value)}
                                    placeholder="e.g. Project Proposal, System Design"
                                    style={{ width: "100%", padding: "8px 10px", border: "1px solid #cbd5e1", borderRadius: "6px", boxSizing: "border-box" }}
                                />
                            </div>

                            <div style={{ marginBottom: "14px" }}>
                                <label style={{ display: "block", fontSize: "13px", fontWeight: "600", marginBottom: "6px", color: "#334155" }}>Description</label>
                                <textarea
                                    value={description}
                                    onChange={(e) => setDescription(e.target.value)}
                                    placeholder="Requirements or guidelines for this milestone..."
                                    style={{ width: "100%", padding: "8px 10px", border: "1px solid #cbd5e1", borderRadius: "6px", minHeight: "80px", boxSizing: "border-box" }}
                                />
                            </div>

                            <div style={{ marginBottom: "18px" }}>
                                <label style={{ display: "block", fontSize: "13px", fontWeight: "600", marginBottom: "6px", color: "#334155" }}>Deadline *</label>
                                <input
                                    type="date"
                                    required
                                    value={deadline}
                                    onChange={(e) => setDeadline(e.target.value)}
                                    style={{ width: "100%", padding: "8px 10px", border: "1px solid #cbd5e1", borderRadius: "6px", boxSizing: "border-box" }}
                                />
                            </div>

                            <div style={{ display: "flex", justifyContent: "flex-end", gap: "10px" }}>
                                <button
                                    type="button"
                                    onClick={() => setIsModalOpen(false)}
                                    style={{ padding: "8px 16px", background: "#f1f5f9", border: "none", borderRadius: "6px", cursor: "pointer", color: "#475569" }}
                                >
                                    Cancel
                                </button>
                                <button
                                    type="submit"
                                    disabled={submitting}
                                    style={{ padding: "8px 16px", background: "#2563eb", color: "white", border: "none", borderRadius: "6px", cursor: "pointer", fontWeight: "600" }}
                                >
                                    {submitting ? "Saving..." : "Save Milestone"}
                                </button>
                            </div>
                        </form>
                    </div>
                </div>
            )}
            {selectedTopicId && <LecturerTaskManagementPanel topicId={selectedTopicId} />}
                </>
            ) : loading ? (
                <div className="lm-overview-card lm-loading-state">Loading your supervised topics...</div>
            ) : null}
        </div>
    );
}
