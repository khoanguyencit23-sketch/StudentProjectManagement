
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

        const keyword = search.toLowerCase();

        const matchSearch =
        application.studentName.toLowerCase().includes(keyword) ||
        application.studentId.toLowerCase().includes(keyword) ||
        application.topic.toLowerCase().includes(keyword);

        return matchStatus && matchSearch;
    });

    const handleStatusChange = (id, newStatus) => {
        setApplications((prev) =>
        prev.map((application) =>
            application.id === id
            ? { ...application, status: newStatus }
            : application
        )
        );

        setSelectedApplication(null);
    };

    const getCount = (status) => {
        if (status === "All") return applications.length;

        return applications.filter(
        (application) => application.status === status
        ).length;
    };

    return (
        <div className="lecturer-applications-page">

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
