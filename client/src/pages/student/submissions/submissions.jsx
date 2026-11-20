
import { useState } from "react";
import "./submissions.css";

const initialSubmissions = [
    {
        id: 1,
        title: "Project Proposal",
        milestone: "Project Proposal",
        deadline: "15/11/2026",
        status: "Approved",
        submittedDate: "14/11/2026",
        fileName: "Project_Proposal.pdf"
    },
    {
        id: 2,
        title: "Requirement Analysis Document",
        milestone: "Requirement Analysis",
        deadline: "15/12/2026",
        status: "Pending",
        submittedDate: "12/12/2026",
        fileName: "Requirement_Analysis.pdf"
    },
    {
        id: 3,
        title: "System Design Document",
        milestone: "System Design",
        deadline: "15/01/2027",
        status: "Not Submitted",
        submittedDate: "-",
        fileName: "-"
    },
    {
        id: 4,
        title: "Final Project Report",
        milestone: "Final Submission",
        deadline: "30/04/2027",
        status: "Not Submitted",
        submittedDate: "-",
        fileName: "-"
    }
];

function Submissions() {
    const [submissions, setSubmissions] = useState(initialSubmissions);
    const [activeFilter, setActiveFilter] = useState("All");

    const filteredSubmissions = submissions.filter((item) => {
        return activeFilter === "All" || item.status === activeFilter;
    });

    const handleFileChange = (id, file) => {
        if (!file) return;

        setSubmissions((previous) =>
            previous.map((item) =>
                item.id === id
                    ? {
                        ...item,
                        fileName: file.name,
                        status: "Ready to Submit",
                        submittedDate: "-"
                    }
                    : item
            )
        );
    };

    const handleSubmit = (id) => {
        setSubmissions((previous) =>
            previous.map((item) =>
                item.id === id && item.fileName !== "-"
                    ? {
                        ...item,
                        status: "Pending",
                        submittedDate: new Date().toLocaleDateString("en-GB")
                    }
                    : item
            )
        );

        alert("Your submission has been recorded in this demo.");
    };

    return (
        <div className="submissions-page">
            <div className="submissions-header">
                <div>
                    <h1>My Submissions</h1>
                    <p>Upload and track your project documents.</p>
                </div>
                <span className="submission-project-code">CPMS-2026-002</span>
            </div>

            <div className="submission-stats">
                <div className="submission-stat-card">
                    <span>Total Submissions</span>
                    <h2>{submissions.filter(s => s.status === "Approved" || s.status === "Pending").length}</h2>
                </div>

                <div className="submission-stat-card">
                    <span>Approved</span>
                    <h2>{submissions.filter(s => s.status === "Approved").length}</h2>
                </div>

                <div className="submission-stat-card">
                    <span>Pending Review</span>
                    <h2>{submissions.filter(s => s.status === "Pending").length}</h2>
                </div>

                <div className="submission-stat-card">
                    <span>Not Submitted</span>
                    <h2>{submissions.filter(s => s.status === "Not Submitted").length}</h2>
                </div>
            </div>

            <section className="submission-panel">
                <div className="submission-toolbar">
                    <div>
                        <h2>Submission Requirements</h2>
                        <p>Upload the required documents for each milestone.</p>
                    </div>

                    <div className="submission-filters">
                        {["All", "Approved", "Pending", "Not Submitted", "Ready to Submit"].map((filter) => (
                            <button
                                key={filter}
                                className={activeFilter === filter ? "active" : ""}
                                onClick={() => setActiveFilter(filter)}
                            >
                                {filter}
                            </button>
                        ))}
                    </div>
                </div>

                <div className="submission-list">
                    {filteredSubmissions.length > 0 ? (
                        filteredSubmissions.map((item) => (
                            <div className="submission-card" key={item.id}>
                                <div className="submission-card-info">
                                    <div className="submission-file-icon">PDF</div>

                                    <div className="submission-card-text">
                                        <h3>{item.title}</h3>
                                        <p>Milestone: {item.milestone}</p>
                                        <div className="submission-file-details">
                                            <span>File: {item.fileName}</span>
                                            <span>Deadline: {item.deadline}</span>
                                            <span>Submitted: {item.submittedDate}</span>
                                        </div>
                                    </div>
                                </div>

                                <div className="submission-card-actions">
                                    <span className={`submission-status ${item.status.toLowerCase().replaceAll(" ", "-")}`}>
                                        {item.status}
                                    </span>

                                    {item.status !== "Approved" && (
                                        <div className="submission-upload-actions">
                                            <label className="submission-upload-btn">
                                                Choose File
                                                <input
                                                    type="file"
                                                    accept=".pdf,.doc,.docx,.ppt,.pptx,.zip"
                                                    onChange={(event) => handleFileChange(item.id, event.target.files[0])}
                                                />
                                            </label>

                                            {item.fileName !== "-" && item.status !== "Pending" && (
                                                <button
                                                    className="submission-submit-btn"
                                                    onClick={() => handleSubmit(item.id)}
                                                >
                                                    Submit
                                                </button>
                                            )}
                                        </div>
                                    )}
                                </div>
                            </div>
                        ))
                    ) : (
                        <p className="submission-empty">No submissions found.</p>
                    )}
                </div>
            </section>
        </div>
    );
}

export default Submissions;
