import { useState, useEffect } from "react";
import { submissionApi, milestoneApi, topicApi } from "../../../services/api";
import "./submissions.css";

export default function LecturerSubmissions() {
    const [topics, setTopics] = useState([]);
    const [selectedTopicId, setSelectedTopicId] = useState("");
    const [milestones, setMilestones] = useState([]);
    const [selectedMilestoneId, setSelectedMilestoneId] = useState("");
    const [submissions, setSubmissions] = useState([]);
    const [loading, setLoading] = useState(true);
    const [error, setError] = useState("");
    const [successMsg, setSuccessMsg] = useState("");
    const [statusFilter, setStatusFilter] = useState("All");

    // Review Modal
    const [isReviewModalOpen, setIsReviewModalOpen] = useState(false);
    const [reviewTarget, setReviewTarget] = useState(null);
    const [reviewDecision, setReviewDecision] = useState("Approved"); // "Approved" or "Rejected"
    const [reviewNotes, setReviewNotes] = useState("");
    const [submittingReview, setSubmittingReview] = useState(false);

    const loadTopics = async () => {
        setLoading(true);
        try {
            const res = await topicApi.getTopics();
            const items = res.data?.data?.items || res.data?.items || res.data || [];
            setTopics(items);
            if (items.length > 0) {
                setSelectedTopicId(items[0].id);
            }
        } catch (err) {
            setError(err.response?.data?.message || "Failed to load topics.");
        } finally {
            setLoading(false);
        }
    };

    const loadMilestones = async (topicId) => {
        try {
            const res = await milestoneApi.getMilestones({ topicId });
            const data = res.data?.data || res.data || [];
            setMilestones(data);
            if (data.length > 0) {
                setSelectedMilestoneId(data[0].id);
            } else {
                setSelectedMilestoneId("");
                setSubmissions([]);
            }
        } catch (err) {
            console.error("Failed to load milestones:", err);
            setMilestones([]);
        }
    };

    const loadSubmissions = async (milestoneId) => {
        setLoading(true);
        setError("");
        try {
            const res = await submissionApi.getSubmissions({ milestoneId });
            const data = res.data?.data || res.data || [];
            setSubmissions(data);
        } catch (err) {
            setError(err.response?.data?.message || "Failed to load submissions.");
            setSubmissions([]);
        } finally {
            setLoading(false);
        }
    };

    useEffect(() => {
        loadTopics();
    }, []);

    useEffect(() => {
        if (selectedTopicId) {
            loadMilestones(selectedTopicId);
        } else {
            setMilestones([]);
            setSubmissions([]);
        }
    }, [selectedTopicId]);

    useEffect(() => {
        if (selectedMilestoneId) {
            loadSubmissions(selectedMilestoneId);
        } else {
            setSubmissions([]);
        }
    }, [selectedMilestoneId]);

    const handleOpenReviewModal = (sub) => {
        setReviewTarget(sub);
        setReviewDecision("Approved");
        setReviewNotes(sub.reviewNotes || "");
        setIsReviewModalOpen(true);
    };

    const handleSaveReview = async (e) => {
        e.preventDefault();
        if (reviewDecision === "Rejected" && !reviewNotes.trim()) {
            setError("Review notes are required when rejecting a submission.");
            return;
        }

        setSubmittingReview(true);
        setError("");
        setSuccessMsg("");

        try {
            const statusNumber = reviewDecision === "Approved" ? 1 : 2;
            await submissionApi.reviewSubmission(reviewTarget.id, {
                status: statusNumber,
                reviewNotes: reviewNotes.trim()
            });

            setSuccessMsg("Submission reviewed successfully.");
            setIsReviewModalOpen(false);
            loadSubmissions(selectedMilestoneId);
        } catch (err) {
            setError(err.response?.data?.message || "Failed to review submission.");
        } finally {
            setSubmittingReview(false);
        }
    };

    const getStatusText = (status) => {
        if (status === 1 || status === "Approved") return "Approved";
        if (status === 2 || status === "Rejected") return "Rejected";
        return "Pending";
    };

    const filteredSubmissions = submissions.filter(s => {
        const text = getStatusText(s.status);
        if (statusFilter === "All") return true;
        return text === statusFilter;
    });

    const pendingCount = submissions.filter(s => getStatusText(s.status) === "Pending").length;
    const approvedCount = submissions.filter(s => getStatusText(s.status) === "Approved").length;
    const rejectedCount = submissions.filter(s => getStatusText(s.status) === "Rejected").length;

    return (
        <div className="lecturer-submissions">
            <div className="ls-page-header">
                <h1>Submissions & Student Feedback</h1>
                <p>Review student deliverable links, inspect submitted work, and provide feedback.</p>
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

            <div className="ls-stat-grid">
                <div className="ls-stat-card">
                    <div className="ls-stat-icon blue">▧</div>
                    <div>
                        <p style={{ margin: "0 0 4px 0", color: "#64748b", fontSize: "13px" }}>Total Submissions</p>
                        <h2 style={{ margin: 0, fontSize: "24px", color: "#1e293b" }}>{submissions.length}</h2>
                    </div>
                </div>
                <div className="ls-stat-card">
                    <div className="ls-stat-icon orange">⏳</div>
                    <div>
                        <p style={{ margin: "0 0 4px 0", color: "#64748b", fontSize: "13px" }}>Pending Review</p>
                        <h2 style={{ margin: 0, fontSize: "24px", color: "#1e293b" }}>{pendingCount}</h2>
                    </div>
                </div>
                <div className="ls-stat-card">
                    <div className="ls-stat-icon" style={{ background: "#dcfce7", color: "#16a34a" }}>✓</div>
                    <div>
                        <p style={{ margin: "0 0 4px 0", color: "#64748b", fontSize: "13px" }}>Approved</p>
                        <h2 style={{ margin: 0, fontSize: "24px", color: "#1e293b" }}>{approvedCount}</h2>
                    </div>
                </div>
                <div className="ls-stat-card">
                    <div className="ls-stat-icon" style={{ background: "#fee2e2", color: "#dc2626" }}>✕</div>
                    <div>
                        <p style={{ margin: "0 0 4px 0", color: "#64748b", fontSize: "13px" }}>Rejected</p>
                        <h2 style={{ margin: 0, fontSize: "24px", color: "#1e293b" }}>{rejectedCount}</h2>
                    </div>
                </div>
            </div>

            <div style={{ background: "white", border: "1px solid #e8edf4", borderRadius: "12px", padding: "24px" }}>
                <div style={{ display: "flex", gap: "20px", flexWrap: "wrap", marginBottom: "20px", alignItems: "center", justifyContent: "space-between" }}>
                    <div style={{ display: "flex", gap: "16px", flexWrap: "wrap", alignItems: "center" }}>
                        <div>
                            <label style={{ display: "block", fontSize: "12px", fontWeight: "600", color: "#64748b", marginBottom: "4px" }}>Topic:</label>
                            <select
                                value={selectedTopicId}
                                onChange={(e) => setSelectedTopicId(e.target.value)}
                                style={{ padding: "8px 12px", border: "1px solid #cbd5e1", borderRadius: "6px", minWidth: "220px" }}
                            >
                                {topics.map(t => (
                                    <option key={t.id} value={t.id}>{t.title}</option>
                                ))}
                            </select>
                        </div>

                        <div>
                            <label style={{ display: "block", fontSize: "12px", fontWeight: "600", color: "#64748b", marginBottom: "4px" }}>Milestone:</label>
                            <select
                                value={selectedMilestoneId}
                                onChange={(e) => setSelectedMilestoneId(e.target.value)}
                                style={{ padding: "8px 12px", border: "1px solid #cbd5e1", borderRadius: "6px", minWidth: "220px" }}
                            >
                                {milestones.map(m => (
                                    <option key={m.id} value={m.id}>#{m.orderIndex} {m.title}</option>
                                ))}
                            </select>
                        </div>
                    </div>

                    <div style={{ display: "flex", gap: "8px" }}>
                        {["All", "Pending", "Approved", "Rejected"].map(filter => (
                            <button
                                key={filter}
                                onClick={() => setStatusFilter(filter)}
                                style={{
                                    padding: "6px 14px",
                                    borderRadius: "6px",
                                    fontSize: "13px",
                                    fontWeight: "600",
                                    border: "1px solid",
                                    cursor: "pointer",
                                    background: statusFilter === filter ? "#2563eb" : "#f8fafc",
                                    color: statusFilter === filter ? "white" : "#475569",
                                    borderColor: statusFilter === filter ? "#2563eb" : "#cbd5e1"
                                }}
                            >
                                {filter}
                            </button>
                        ))}
                    </div>
                </div>

                {loading ? (
                    <p style={{ color: "#64748b" }}>Loading student submissions...</p>
                ) : filteredSubmissions.length === 0 ? (
                    <p style={{ color: "#64748b", padding: "20px 0", textAlign: "center" }}>
                        No student submissions recorded for this milestone.
                    </p>
                ) : (
                    <table style={{ width: "100%", borderCollapse: "collapse" }}>
                        <thead>
                            <tr style={{ background: "#f8fafc", color: "#475569", fontSize: "13px", textAlign: "left" }}>
                                <th style={{ padding: "12px 14px", borderBottom: "1px solid #e2e8f0" }}>Student</th>
                                <th style={{ padding: "12px 14px", borderBottom: "1px solid #e2e8f0" }}>Email</th>
                                <th style={{ padding: "12px 14px", borderBottom: "1px solid #e2e8f0" }}>Submission Link</th>
                                <th style={{ padding: "12px 14px", borderBottom: "1px solid #e2e8f0" }}>Submitted Date</th>
                                <th style={{ padding: "12px 14px", borderBottom: "1px solid #e2e8f0" }}>Status</th>
                                <th style={{ padding: "12px 14px", borderBottom: "1px solid #e2e8f0" }}>Actions</th>
                            </tr>
                        </thead>
                        <tbody>
                            {filteredSubmissions.map(sub => {
                                const statusStr = getStatusText(sub.status);
                                return (
                                    <tr key={sub.id} style={{ borderBottom: "1px solid #f1f5f9", fontSize: "14px" }}>
                                        <td style={{ padding: "12px 14px" }}><strong>{sub.studentName}</strong></td>
                                        <td style={{ padding: "12px 14px", color: "#64748b" }}>{sub.studentEmail}</td>
                                        <td style={{ padding: "12px 14px" }}>
                                            <a
                                                href={sub.submissionUrl}
                                                target="_blank"
                                                rel="noreferrer"
                                                style={{ color: "#2563eb", textDecoration: "underline", wordBreak: "break-all" }}
                                            >
                                                {sub.submissionUrl}
                                            </a>
                                            {sub.note && (
                                                <div style={{ fontSize: "12px", color: "#64748b", marginTop: "3px" }}>
                                                    Note: {sub.note}
                                                </div>
                                            )}
                                        </td>
                                        <td style={{ padding: "12px 14px", color: "#64748b" }}>
                                            {new Date(sub.submittedAt).toLocaleString()}
                                        </td>
                                        <td style={{ padding: "12px 14px" }}>
                                            <span style={{
                                                padding: "3px 8px",
                                                borderRadius: "4px",
                                                fontSize: "12px",
                                                fontWeight: "600",
                                                background: statusStr === "Approved" ? "#dcfce7" : statusStr === "Rejected" ? "#fee2e2" : "#fef9c3",
                                                color: statusStr === "Approved" ? "#15803d" : statusStr === "Rejected" ? "#b91c1c" : "#854d0e"
                                            }}>
                                                {statusStr}
                                            </span>
                                        </td>
                                        <td style={{ padding: "12px 14px" }}>
                                            <button
                                                onClick={() => handleOpenReviewModal(sub)}
                                                style={{
                                                    background: "#2563eb",
                                                    color: "white",
                                                    border: "none",
                                                    padding: "6px 12px",
                                                    borderRadius: "4px",
                                                    cursor: "pointer",
                                                    fontSize: "12px",
                                                    fontWeight: "600"
                                                }}
                                            >
                                                Review
                                            </button>
                                        </td>
                                    </tr>
                                );
                            })}
                        </tbody>
                    </table>
                )}
            </div>

            {/* Modal Review */}
            {isReviewModalOpen && reviewTarget && (
                <div style={{ position: "fixed", top: 0, left: 0, right: 0, bottom: 0, background: "rgba(15, 23, 42, 0.45)", display: "flex", alignItems: "center", justifyContent: "center", zIndex: 1000, padding: "20px" }}>
                    <div style={{ background: "white", padding: "24px", borderRadius: "12px", width: "100%", maxWidth: "520px", boxShadow: "0 20px 25px -5px rgba(0,0,0,0.1)" }}>
                        <div style={{ display: "flex", justifyContent: "space-between", alignItems: "center", marginBottom: "16px", borderBottom: "1px solid #e2e8f0", paddingBottom: "10px" }}>
                            <h2 style={{ margin: 0, fontSize: "18px", color: "#1e293b" }}>Review Submission</h2>
                            <button onClick={() => setIsReviewModalOpen(false)} style={{ background: "transparent", border: "none", fontSize: "18px", cursor: "pointer", color: "#94a3b8" }}>✕</button>
                        </div>
                        <form onSubmit={handleSaveReview}>
                            <p style={{ margin: "0 0 10px 0", fontSize: "14px", color: "#334155" }}>
                                Student: <strong>{reviewTarget.studentName}</strong>
                            </p>
                            <p style={{ margin: "0 0 16px 0", fontSize: "14px", color: "#334155" }}>
                                URL: <a href={reviewTarget.submissionUrl} target="_blank" rel="noreferrer" style={{ color: "#2563eb" }}>{reviewTarget.submissionUrl}</a>
                            </p>

                            <div style={{ marginBottom: "16px" }}>
                                <label style={{ display: "block", fontSize: "13px", fontWeight: "600", marginBottom: "8px", color: "#334155" }}>Decision *</label>
                                <div style={{ display: "flex", gap: "20px" }}>
                                    <label style={{ display: "flex", alignItems: "center", gap: "6px", cursor: "pointer" }}>
                                        <input
                                            type="radio"
                                            name="decision"
                                            value="Approved"
                                            checked={reviewDecision === "Approved"}
                                            onChange={() => setReviewDecision("Approved")}
                                        />
                                        <span style={{ color: "#15803d", fontWeight: "600" }}>Approve</span>
                                    </label>
                                    <label style={{ display: "flex", alignItems: "center", gap: "6px", cursor: "pointer" }}>
                                        <input
                                            type="radio"
                                            name="decision"
                                            value="Rejected"
                                            checked={reviewDecision === "Rejected"}
                                            onChange={() => setReviewDecision("Rejected")}
                                        />
                                        <span style={{ color: "#b91c1c", fontWeight: "600" }}>Reject (Requires revision)</span>
                                    </label>
                                </div>
                            </div>

                            <div style={{ marginBottom: "20px" }}>
                                <label style={{ display: "block", fontSize: "13px", fontWeight: "600", marginBottom: "6px", color: "#334155" }}>
                                    Review Notes {reviewDecision === "Rejected" && "*"}
                                </label>
                                <textarea
                                    value={reviewNotes}
                                    onChange={(e) => setReviewNotes(e.target.value)}
                                    placeholder={reviewDecision === "Rejected" ? "Explain why this was rejected and what needs improvement..." : "Optional feedback for the student..."}
                                    style={{ width: "100%", padding: "10px", border: "1px solid #cbd5e1", borderRadius: "6px", minHeight: "90px", boxSizing: "border-box" }}
                                />
                            </div>

                            <div style={{ display: "flex", justifyContent: "flex-end", gap: "10px" }}>
                                <button
                                    type="button"
                                    onClick={() => setIsReviewModalOpen(false)}
                                    style={{ padding: "8px 16px", background: "#f1f5f9", border: "none", borderRadius: "6px", cursor: "pointer", color: "#475569" }}
                                >
                                    Cancel
                                </button>
                                <button
                                    type="submit"
                                    disabled={submittingReview}
                                    style={{
                                        padding: "8px 18px",
                                        background: reviewDecision === "Approved" ? "#16a34a" : "#dc2626",
                                        color: "white",
                                        border: "none",
                                        borderRadius: "6px",
                                        cursor: "pointer",
                                        fontWeight: "600"
                                    }}
                                >
                                    {submittingReview ? "Saving..." : `Confirm ${reviewDecision}`}
                                </button>
                            </div>
                        </form>
                    </div>
                </div>
            )}
        </div>
    );
}
