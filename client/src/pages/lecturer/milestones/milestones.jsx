<<<<<<< HEAD
import { useState, useEffect } from "react";
import { milestoneApi, topicApi } from "../../../services/api";
import "./milestones.css";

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
    const [orderIndex, setOrderIndex] = useState(1);
    const [submitting, setSubmitting] = useState(false);

    const loadTopics = async () => {
        setLoading(true);
        try {
            const res = await topicApi.getTopics();
            const items = res.data?.data?.items || res.data?.items || res.data || [];
            setTopics(items);
            if (items.length > 0) {
                setSelectedTopicId(items[0].id);
                setModalTopicId(items[0].id);
            }
        } catch (err) {
            setError(err.response?.data?.message || "Failed to load topics.");
        } finally {
            setLoading(false);
        }
    };

    const loadMilestones = async (topicId) => {
        setLoading(true);
        setError("");
        try {
            const res = await milestoneApi.getMilestones({ topicId });
            const data = res.data?.data || res.data || [];
            setMilestones(data);
        } catch (err) {
            setError(err.response?.data?.message || "Failed to load milestones.");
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
    }, []);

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
            setOrderIndex(m.orderIndex || 1);
        } else {
            setModalTopicId(selectedTopicId);
            setTitle("");
            setDescription("");
            setDeadline("");
            setOrderIndex(milestones.length + 1);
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
                title: title.trim(),
                description: description.trim(),
                deadline: new Date(deadline).toISOString(),
                orderIndex: parseInt(orderIndex, 10)
            };

            if (editingMilestone) {
                await milestoneApi.updateMilestone(editingMilestone.id, {
                    title: payload.title,
                    description: payload.description,
                    deadline: payload.deadline,
                    orderIndex: payload.orderIndex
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
        if (!window.confirm("Are you sure you want to delete this milestone?")) return;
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

    const now = new Date();
    const overdueCount = milestones.filter(m => new Date(m.deadline) < now).length;
    const upcomingCount = milestones.length - overdueCount;
=======

import { useMemo, useState } from "react";
import "./milestones.css";

const initialMilestones = [
    {
        id: 1,
        project: "AI-based Student Recommendation System",
        team: "AI Innovators",
        milestone: "Project Proposal",
        deadline: "2026-11-20",
        submitted: "2026-11-18",
        status: "Approved",
        feedback: "The proposal is clear and well structured.",
    },
    {
        id: 2,
        project: "E-commerce Platform",
        team: "Web Masters",
        milestone: "Requirement Analysis",
        deadline: "2026-11-22",
        submitted: "2026-11-21",
        status: "Pending Review",
        feedback: "Waiting for lecturer review.",
    },
    {
        id: 3,
        project: "Smart Home IoT System",
        team: "Smart Living",
        milestone: "System Design",
        deadline: "2026-11-25",
        submitted: "Not submitted",
        status: "Upcoming",
        feedback: "No submission received yet.",
    },
    {
        id: 4,
        project: "Cloud-based Learning Management System",
        team: "Cloud Builders",
        milestone: "Project Proposal",
        deadline: "2026-11-19",
        submitted: "Not submitted",
        status: "Overdue",
        feedback: "The submission deadline has passed.",
    },
    {
        id: 5,
        project: "AI-based Student Recommendation System",
        team: "AI Innovators",
        milestone: "Requirement Analysis",
        deadline: "2026-12-05",
        submitted: "Not submitted",
        status: "Upcoming",
        feedback: "Waiting for team submission.",
    },
    {
        id: 6,
        project: "E-commerce Platform",
        team: "Web Masters",
        milestone: "Project Proposal",
        deadline: "2026-11-15",
        submitted: "2026-11-14",
        status: "Approved",
        feedback: "Good work. Requirements are understandable.",
    },
];

function formatDate(date) {
    if (date === "Not submitted") return date;

    return new Date(`${date}T00:00:00`).toLocaleDateString("en-GB");
}

function LecturerMilestones() {
    const [milestones] = useState(initialMilestones);
    const [search, setSearch] = useState("");
    const [filter, setFilter] = useState("All");
    const [selectedMilestone, setSelectedMilestone] = useState(null);

    const filteredMilestones = useMemo(() => {
        return milestones.filter((item) => {
            const keyword = search.toLowerCase();

            const matchesSearch =
                item.project.toLowerCase().includes(keyword) ||
                item.team.toLowerCase().includes(keyword) ||
                item.milestone.toLowerCase().includes(keyword);

            const matchesFilter =
                filter === "All" || item.status === filter;

            return matchesSearch && matchesFilter;
        });
    }, [milestones, search, filter]);

    const approvedCount = milestones.filter(
        (item) => item.status === "Approved"
    ).length;

    const pendingCount = milestones.filter(
        (item) => item.status === "Pending Review"
    ).length;

    const upcomingCount = milestones.filter(
        (item) => item.status === "Upcoming"
    ).length;

    const overdueCount = milestones.filter(
        (item) => item.status === "Overdue"
    ).length;
>>>>>>> afe8e1ea225358afa79b48ab017aa68fe5c97ce9

    return (
        <div className="lecturer-milestones">
            <div className="lm-page-header">
                <div>
<<<<<<< HEAD
                    <h1>Manage Milestones</h1>
                    <p>Configure project stages, submission deadlines, and monitor student completion progress.</p>
                </div>
                <button
                    className="lm-filter-btn active"
                    style={{ background: "#2563eb", color: "white", padding: "10px 18px", border: "none", borderRadius: "8px", cursor: "pointer", fontWeight: "600" }}
                    onClick={() => handleOpenModal(null)}
                >
                    + Create Milestone
                </button>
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

            <div className="lm-stat-grid">
                <div className="lm-stat-card">
                    <div className="lm-stat-icon blue">◷</div>
=======
                    <h1>Milestones Management</h1>
                    <p>Track project milestones and review student progress.</p>
                </div>
            </div>

            <div className="lm-stat-grid">
                <div className="lm-stat-card">
                    <div className="lm-stat-icon blue">▤</div>
>>>>>>> afe8e1ea225358afa79b48ab017aa68fe5c97ce9
                    <div>
                        <p>Total Milestones</p>
                        <h2>{milestones.length}</h2>
                    </div>
                </div>
<<<<<<< HEAD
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
=======

                <div className="lm-stat-card">
                    <div className="lm-stat-icon green">✓</div>
                    <div>
                        <p>Approved</p>
                        <h2>{approvedCount}</h2>
                    </div>
                </div>

                <div className="lm-stat-card">
                    <div className="lm-stat-icon orange">◷</div>
                    <div>
                        <p>Pending Review</p>
                        <h2>{pendingCount}</h2>
                    </div>
                </div>

                <div className="lm-stat-card">
                    <div className="lm-stat-icon red">!</div>
                    <div>
                        <p>Overdue</p>
>>>>>>> afe8e1ea225358afa79b48ab017aa68fe5c97ce9
                        <h2>{overdueCount}</h2>
                    </div>
                </div>
            </div>

<<<<<<< HEAD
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
                        <button
                            onClick={() => handleOpenModal(null)}
                            style={{ marginTop: "14px", background: "#2563eb", color: "white", border: "none", padding: "8px 16px", borderRadius: "6px", cursor: "pointer" }}
                        >
                            Create First Milestone
                        </button>
                    </div>
                ) : (
                    <table style={{ width: "100%", borderCollapse: "collapse" }}>
                        <thead>
                            <tr style={{ background: "#f8fafc", textAlign: "left", color: "#475569", fontSize: "13px" }}>
                                <th style={{ padding: "12px 14px", borderBottom: "1px solid #e2e8f0" }}>#</th>
                                <th style={{ padding: "12px 14px", borderBottom: "1px solid #e2e8f0" }}>Milestone Title</th>
                                <th style={{ padding: "12px 14px", borderBottom: "1px solid #e2e8f0" }}>Description</th>
                                <th style={{ padding: "12px 14px", borderBottom: "1px solid #e2e8f0" }}>Deadline</th>
                                <th style={{ padding: "12px 14px", borderBottom: "1px solid #e2e8f0" }}>Status</th>
                                <th style={{ padding: "12px 14px", borderBottom: "1px solid #e2e8f0" }}>Actions</th>
                            </tr>
                        </thead>
                        <tbody>
                            {filteredMilestones.map((m) => {
                                const isPassed = new Date(m.deadline) < now;
                                return (
                                    <tr key={m.id} style={{ borderBottom: "1px solid #f1f5f9", fontSize: "14px" }}>
                                        <td style={{ padding: "12px 14px", color: "#64748b" }}>{m.orderIndex}</td>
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
                                                background: isPassed ? "#fee2e2" : "#eff6ff",
                                                color: isPassed ? "#b91c1c" : "#2563eb"
                                            }}>
                                                {isPassed ? "Passed Deadline" : "Active"}
                                            </span>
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

                            <div style={{ display: "grid", gridTemplateColumns: "1fr 1fr", gap: "12px", marginBottom: "18px" }}>
                                <div>
                                    <label style={{ display: "block", fontSize: "13px", fontWeight: "600", marginBottom: "6px", color: "#334155" }}>Deadline *</label>
                                    <input
                                        type="date"
                                        required
                                        value={deadline}
                                        onChange={(e) => setDeadline(e.target.value)}
                                        style={{ width: "100%", padding: "8px 10px", border: "1px solid #cbd5e1", borderRadius: "6px", boxSizing: "border-box" }}
                                    />
                                </div>
                                <div>
                                    <label style={{ display: "block", fontSize: "13px", fontWeight: "600", marginBottom: "6px", color: "#334155" }}>Order Index *</label>
                                    <input
                                        type="number"
                                        min="1"
                                        required
                                        value={orderIndex}
                                        onChange={(e) => setOrderIndex(e.target.value)}
                                        style={{ width: "100%", padding: "8px 10px", border: "1px solid #cbd5e1", borderRadius: "6px", boxSizing: "border-box" }}
                                    />
                                </div>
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
=======
            <div className="lm-overview-card">
                <div className="lm-overview-heading">
                    <div>
                        <h2>Milestone Overview</h2>
                        <p>Current status of all supervised project milestones.</p>
                    </div>
                    <span>{upcomingCount} upcoming</span>
                </div>

                <div className="lm-overview-bar">
                    <div
                        className="lm-bar-approved"
                        style={{
                            width: `${(approvedCount / milestones.length) * 100}%`,
                        }}
                    />
                    <div
                        className="lm-bar-pending"
                        style={{
                            width: `${(pendingCount / milestones.length) * 100}%`,
                        }}
                    />
                    <div
                        className="lm-bar-upcoming"
                        style={{
                            width: `${(upcomingCount / milestones.length) * 100}%`,
                        }}
                    />
                    <div
                        className="lm-bar-overdue"
                        style={{
                            width: `${(overdueCount / milestones.length) * 100}%`,
                        }}
                    />
                </div>

                <div className="lm-legend">
                    <span><i className="approved-dot" /> Approved</span>
                    <span><i className="pending-dot" /> Pending Review</span>
                    <span><i className="upcoming-dot" /> Upcoming</span>
                    <span><i className="overdue-dot" /> Overdue</span>
                </div>
            </div>

            <div className="lm-table-card">
                <div className="lm-table-heading">
                    <div>
                        <h2>All Milestones</h2>
                        <p>Review milestone submissions from your teams.</p>
                    </div>
                    <span className="lm-result-count">
                        {filteredMilestones.length} results
                    </span>
                </div>

                <div className="lm-toolbar">
                    <div className="lm-search">
                        <span>⌕</span>
                        <input
                            type="text"
                            placeholder="Search project, team or milestone..."
                            value={search}
                            onChange={(e) => setSearch(e.target.value)}
                        />
                    </div>

                    <select
                        value={filter}
                        onChange={(e) => setFilter(e.target.value)}
                    >
                        <option value="All">All Status</option>
                        <option value="Approved">Approved</option>
                        <option value="Pending Review">Pending Review</option>
                        <option value="Upcoming">Upcoming</option>
                        <option value="Overdue">Overdue</option>
                    </select>
                </div>

                <div className="lm-table-wrapper">
                    <table className="lm-table">
                        <thead>
                            <tr>
                                <th>PROJECT / TEAM</th>
                                <th>MILESTONE</th>
                                <th>DEADLINE</th>
                                <th>SUBMITTED</th>
                                <th>STATUS</th>
                                <th>ACTION</th>
                            </tr>
                        </thead>

                        <tbody>
                            {filteredMilestones.map((item) => (
                                <tr key={item.id}>
                                    <td>
                                        <strong>{item.project}</strong>
                                        <small>{item.team}</small>
                                    </td>
                                    <td>{item.milestone}</td>
                                    <td>{formatDate(item.deadline)}</td>
                                    <td>{formatDate(item.submitted)}</td>
                                    <td>
                                        <span
                                            className={`lm-status ${item.status
                                                .toLowerCase()
                                                .replaceAll(" ", "-")}`}
                                        >
                                            {item.status}
                                        </span>
                                    </td>
                                    <td>
                                        <button
                                            className="lm-view-btn"
                                            onClick={() =>
                                                setSelectedMilestone(item)
                                            }
                                        >
                                            View Details
                                        </button>
                                    </td>
                                </tr>
                            ))}

                            {filteredMilestones.length === 0 && (
                                <tr>
                                    <td colSpan="6" className="lm-empty">
                                        No milestones found.
                                    </td>
                                </tr>
                            )}
                        </tbody>
                    </table>
                </div>
            </div>

            {selectedMilestone && (
                <div
                    className="lm-modal-overlay"
                    onClick={() => setSelectedMilestone(null)}
                >
                    <div
                        className="lm-modal"
                        onClick={(e) => e.stopPropagation()}
                    >
                        <div className="lm-modal-header">
                            <div>
                                <h2>Milestone Details</h2>
                                <p>Review the milestone information below.</p>
                            </div>
                            <button
                                onClick={() => setSelectedMilestone(null)}
                            >
                                ×
                            </button>
                        </div>

                        <div className="lm-detail-list">
                            <div>
                                <span>Project</span>
                                <strong>{selectedMilestone.project}</strong>
                            </div>
                            <div>
                                <span>Team</span>
                                <strong>{selectedMilestone.team}</strong>
                            </div>
                            <div>
                                <span>Milestone</span>
                                <strong>{selectedMilestone.milestone}</strong>
                            </div>
                            <div>
                                <span>Deadline</span>
                                <strong>
                                    {formatDate(selectedMilestone.deadline)}
                                </strong>
                            </div>
                            <div>
                                <span>Submission Date</span>
                                <strong>
                                    {formatDate(selectedMilestone.submitted)}
                                </strong>
                            </div>
                            <div>
                                <span>Status</span>
                                <strong>{selectedMilestone.status}</strong>
                            </div>
                        </div>

                        <div className="lm-feedback">
                            <h3>Lecturer Feedback</h3>
                            <p>{selectedMilestone.feedback}</p>
                        </div>

                        <div className="lm-modal-actions">
                            <button
                                onClick={() => setSelectedMilestone(null)}
                            >
                                Close
                            </button>
                        </div>
>>>>>>> afe8e1ea225358afa79b48ab017aa68fe5c97ce9
                    </div>
                </div>
            )}
        </div>
    );
}
<<<<<<< HEAD
=======

export default LecturerMilestones;
>>>>>>> afe8e1ea225358afa79b48ab017aa68fe5c97ce9
