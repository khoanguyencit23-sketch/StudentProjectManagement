<<<<<<< HEAD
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
=======

    import { useState } from "react";
import "./applications.css";

    const initialApplications = [
    {
        id: 1,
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
        id: 2,
        studentName: "Tran Minh Anh",
        studentId: "2331200018",
        email: "anh.tran@eiu.edu.vn",
        topic: "AI-based Student Recommendation System",
        category: "Artificial Intelligence",
        submittedDate: "16/11/2026",
        status: "Approved",
        proposalUrl: "https://drive.google.com/",
        note: "I have experience with Python and machine learning. I would love to work on this topic.",
    },
    {
        id: 3,
        studentName: "Le Hoang Nam",
        studentId: "2331200035",
        email: "nam.le@eiu.edu.vn",
        topic: "E-commerce Platform",
        category: "Web Development",
        submittedDate: "15/11/2026",
        status: "Rejected",
        proposalUrl: "",
        note: "I am interested in web development and have experience with React.",
    },
    {
        id: 4,
        studentName: "Pham Gia Bao",
        studentId: "2331200042",
        email: "bao.pham@eiu.edu.vn",
        topic: "AI-based Student Recommendation System",
        category: "Artificial Intelligence",
        submittedDate: "17/11/2026",
        status: "Pending",
        proposalUrl: "",
        note: "I would like to learn more about recommendation systems.",
    },
    ];

    function Applications() {
    const [applications, setApplications] = useState(initialApplications);
    const [filter, setFilter] = useState("All");
    const [search, setSearch] = useState("");
    const [selectedApplication, setSelectedApplication] = useState(null);

    const filteredApplications = applications.filter((application) => {
        const matchStatus =
        filter === "All" || application.status === filter;
>>>>>>> afe8e1ea225358afa79b48ab017aa68fe5c97ce9

        const keyword = search.toLowerCase();

        const matchSearch =
<<<<<<< HEAD
            application.studentName.toLowerCase().includes(keyword) ||
            application.studentId.toLowerCase().includes(keyword) ||
            application.topic.toLowerCase().includes(keyword);
=======
        application.studentName.toLowerCase().includes(keyword) ||
        application.studentId.toLowerCase().includes(keyword) ||
        application.topic.toLowerCase().includes(keyword);
>>>>>>> afe8e1ea225358afa79b48ab017aa68fe5c97ce9

        return matchStatus && matchSearch;
    });

<<<<<<< HEAD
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
=======
    const handleStatusChange = (id, newStatus) => {
        setApplications((prev) =>
        prev.map((application) =>
            application.id === id
            ? { ...application, status: newStatus }
            : application
        )
        );

        setSelectedApplication(null);
>>>>>>> afe8e1ea225358afa79b48ab017aa68fe5c97ce9
    };

    const getCount = (status) => {
        if (status === "All") return applications.length;
<<<<<<< HEAD
        return applications.filter((a) => a.status === status).length;
=======

        return applications.filter(
        (application) => application.status === status
        ).length;
>>>>>>> afe8e1ea225358afa79b48ab017aa68fe5c97ce9
    };

    return (
        <div className="lecturer-applications-page">
<<<<<<< HEAD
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
=======

        {/* Page Heading */}
        <div className="lecturer-applications-heading">
            <div>
            <h1>Student Applications</h1>
            <p>
                Review and manage student applications for your project topics.
            </p>
            </div>
        </div>

        {/* Statistics */}
        <div className="application-stats">

            <div className="application-stat-card">
            <span>Total Applications</span>
            <h2>{getCount("All")}</h2>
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

        {/* Search */}
        <div className="applications-toolbar">
            <div className="applications-search">
            <span>⌕</span>
            <input
                type="text"
                placeholder="Search student or topic..."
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
                type="button"
                className={filter === status ? "active" : ""}
                onClick={() => setFilter(status)}
            >
                {status}
                <span>{getCount(status)}</span>
            </button>
            ))}
        </div>

        {/* Applications Table */}
        <div className="applications-table-container">
            <table className="applications-table">
            <thead>
                <tr>
                <th>Student</th>
                <th>Project Topic</th>
                <th>Submitted Date</th>
                <th>Status</th>
                <th>Action</th>
                </tr>
            </thead>

            <tbody>
                {filteredApplications.length > 0 ? (
                filteredApplications.map((application) => (
                    <tr key={application.id}>
                    <td>
                        <div className="application-student">
                        <div className="application-avatar">
                            {application.studentName.charAt(0)}
                        </div>

                        <div>
                            <strong>{application.studentName}</strong>
                            <span>{application.studentId}</span>
                        </div>
                        </div>
                    </td>

                    <td>
                        <div className="application-topic">
                        <strong>{application.topic}</strong>
                        <span>{application.category}</span>
                        </div>
                    </td>

                    <td>{application.submittedDate}</td>

                    <td>
                        <span
                        className={`application-status ${application.status.toLowerCase()}`}
                        >
                        {application.status}
                        </span>
                    </td>

                    <td>
                        <button
                        type="button"
                        className="application-view-button"
                        onClick={() =>
                            setSelectedApplication(application)
                        }
                        >
                        View Details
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

        {/* Application Detail Modal */}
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
                    <h2>Application Details</h2>
                    <p>Review the student's application information.</p>
                </div>

                <button
                    type="button"
                    onClick={() => setSelectedApplication(null)}
                >
                    &times;
                </button>
                </div>

                <div className="application-detail-content">

                <div className="application-detail-group">
                    <label>Student Name</label>
                    <p>{selectedApplication.studentName}</p>
                </div>

                <div className="application-detail-row">
                    <div className="application-detail-group">
                    <label>Student ID</label>
                    <p>{selectedApplication.studentId}</p>
                    </div>

                    <div className="application-detail-group">
                    <label>Email</label>
                    <p>{selectedApplication.email}</p>
                    </div>
                </div>

                <div className="application-detail-group">
                    <label>Project Topic</label>
                    <p>{selectedApplication.topic}</p>
                </div>

                <div className="application-detail-row">
                    <div className="application-detail-group">
                    <label>Category</label>
                    <p>{selectedApplication.category}</p>
                    </div>

                    <div className="application-detail-group">
                    <label>Submitted Date</label>
                    <p>{selectedApplication.submittedDate}</p>
                    </div>
                </div>

                <div className="application-detail-group">
                    <label>Proposal URL</label>

                    {selectedApplication.proposalUrl ? (
                    <a
                        href={selectedApplication.proposalUrl}
                        target="_blank"
                        rel="noopener noreferrer"
                        className="application-proposal-link"
                    >
                        View Student Proposal ↗
                    </a>
                    ) : (
                    <p className="application-no-proposal">
                        No proposal attached.
                    </p>
                    )}
                </div>

                <div className="application-detail-group">
                    <label>Note to Lecturer</label>
                    <div className="application-note">
                    {selectedApplication.note || "No additional note provided."}
                    </div>
                </div>

                <div className="application-detail-group">
                    <label>Current Status</label>
                    <span
                    className={`application-status ${selectedApplication.status.toLowerCase()}`}
                    >
                    {selectedApplication.status}
                    </span>
                </div>

                </div>

                {/* Review Actions */}
                {selectedApplication.status === "Pending" && (
                <div className="application-review-actions">
                    <button
                    type="button"
                    className="application-reject-button"
                    onClick={() =>
                        handleStatusChange(
                        selectedApplication.id,
                        "Rejected"
                        )
                    }
                    >
                    Reject
                    </button>

                    <button
                    type="button"
                    className="application-approve-button"
                    onClick={() =>
                        handleStatusChange(
                        selectedApplication.id,
                        "Approved"
                        )
                    }
                    >
                    Approve
                    </button>
                </div>
                )}

            </div>
            </div>
        )}

        </div>
    );
    }

    export default Applications;
>>>>>>> afe8e1ea225358afa79b48ab017aa68fe5c97ce9
