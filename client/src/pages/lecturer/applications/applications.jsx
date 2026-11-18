import { useState, useEffect } from "react";
import { topicApi } from "../../../services/api";
import "./applications.css";

const defaultApplications = [
    {
        id: "1",
        topicId: "t1",
        studentName: "Nguyen Trong Hieu",
        studentId: "2331200026",
        email: "hieu.nguyen@eiu.edu.vn",
        topic: "AI-based Student Recommendation System",
        category: "Artificial Intelligence",
        submittedDate: "17/11/2026",
        status: "Pending",
        proposalUrl: "https://drive.google.com/",
        note: "I am interested in Artificial Intelligence and would like to develop this project to improve my practical skills.",
    },
    {
        id: "2",
        topicId: "t1",
        studentName: "Tran Minh Anh",
        studentId: "2331200018",
        email: "anh.tran@eiu.edu.vn",
        topic: "AI-based Student Recommendation System",
        category: "Artificial Intelligence",
        submittedDate: "16/11/2026",
        status: "Approved",
        proposalUrl: "https://drive.google.com/",
        note: "I have experience with Python and machine learning.",
    },
];

function Applications() {
    const [applications, setApplications] = useState([]);
    const [loading, setLoading] = useState(true);
    const [filter, setFilter] = useState("All");
    const [search, setSearch] = useState("");
    const [selectedApplication, setSelectedApplication] = useState(null);
    const [reviewNote, setReviewNote] = useState("");

    const loadApplications = async () => {
        setLoading(true);
        try {
            const res = await topicApi.getAllApplications();
            const items = res.data?.data || res.data || [];
            if (Array.isArray(items) && items.length > 0) {
                setApplications(
                    items.map((app) => ({
                        id: app.id,
                        topicId: app.topicId,
                        studentName: app.studentName || "Student",
                        studentId: String(app.studentId).slice(0, 8),
                        email: app.studentEmail || "",
                        topic: app.topicTitle || "Topic",
                        category: "Computer Science",
                        submittedDate: app.createdAt ? new Date(app.createdAt).toLocaleDateString() : "N/A",
                        status: app.status === 1 || app.status === "Approved" ? "Approved"
                              : app.status === 2 || app.status === "Rejected" ? "Rejected" : "Pending",
                        proposalUrl: app.proposalUrl || "",
                        note: app.reviewNotes || "",
                    }))
                );
            } else {
                setApplications(defaultApplications);
            }
        } catch (err) {
            console.warn("Could not fetch lecturer applications, fallback:", err.message);
            setApplications(defaultApplications);
        } finally {
            setLoading(false);
        }
    };

    useEffect(() => {
        loadApplications();
    }, []);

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
        try {
            await topicApi.reviewRegistration(app.topicId, app.id, {
                status: statusCode,
                reviewNotes: reviewNote.trim() || `Application ${newStatus.toLowerCase()} by lecturer.`,
            });
            await loadApplications();
        } catch (err) {
            // Local state fallback
            setApplications((prev) =>
                prev.map((item) =>
                    item.id === app.id ? { ...item, status: newStatus } : item
                )
            );
        }
        setSelectedApplication(null);
        setReviewNote("");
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

            {/* Statistics */}
            <div className="application-stats">
                <div className="application-stat-card">
                    <span>Total Applications</span>
                    <h2>{loading ? "..." : getCount("All")}</h2>
                </div>

                <div className="application-stat-card">
                    <span>Pending Review</span>
                    <h2>{getCount("Pending")}</h2>
                </div>

                <div className="application-stat-card">
                    <span>Approved</span>
                    <h2>{getCount("Approved")}</h2>
                </div>

                <div className="application-stat-card">
                    <span>Rejected</span>
                    <h2>{getCount("Rejected")}</h2>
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
                                            <strong>{app.topic}</strong>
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
                    onClick={() => setSelectedApplication(null)}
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
                                onClick={() => setSelectedApplication(null)}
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
                                <p>{selectedApplication.topic}</p>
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
                                <label>Student Note / Statement</label>
                                <p className="application-note">
                                    {selectedApplication.note || "No statement provided."}
                                </p>
                            </div>

                            <div className="application-detail-group">
                                <label>Review Note / Feedback</label>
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
                                />
                            </div>

                            <div className="application-review-actions">
                                <button
                                    className="application-reject-button"
                                    onClick={() =>
                                        handleStatusChange(selectedApplication, "Rejected")
                                    }
                                    type="button"
                                >
                                    Reject Application
                                </button>
                                <button
                                    className="application-approve-button"
                                    onClick={() =>
                                        handleStatusChange(selectedApplication, "Approved")
                                    }
                                    type="button"
                                >
                                    Approve Application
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
