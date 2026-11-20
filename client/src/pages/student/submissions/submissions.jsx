<<<<<<< HEAD
import { useState, useEffect } from "react";
import { submissionApi, milestoneApi, topicApi } from "../../../services/api";
import "./submissions.css";

export default function StudentSubmissions() {
    const [approvedApp, setApprovedApp] = useState(null);
    const [milestones, setMilestones] = useState([]);
    const [submissionsMap, setSubmissionsMap] = useState({}); // milestoneId -> submission
    const [loading, setLoading] = useState(true);
    const [error, setError] = useState("");
    const [successMsg, setSuccessMsg] = useState("");

    // Submit Modal
    const [isSubmitModalOpen, setIsSubmitModalOpen] = useState(false);
    const [targetMilestone, setTargetMilestone] = useState(null);
    const [submissionUrl, setSubmissionUrl] = useState("");
    const [submissionNote, setSubmissionNote] = useState("");
    const [submitting, setSubmitting] = useState(false);

    const loadData = async () => {
        setLoading(true);
        setError("");
        try {
            const appRes = await topicApi.getMyApplications();
            const apps = appRes.data?.data || appRes.data || [];
            const approved = apps.find(a => a.status === 1 || a.status === "Approved");

            if (!approved) {
                setApprovedApp(null);
                setMilestones([]);
                return;
            }

            setApprovedApp(approved);

            // Tải milestones của topic
            const msRes = await milestoneApi.getMilestones({ topicId: approved.topicId });
            const msItems = msRes.data?.data || msRes.data || [];
            setMilestones(msItems);

            // Tải bài nộp cho từng milestone
            const map = {};
            await Promise.all(
                msItems.map(async (m) => {
                    try {
                        const subRes = await submissionApi.getSubmissions({ milestoneId: m.id });
                        const subs = subRes.data?.data || subRes.data || [];
                        if (subs.length > 0) {
                            map[m.id] = subs[0]; // Bài nộp của sinh viên cho milestone này
                        }
                    } catch {
                        // ignore error per milestone
                    }
                })
            );
            setSubmissionsMap(map);
        } catch (err) {
            setError(err.response?.data?.message || "Failed to load submissions.");
        } finally {
            setLoading(false);
        }
    };

    useEffect(() => {
        loadData();
    }, []);

    const handleOpenSubmitModal = (m) => {
        setTargetMilestone(m);
        const existing = submissionsMap[m.id];
        setSubmissionUrl(existing?.submissionUrl || "");
        setSubmissionNote(existing?.note || "");
        setIsSubmitModalOpen(true);
    };

    const handleSubmitWork = async (e) => {
        e.preventDefault();
        if (!submissionUrl.trim().startsWith("http://") && !submissionUrl.trim().startsWith("https://")) {
            setError("Submission URL must start with http:// or https:// (valid web or drive link).");
            return;
        }

        setSubmitting(true);
        setError("");
        setSuccessMsg("");

        try {
            await submissionApi.createSubmission({
                milestoneId: targetMilestone.id,
                submissionUrl: submissionUrl.trim(),
                note: submissionNote.trim()
            });

            setSuccessMsg("Deliverable submitted successfully.");
            setIsSubmitModalOpen(false);
            loadData();
        } catch (err) {
            setError(err.response?.data?.message || "Failed to submit deliverable.");
        } finally {
            setSubmitting(false);
        }
    };

    const getStatusText = (status) => {
        if (status === 1 || status === "Approved") return "Approved";
        if (status === 2 || status === "Rejected") return "Rejected";
        return "Pending";
    };

    const totalSubmissions = Object.keys(submissionsMap).length;
    const approvedCount = Object.values(submissionsMap).filter(s => getStatusText(s.status) === "Approved").length;
    const pendingCount = Object.values(submissionsMap).filter(s => getStatusText(s.status) === "Pending").length;
    const notSubmittedCount = milestones.length - totalSubmissions;

=======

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

>>>>>>> afe8e1ea225358afa79b48ab017aa68fe5c97ce9
    return (
        <div className="submissions-page">
            <div className="submissions-header">
                <div>
                    <h1>My Submissions</h1>
<<<<<<< HEAD
                    <p>Submit deliverable links for your capstone project milestones and track lecturer feedback.</p>
                </div>
                {approvedApp && (
                    <span className="submission-project-code">{approvedApp.topicTitle}</span>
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

            <div className="submission-stats">
                <div className="submission-stat-card">
                    <span>Total Submissions</span>
                    <h2>{totalSubmissions}</h2>
                </div>
                <div className="submission-stat-card">
                    <span>Approved</span>
                    <h2 style={{ color: "#16a34a" }}>{approvedCount}</h2>
                </div>
                <div className="submission-stat-card">
                    <span>Pending Review</span>
                    <h2 style={{ color: "#ea580c" }}>{pendingCount}</h2>
                </div>
                <div className="submission-stat-card">
                    <span>Not Submitted</span>
                    <h2 style={{ color: "#dc2626" }}>{notSubmittedCount > 0 ? notSubmittedCount : 0}</h2>
                </div>
            </div>

            {loading ? (
                <p style={{ color: "#64748b" }}>Loading your submissions...</p>
            ) : !approvedApp ? (
                <div style={{ background: "white", border: "1px solid #e2e8f0", borderRadius: "12px", padding: "40px 20px", textAlign: "center" }}>
                    <div style={{ fontSize: "36px", marginBottom: "12px" }}>📋</div>
                    <h3 style={{ color: "#1e293b", margin: "0 0 8px 0" }}>No Approved Project Registration</h3>
                    <p style={{ color: "#64748b", fontSize: "14px", margin: 0, maxWidth: "450px", marginLeft: "auto", marginRight: "auto" }}>
                        You must be accepted into an approved capstone topic before you can view milestones and submit project deliverables.
                    </p>
                </div>
            ) : milestones.length === 0 ? (
                <div style={{ background: "white", border: "1px solid #e2e8f0", borderRadius: "12px", padding: "40px 20px", textAlign: "center" }}>
                    <p style={{ color: "#64748b", margin: 0 }}>
                        Your supervisor has not created any milestones for this topic yet.
                    </p>
                </div>
            ) : (
                <div style={{ background: "white", border: "1px solid #e2e8f0", borderRadius: "12px", padding: "24px" }}>
                    <table style={{ width: "100%", borderCollapse: "collapse" }}>
                        <thead>
                            <tr style={{ background: "#f8fafc", color: "#475569", fontSize: "13px", textAlign: "left" }}>
                                <th style={{ padding: "12px 14px", borderBottom: "1px solid #e2e8f0" }}>#</th>
                                <th style={{ padding: "12px 14px", borderBottom: "1px solid #e2e8f0" }}>Milestone</th>
                                <th style={{ padding: "12px 14px", borderBottom: "1px solid #e2e8f0" }}>Deadline</th>
                                <th style={{ padding: "12px 14px", borderBottom: "1px solid #e2e8f0" }}>Submitted URL</th>
                                <th style={{ padding: "12px 14px", borderBottom: "1px solid #e2e8f0" }}>Status</th>
                                <th style={{ padding: "12px 14px", borderBottom: "1px solid #e2e8f0" }}>Lecturer Notes</th>
                                <th style={{ padding: "12px 14px", borderBottom: "1px solid #e2e8f0" }}>Actions</th>
                            </tr>
                        </thead>
                        <tbody>
                            {milestones.map((m) => {
                                const sub = submissionsMap[m.id];
                                const statusStr = sub ? getStatusText(sub.status) : "Not Submitted";
                                const isPassed = new Date(m.deadline) < new Date();
                                const isApproved = statusStr === "Approved";

                                return (
                                    <tr key={m.id} style={{ borderBottom: "1px solid #f1f5f9", fontSize: "14px" }}>
                                        <td style={{ padding: "12px 14px", color: "#64748b" }}>{m.orderIndex}</td>
                                        <td style={{ padding: "12px 14px" }}>
                                            <strong>{m.title}</strong>
                                            {m.description && (
                                                <div style={{ fontSize: "12px", color: "#64748b", marginTop: "2px" }}>
                                                    {m.description}
                                                </div>
                                            )}
                                        </td>
                                        <td style={{ padding: "12px 14px" }}>
                                            {new Date(m.deadline).toLocaleDateString()}
                                            {isPassed && !isApproved && (
                                                <span style={{ display: "block", fontSize: "11px", color: "#dc2626", fontWeight: "600" }}>
                                                    Passed
                                                </span>
                                            )}
                                        </td>
                                        <td style={{ padding: "12px 14px" }}>
                                            {sub ? (
                                                <a
                                                    href={sub.submissionUrl}
                                                    target="_blank"
                                                    rel="noreferrer"
                                                    style={{ color: "#2563eb", textDecoration: "underline", wordBreak: "break-all" }}
                                                >
                                                    {sub.submissionUrl}
                                                </a>
                                            ) : (
                                                <span style={{ color: "#94a3b8" }}>—</span>
                                            )}
                                        </td>
                                        <td style={{ padding: "12px 14px" }}>
                                            <span style={{
                                                padding: "3px 8px",
                                                borderRadius: "4px",
                                                fontSize: "12px",
                                                fontWeight: "600",
                                                background:
                                                    statusStr === "Approved" ? "#dcfce7"
                                                    : statusStr === "Rejected" ? "#fee2e2"
                                                    : statusStr === "Pending" ? "#fef9c3"
                                                    : "#f1f5f9",
                                                color:
                                                    statusStr === "Approved" ? "#15803d"
                                                    : statusStr === "Rejected" ? "#b91c1c"
                                                    : statusStr === "Pending" ? "#854d0e"
                                                    : "#64748b"
                                            }}>
                                                {statusStr}
                                            </span>
                                        </td>
                                        <td style={{ padding: "12px 14px", color: "#475569", fontSize: "13px" }}>
                                            {sub?.reviewNotes || "—"}
                                        </td>
                                        <td style={{ padding: "12px 14px" }}>
                                            {!isApproved && (
                                                <button
                                                    onClick={() => handleOpenSubmitModal(m)}
                                                    style={{
                                                        background: "#2563eb",
                                                        color: "white",
                                                        border: "none",
                                                        padding: "6px 14px",
                                                        borderRadius: "6px",
                                                        cursor: "pointer",
                                                        fontSize: "12px",
                                                        fontWeight: "600"
                                                    }}
                                                >
                                                    {sub ? "Resubmit" : "Submit"}
                                                </button>
                                            )}
                                        </td>
                                    </tr>
                                );
                            })}
                        </tbody>
                    </table>
                </div>
            )}

            {/* Modal Submit Work */}
            {isSubmitModalOpen && targetMilestone && (
                <div style={{ position: "fixed", top: 0, left: 0, right: 0, bottom: 0, background: "rgba(15, 23, 42, 0.45)", display: "flex", alignItems: "center", justifyContent: "center", zIndex: 1000, padding: "20px" }}>
                    <div style={{ background: "white", padding: "24px", borderRadius: "12px", width: "100%", maxWidth: "520px", boxShadow: "0 20px 25px -5px rgba(0,0,0,0.1)" }}>
                        <div style={{ display: "flex", justifyContent: "space-between", alignItems: "center", marginBottom: "16px", borderBottom: "1px solid #e2e8f0", paddingBottom: "10px" }}>
                            <h2 style={{ margin: 0, fontSize: "18px", color: "#1e293b" }}>
                                Submit Deliverable: {targetMilestone.title}
                            </h2>
                            <button onClick={() => setIsSubmitModalOpen(false)} style={{ background: "transparent", border: "none", fontSize: "18px", cursor: "pointer", color: "#94a3b8" }}>✕</button>
                        </div>
                        <form onSubmit={handleSubmitWork}>
                            <p style={{ color: "#64748b", fontSize: "13px", marginTop: 0 }}>
                                Deadline: <strong>{new Date(targetMilestone.deadline).toLocaleDateString()}</strong>
                            </p>

                            <div style={{ marginBottom: "16px" }}>
                                <label style={{ display: "block", fontSize: "13px", fontWeight: "600", marginBottom: "6px", color: "#334155" }}>
                                    Submission URL (GitHub, Google Drive, OneDrive) *
                                </label>
                                <input
                                    type="url"
                                    required
                                    value={submissionUrl}
                                    onChange={(e) => setSubmissionUrl(e.target.value)}
                                    placeholder="https://github.com/... or https://drive.google.com/..."
                                    style={{ width: "100%", padding: "10px", border: "1px solid #cbd5e1", borderRadius: "6px", boxSizing: "border-box" }}
                                />
                            </div>

                            <div style={{ marginBottom: "20px" }}>
                                <label style={{ display: "block", fontSize: "13px", fontWeight: "600", marginBottom: "6px", color: "#334155" }}>
                                    Note to Lecturer
                                </label>
                                <textarea
                                    value={submissionNote}
                                    onChange={(e) => setSubmissionNote(e.target.value)}
                                    placeholder="Any specific note regarding this submission..."
                                    style={{ width: "100%", padding: "10px", border: "1px solid #cbd5e1", borderRadius: "6px", minHeight: "80px", boxSizing: "border-box" }}
                                />
                            </div>

                            <div style={{ display: "flex", justifyContent: "flex-end", gap: "10px" }}>
                                <button
                                    type="button"
                                    onClick={() => setIsSubmitModalOpen(false)}
                                    style={{ padding: "8px 16px", background: "#f1f5f9", border: "none", borderRadius: "6px", cursor: "pointer", color: "#475569" }}
                                >
                                    Cancel
                                </button>
                                <button
                                    type="submit"
                                    disabled={submitting}
                                    style={{ padding: "8px 18px", background: "#2563eb", color: "white", border: "none", borderRadius: "6px", cursor: "pointer", fontWeight: "600" }}
                                >
                                    {submitting ? "Submitting..." : "Submit Deliverable"}
                                </button>
                            </div>
                        </form>
                    </div>
                </div>
            )}
        </div>
    );
}
=======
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
>>>>>>> afe8e1ea225358afa79b48ab017aa68fe5c97ce9
