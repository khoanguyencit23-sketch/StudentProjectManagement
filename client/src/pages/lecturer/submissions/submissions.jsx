
import { useMemo, useState } from "react";
import "./submissions.css";

const initialSubmissions = [
    {
        id: 1,
        project: "AI-based Student Recommendation System",
        team: "AI Innovators",
        document: "Project Proposal",
        submittedBy: "Nguyen Van A",
        submittedDate: "2026-11-14",
        status: "Pending Review",
        score: "",
        feedback: "",
    },
    {
        id: 2,
        project: "E-commerce Platform",
        team: "Web Masters",
        document: "Requirement Analysis Document",
        submittedBy: "Pham Thi D",
        submittedDate: "2026-11-13",
        status: "Reviewed",
        score: "8.5",
        feedback: "Good analysis. Please improve the system requirements.",
    },
    {
        id: 3,
        project: "Smart Home IoT System",
        team: "Smart Living",
        document: "System Design Document",
        submittedBy: "Hoang Van G",
        submittedDate: "2026-11-12",
        status: "Pending Review",
        score: "",
        feedback: "",
    },
    {
        id: 4,
        project: "Cloud-based Learning Management System",
        team: "Cloud Builders",
        document: "Project Proposal",
        submittedBy: "Tran Van I",
        submittedDate: "2026-11-10",
        status: "Revision Required",
        score: "6.0",
        feedback: "Please clarify the project objectives and scope.",
    },
    {
        id: 5,
        project: "AI-based Student Recommendation System",
        team: "AI Innovators",
        document: "Requirement Analysis Document",
        submittedBy: "Nguyen Van A",
        submittedDate: "2026-11-09",
        status: "Reviewed",
        score: "9.0",
        feedback: "Excellent work. The requirements are clearly presented.",
    },
];

function formatDate(date) {
    return new Date(`${date}T00:00:00`).toLocaleDateString("en-GB");
}

function LecturerSubmissions() {
    const [submissions, setSubmissions] = useState(initialSubmissions);
    const [search, setSearch] = useState("");
    const [filter, setFilter] = useState("All");
    const [selectedSubmission, setSelectedSubmission] = useState(null);

    const [score, setScore] = useState("");
    const [feedback, setFeedback] = useState("");
    const [reviewStatus, setReviewStatus] = useState("Reviewed");
    const [message, setMessage] = useState("");

    const filteredSubmissions = useMemo(() => {
        return submissions.filter((item) => {
            const keyword = search.toLowerCase();

            const matchesSearch =
                item.project.toLowerCase().includes(keyword) ||
                item.team.toLowerCase().includes(keyword) ||
                item.document.toLowerCase().includes(keyword) ||
                item.submittedBy.toLowerCase().includes(keyword);

            const matchesFilter =
                filter === "All" || item.status === filter;

            return matchesSearch && matchesFilter;
        });
    }, [submissions, search, filter]);

    const pendingCount = submissions.filter(
        (item) => item.status === "Pending Review"
    ).length;

    const reviewedCount = submissions.filter(
        (item) => item.status === "Reviewed"
    ).length;

    const revisionCount = submissions.filter(
        (item) => item.status === "Revision Required"
    ).length;

    const openReview = (item) => {
        setSelectedSubmission(item);
        setScore(item.score);
        setFeedback(item.feedback);
        setReviewStatus(
            item.status === "Revision Required"
                ? "Revision Required"
                : "Reviewed"
        );
        setMessage("");
    };

    const saveReview = () => {
        if (score === "" || Number(score) < 0 || Number(score) > 10) {
            setMessage("Please enter a valid score between 0 and 10.");
            return;
        }

        if (!feedback.trim()) {
            setMessage("Please enter your feedback.");
            return;
        }

        setSubmissions((previous) =>
            previous.map((item) =>
                item.id === selectedSubmission.id
                    ? {
                        ...item,
                        score: score,
                        feedback: feedback,
                        status: reviewStatus,
                    }
                    : item
            )
        );

        setSelectedSubmission(null);
        setMessage("");
    };

    return (
        <div className="lecturer-submissions">
            <div className="ls-page-header">
                <div>
                    <h1>Submissions & Feedback</h1>
                    <p>Review student submissions and provide feedback.</p>
                </div>
            </div>

            <div className="ls-stat-grid">
                <div className="ls-stat-card">
                    <div className="ls-stat-icon blue">▤</div>
                    <div>
                        <p>Total Submissions</p>
                        <h2>{submissions.length}</h2>
                    </div>
                </div>

                <div className="ls-stat-card">
                    <div className="ls-stat-icon orange">◷</div>
                    <div>
                        <p>Pending Review</p>
                        <h2>{pendingCount}</h2>
                    </div>
                </div>

                <div className="ls-stat-card">
                    <div className="ls-stat-icon green">✓</div>
                    <div>
                        <p>Reviewed</p>
                        <h2>{reviewedCount}</h2>
                    </div>
                </div>

                <div className="ls-stat-card">
                    <div className="ls-stat-icon red">↻</div>
                    <div>
                        <p>Revision Required</p>
                        <h2>{revisionCount}</h2>
                    </div>
                </div>
            </div>

            <div className="ls-content-card">
                <div className="ls-content-heading">
                    <div>
                        <h2>Student Submissions</h2>
                        <p>Manage and evaluate submitted project documents.</p>
                    </div>
                    <span>{filteredSubmissions.length} results</span>
                </div>

                <div className="ls-toolbar">
                    <div className="ls-search">
                        <span>⌕</span>
                        <input
                            type="text"
                            placeholder="Search project, team or document..."
                            value={search}
                            onChange={(e) => setSearch(e.target.value)}
                        />
                    </div>

                    <select
                        value={filter}
                        onChange={(e) => setFilter(e.target.value)}
                    >
                        <option value="All">All Status</option>
                        <option value="Pending Review">Pending Review</option>
                        <option value="Reviewed">Reviewed</option>
                        <option value="Revision Required">Revision Required</option>
                    </select>
                </div>

                <div className="ls-table-wrapper">
                    <table className="ls-table">
                        <thead>
                            <tr>
                                <th>PROJECT / TEAM</th>
                                <th>DOCUMENT</th>
                                <th>SUBMITTED BY</th>
                                <th>SUBMITTED DATE</th>
                                <th>SCORE</th>
                                <th>STATUS</th>
                                <th>ACTION</th>
                            </tr>
                        </thead>

                        <tbody>
                            {filteredSubmissions.map((item) => (
                                <tr key={item.id}>
                                    <td>
                                        <strong>{item.project}</strong>
                                        <small>{item.team}</small>
                                    </td>
                                    <td>{item.document}</td>
                                    <td>{item.submittedBy}</td>
                                    <td>{formatDate(item.submittedDate)}</td>
                                    <td>
                                        {item.score
                                            ? `${item.score}/10`
                                            : "—"}
                                    </td>
                                    <td>
                                        <span
                                            className={`ls-status ${item.status
                                                .toLowerCase()
                                                .replaceAll(" ", "-")}`}
                                        >
                                            {item.status}
                                        </span>
                                    </td>
                                    <td>
                                        <button
                                            className="ls-review-btn"
                                            onClick={() => openReview(item)}
                                        >
                                            {item.status === "Pending Review"
                                                ? "Review"
                                                : "View / Edit"}
                                        </button>
                                    </td>
                                </tr>
                            ))}

                            {filteredSubmissions.length === 0 && (
                                <tr>
                                    <td colSpan="7" className="ls-empty">
                                        No submissions found.
                                    </td>
                                </tr>
                            )}
                        </tbody>
                    </table>
                </div>
            </div>

            {selectedSubmission && (
                <div
                    className="ls-modal-overlay"
                    onClick={() => setSelectedSubmission(null)}
                >
                    <div
                        className="ls-modal"
                        onClick={(e) => e.stopPropagation()}
                    >
                        <div className="ls-modal-header">
                            <div>
                                <h2>Review Submission</h2>
                                <p>
                                    Evaluate the submitted document and provide
                                    feedback.
                                </p>
                            </div>
                            <button
                                onClick={() => setSelectedSubmission(null)}
                            >
                                ×
                            </button>
                        </div>

                        <div className="ls-submission-info">
                            <div>
                                <span>Project</span>
                                <strong>{selectedSubmission.project}</strong>
                            </div>
                            <div>
                                <span>Team</span>
                                <strong>{selectedSubmission.team}</strong>
                            </div>
                            <div>
                                <span>Document</span>
                                <strong>{selectedSubmission.document}</strong>
                            </div>
                            <div>
                                <span>Submitted By</span>
                                <strong>{selectedSubmission.submittedBy}</strong>
                            </div>
                            <div>
                                <span>Submitted Date</span>
                                <strong>
                                    {formatDate(selectedSubmission.submittedDate)}
                                </strong>
                            </div>
                        </div>

                        <div className="ls-review-form">
                            <label htmlFor="ls-score">Score (0–10)</label>
                            <input
                                id="ls-score"
                                type="number"
                                min="0"
                                max="10"
                                step="0.5"
                                placeholder="Enter score"
                                value={score}
                                onChange={(e) => setScore(e.target.value)}
                            />

                            <label htmlFor="ls-feedback">Feedback</label>
                            <textarea
                                id="ls-feedback"
                                rows="4"
                                placeholder="Write your feedback for the student team..."
                                value={feedback}
                                onChange={(e) => setFeedback(e.target.value)}
                            />

                            <label htmlFor="ls-review-status">Review Result</label>
                            <select
                                id="ls-review-status"
                                value={reviewStatus}
                                onChange={(e) => setReviewStatus(e.target.value)}
                            >
                                <option value="Reviewed">Reviewed</option>
                                <option value="Revision Required">
                                    Revision Required
                                </option>
                            </select>

                            {message && (
                                <p className="ls-error-message">{message}</p>
                            )}
                        </div>

                        <div className="ls-modal-actions">
                            <button
                                className="ls-cancel-btn"
                                onClick={() => setSelectedSubmission(null)}
                            >
                                Cancel
                            </button>
                            <button
                                className="ls-save-btn"
                                onClick={saveReview}
                            >
                                Save Review
                            </button>
                        </div>
                    </div>
                </div>
            )}
        </div>
    );
}

export default LecturerSubmissions;
