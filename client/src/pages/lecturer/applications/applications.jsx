import { useState, useEffect, useCallback } from "react";
import { topicApi } from "../../../services/api";
import "./applications.css";

function Applications() {
    const [applications, setApplications] = useState([]);
    const [loading, setLoading] = useState(true);
    const [filter, setFilter] = useState("All");
    const [search, setSearch] = useState("");
    const [selectedApplication, setSelectedApplication] = useState(null);
    const [reviewNote, setReviewNote] = useState("");
    const [submitting, setSubmitting] = useState(false);
    const [error, setError] = useState("");

    const loadApplications = useCallback(async () => {
        setLoading(true);
        setError("");
        try {
            const res = await topicApi.getAllApplications();
            const items = res.data?.data || res.data || [];
            if (Array.isArray(items)) {
                setApplications(
                    items.map((app) => ({
                        id: app.id,
                        topicId: app.topicId,
                        studentName: app.studentName || "Student",
                        studentId: String(app.studentId).slice(0, 8),
                        email: app.studentEmail || "",
                        topic: app.topicTitle || "Topic",
                        category: "Computer Science",
                        submittedDate: app.createdAt ? new Date(app.createdAt).toLocaleDateString("en-GB") : "N/A",
                        status: app.status === 1 || app.status === "Approved" ? "Approved"
                              : app.status === 2 || app.status === "Rejected" ? "Rejected" : "Pending",
                        isStudentProposal: app.isStudentProposal ?? false,
                        proposalUrl: app.proposalUrl || "",
                        note: app.reviewNotes || "",
                    }))
                );
            } else {
                setApplications([]);
            }
        } catch (err) {
            setError(err.response?.data?.message || err.message || "Could not fetch applications from backend.");
            setApplications([]);
        } finally {
            setLoading(false);
        }
    }, []);

    useEffect(() => {
        loadApplications();
    }, [loadApplications]);

    const filteredApplications = applications.filter((application) => {
        const matchStatus =
            filter === "All" || application.status === filter;

        const keyword = search.toLowerCase();

        const matchSearch =
            application.studentName.toLowerCase().includes(keyword) ||
            application.studentId.toLowerCase().includes(keyword) ||
            application.topic.toLowerCase().includes(keyword);

        return matchStatus && matchSearch;
    });

    const handleStatusChange = async (app, newStatus) => {
        const statusCode = newStatus === "Approved" ? 1 : newStatus === "Rejected" ? 2 : 0;
        setSubmitting(true);
        try {
            await topicApi.reviewRegistration(app.topicId, app.id, {
                status: statusCode,
                reviewNotes: reviewNote.trim() || `Application ${newStatus.toLowerCase()} by lecturer/supervisor.`,
            });
            await loadApplications();
            setSelectedApplication(null);
            setReviewNote("");
        } catch (err) {
            alert(err.response?.data?.message || err.message || `Failed to ${newStatus.toLowerCase()} application.`);
        } finally {
            setSubmitting(false);
        }
    };

    const getCount = (status) => {
        if (status === "All") return applications.length;
        return applications.filter((a) => a.status === status).length;
    };

    return (
        <div className="lecturer-applications-page">
            {/* Heading */}
            <div className="lecturer-applications-heading">
                <div>
                    <h1>Student Applications</h1>
                    <p>Review and manage student applications for your project topics.</p>
                </div>
            </div>

            {error && (
                <div style={{ padding: "12px 16px", background: "#fee2e2", color: "#b91c1c", borderRadius: "8px", marginBottom: "20px" }}>
                    {error}
                </div>
            )}

            {/* Statistics */}
            <div className="application-stats">
                <div className="application-stat-card">
                    <span>Total Applications</span>
                    <h2>{loading ? "..." : getCount("All")}</h2>
                </div>

                <div className="application-stat-card">
                    <span>Pending Review</span>
                    <h2>{loading ? "..." : getCount("Pending")}</h2>
                </div>

                <div className="application-stat-card">
                    <span>Approved</span>
                    <h2>{loading ? "..." : getCount("Approved")}</h2>
                </div>

                <div className="application-stat-card">
                    <span>Rejected</span>
                    <h2>{loading ? "..." : getCount("Rejected")}</h2>
                </div>
            </div>

            {/* Search Toolbar */}
            <div className="applications-toolbar">
                <div className="applications-search">
                    <span>⌕</span>
                    <input
                        type="text"
                        placeholder="Search by student name, ID or topic..."
                        value={search}
                        onChange={(e) => setSearch(e.target.value)}
                    />
                </div>
            </div>

            {/* Filter Tabs */}
            <div className="application-filter-tabs">
                {["All", "Pending", "Approved", "Rejected"].map((status) => (
                    <button
                        key={status}
                        className={filter === status ? "active" : ""}
                        onClick={() => setFilter(status)}
                        type="button"
                    >
                        {status} <span>{getCount(status)}</span>
                    </button>
                ))}
            </div>

            {/* Table */}
            <div className="applications-table-container">
                <table className="applications-table">
                    <thead>
                        <tr>
                            <th>Student</th>
                            <th>Applied Topic</th>
                            <th>Submitted Date</th>
                            <th>Status</th>
                            <th>Actions</th>
                        </tr>
                    </thead>

                    <tbody>
                        {loading ? (
                            <tr>
                                <td colSpan="5" className="applications-empty">
                                    Loading applications from backend...
                                </td>
                            </tr>
                        ) : filteredApplications.length > 0 ? (
                            filteredApplications.map((app) => (
                                <tr key={app.id}>
                                    <td>
                                        <div className="application-student">
                                            <div className="application-avatar">
                                                {(app.studentName || "ST")
                                                    .split(" ")
                                                    .map((n) => n[0])
                                                    .slice(-2)
                                                    .join("")
                                                    .toUpperCase()}
                                            </div>
                                            <div>
                                                <strong>{app.studentName}</strong>
                                                <span>{app.email}</span>
                                            </div>
                                        </div>
                                    </td>
                                    <td>
                                        <div className="application-topic">
                                            <div style={{ display: "flex", alignItems: "center", gap: "6px", flexWrap: "wrap" }}>
                                                <strong>{app.topic}</strong>
                                                {app.isStudentProposal && (
                                                    <span
                                                        style={{
                                                            fontSize: "10px",
                                                            fontWeight: "700",
                                                            padding: "2px 7px",
                                                            borderRadius: "4px",
                                                            backgroundColor: "#fef3c7",
                                                            color: "#b45309",
                                                            border: "1px solid #fde68a",
                                                            display: "inline-block"
                                                        }}
                                                        title="Student proposed topic"
                                                    >
                                                        Student Proposal
                                                    </span>
                                                )}
                                            </div>
                                            <span>{app.category}</span>
                                        </div>
                                    </td>
                                    <td>{app.submittedDate}</td>
                                    <td>
                                        <span className={`application-status ${app.status.toLowerCase()}`}>
                                            {app.status}
                                        </span>
                                    </td>
                                    <td>
                                        <button
                                            className="application-view-button"
                                            onClick={() => {
                                                setSelectedApplication(app);
                                                setReviewNote(app.note || "");
                                            }}
                                            type="button"
                                        >
                                            Review
                                        </button>
                                    </td>
                                </tr>
                            ))
                        ) : (
                            <tr>
                                <td colSpan="5" className="applications-empty">
                                    No applications found.
                                </td>
                            </tr>
                        )}
                    </tbody>
                </table>
            </div>

            {/* Detail / Review Modal */}
            {selectedApplication && (
                <div
                    className="application-modal-overlay"
                    onClick={() => !submitting && setSelectedApplication(null)}
                >
                    <div
                        className="application-detail-modal"
                        onClick={(e) => e.stopPropagation()}
                    >
                        <div className="application-modal-header">
                            <div>
                                <h2>Review Application</h2>
                                <p>Review student project application details.</p>
                            </div>
                            <button
                                type="button"
                                onClick={() => !submitting && setSelectedApplication(null)}
                                disabled={submitting}
                            >
                                ×
                            </button>
                        </div>

                        <div className="application-detail-content">
                            <div className="application-detail-row">
                                <div className="application-detail-group">
                                    <label>Student Name</label>
                                    <p>{selectedApplication.studentName}</p>
                                </div>
                                <div className="application-detail-group">
                                    <label>Email</label>
                                    <p>{selectedApplication.email}</p>
                                </div>
                            </div>

                            <div className="application-detail-group">
                                <label>Applied Topic</label>
                                <div style={{ display: "flex", alignItems: "center", gap: "8px", flexWrap: "wrap", marginTop: "4px" }}>
                                    <p style={{ margin: 0 }}>{selectedApplication.topic}</p>
                                    {selectedApplication.isStudentProposal && (
                                        <span
                                            style={{
                                                fontSize: "11px",
                                                fontWeight: "700",
                                                padding: "2px 8px",
                                                borderRadius: "4px",
                                                backgroundColor: "#fef3c7",
                                                color: "#b45309",
                                                border: "1px solid #fde68a"
                                            }}
                                        >
                                            Student Proposal
                                        </span>
                                    )}
                                </div>
                            </div>

                            <div className="application-detail-group">
                                <label>Proposal Link</label>
                                {selectedApplication.proposalUrl ? (
                                    <a
                                        href={selectedApplication.proposalUrl}
                                        target="_blank"
                                        rel="noreferrer"
                                        className="application-proposal-link"
                                    >
                                        {selectedApplication.proposalUrl} ↗
                                    </a>
                                ) : (
                                    <p className="application-no-proposal">
                                        No proposal URL provided
                                    </p>
                                )}
                            </div>

                            <div className="application-detail-group">
                                <label>Previous Notes / Remarks</label>
                                <p className="application-note">
                                    {selectedApplication.note || "No notes recorded."}
                                </p>
                            </div>

                            <div className="application-detail-group">
                                <label>Review Note / Feedback *</label>
                                <textarea
                                    rows="3"
                                    style={{
                                        width: "100%",
                                        padding: "10px",
                                        border: "1px solid #cbd5e1",
                                        borderRadius: "7px",
                                        boxSizing: "border-box",
                                        fontFamily: "inherit",
                                        fontSize: "13px",
                                    }}
                                    placeholder="Enter your comments or reason for approval / rejection..."
                                    value={reviewNote}
                                    onChange={(e) => setReviewNote(e.target.value)}
                                    disabled={submitting}
                                />
                            </div>

                            <div className="application-review-actions">
                                <button
                                    className="application-reject-button"
                                    onClick={() =>
                                        handleStatusChange(selectedApplication, "Rejected")
                                    }
                                    type="button"
                                    disabled={submitting}
                                >
                                    {submitting ? "Processing..." : "Reject"}
                                </button>
                                <button
                                    className="application-approve-button"
                                    onClick={() =>
                                        handleStatusChange(selectedApplication, "Approved")
                                    }
                                    type="button"
                                    disabled={submitting}
                                >
                                    {submitting ? "Processing..." : "Approve"}
                                </button>
                            </div>
                        </div>
                    </div>
                </div>
            )}
        </div>
    );
}

export default Applications;
