import { useState, useEffect } from "react";
import { Link } from "react-router-dom";
import { topicApi, statsApi } from "../../../services/api";
import "./dashboard.css";

export default function LecturerDashboard() {
    const user = JSON.parse(localStorage.getItem("user") || "{}");
    const [topics, setTopics] = useState([]);
    const [applications, setApplications] = useState([]);
    const [topicSummaries, setTopicSummaries] = useState([]);
    const [loading, setLoading] = useState(true);
    const [exportingPdf, setExportingPdf] = useState(false);

    const loadData = async () => {
        setLoading(true);
        try {
            const [topicsRes, appsRes, summariesRes] = await Promise.all([
                topicApi.getTopics(),
                topicApi.getAllApplications().catch(() => ({ data: [] })),
                statsApi.getTopicSummaries().catch(() => ({ data: [] }))
            ]);

            const tItems = topicsRes.data?.data?.items || topicsRes.data?.items || topicsRes.data || [];
            setTopics(tItems);

            const aItems = appsRes.data?.data || appsRes.data || [];
            setApplications(aItems);

            const sItems = summariesRes.data?.data || summariesRes.data || [];
            setTopicSummaries(sItems);
        } catch (err) {
            console.error("Failed to load lecturer dashboard data:", err);
        } finally {
            setLoading(false);
        }
    };

    useEffect(() => {
        loadData();
    }, []);

    const handleDownloadPdf = async () => {
        try {
            setExportingPdf(true);
            const res = await statsApi.downloadPdfReport();
            const blob = new Blob([res.data], { type: "application/pdf" });
            const url = window.URL.createObjectURL(blob);
            const link = document.createElement("a");
            link.href = url;
            link.setAttribute("download", `SPM_Evaluation_Report_${new Date().toISOString().slice(0, 10)}.pdf`);
            document.body.appendChild(link);
            link.click();
            link.remove();
            window.URL.revokeObjectURL(url);
        } catch (err) {
            alert("Failed to export PDF report: " + (err.response?.data?.message || err.message));
        } finally {
            setExportingPdf(false);
        }
    };

    const approvedStudents = applications.filter(a => a.status === 1 || a.status === "Approved");
    const pendingApps = applications.filter(a => a.status === 0 || a.status === "Pending");

    return (
        <div className="lecturer-dashboard">
            <div className="lecturer-welcome">
                <div>
                    <h1>Welcome Back, {user.fullName || "Lecturer"}!</h1>
                    <p>Overview of your capstone project topics, supervised students, and evaluation progress.</p>
                </div>
                <div style={{ display: "flex", gap: "10px", alignItems: "center" }}>
                    <button
                        onClick={handleDownloadPdf}
                        disabled={exportingPdf}
                        style={{
                            background: "#2563eb",
                            color: "white",
                            border: "none",
                            padding: "9px 16px",
                            borderRadius: "6px",
                            cursor: "pointer",
                            fontSize: "13px",
                            fontWeight: "600",
                            display: "flex",
                            alignItems: "center",
                            gap: "8px"
                        }}
                    >
                        <span>📄</span>
                        {exportingPdf ? "Exporting..." : "Export PDF Report"}
                    </button>
                    <span className="lecturer-date">Academic Year 2026 - 2027</span>
                </div>
            </div>

            <div className="lecturer-stats">
                <div className="lecturer-stat-card">
                    <div className="lecturer-stat-icon blue">📁</div>
                    <div>
                        <p>Managed Topics</p>
                        <h2>{topics.length}</h2>
                        <span>Active in system</span>
                    </div>
                </div>

                <div className="lecturer-stat-card">
                    <div className="lecturer-stat-icon green">👥</div>
                    <div>
                        <p>Supervised Students</p>
                        <h2>{approvedStudents.length}</h2>
                        <span>Approved students</span>
                    </div>
                </div>

                <div className="lecturer-stat-card">
                    <div className="lecturer-stat-icon orange">📄</div>
                    <div>
                        <p>Pending Applications</p>
                        <h2>{pendingApps.length}</h2>
                        <span>Awaiting your review</span>
                    </div>
                </div>

                <div className="lecturer-stat-card">
                    <div className="lecturer-stat-icon purple">★</div>
                    <div>
                        <p>Graded Registrations</p>
                        <h2>{topicSummaries.filter(s => s.averageGrade !== null).length}</h2>
                        <span>Evaluated topics</span>
                    </div>
                </div>
            </div>

            <div className="lecturer-main-grid">
                <section className="lecturer-panel lecturer-projects">
                    <div className="lecturer-panel-header">
                        <div>
                            <h2>Your Capstone Topics</h2>
                            <p>Overview of student enrolment and progress</p>
                        </div>
                        <Link to="/lecturer/topics" className="lecturer-panel-link">View All Topics</Link>
                    </div>

                    {loading ? (
                        <p style={{ color: "#64748b", padding: "20px" }}>Loading your topics...</p>
                    ) : topics.length === 0 ? (
                        <p style={{ color: "#64748b", padding: "20px" }}>No capstone topics created yet.</p>
                    ) : (
                        <div className="lecturer-project-list">
                            {topics.slice(0, 5).map((t) => {
                                const summary = topicSummaries.find(s => s.topicId === t.id);
                                const progressPct = summary && summary.milestoneCount > 0
                                    ? Math.round((summary.completedMilestones / summary.milestoneCount) * 100)
                                    : 0;

                                return (
                                    <div className="lecturer-project-item" key={t.id}>
                                        <div className="lecturer-project-left">
                                            <h3>{t.title}</h3>
                                            <p>{t.domain || "General"} · {t.major || "Computer Science"} · Enrolled: {t.currentSlots}/{t.maxSlots}</p>
                                        </div>

                                        <div className="lecturer-project-center">
                                            <div className="lecturer-progress-bar">
                                                <div style={{ width: `${progressPct}%` }}></div>
                                            </div>
                                            <span>{progressPct}% Completed</span>
                                        </div>

                                        <div className="lecturer-project-right">
                                            <span className="lecturer-badge in-progress">
                                                {t.status === 0 || t.status === "OpenForRegistration" ? "Open" : "Assigned"}
                                            </span>
                                        </div>
                                    </div>
                                );
                            })}
                        </div>
                    )}
                </section>

                <section className="lecturer-panel lecturer-activities">
                    <div className="lecturer-panel-header">
                        <div>
                            <h2>Recent Student Applications</h2>
                            <p>Applications awaiting review</p>
                        </div>
                        <Link to="/lecturer/applications" className="lecturer-panel-link">Manage</Link>
                    </div>

                    {loading ? (
                        <p style={{ color: "#64748b", padding: "20px" }}>Loading applications...</p>
                    ) : applications.length === 0 ? (
                        <p style={{ color: "#64748b", padding: "20px" }}>No student applications found.</p>
                    ) : (
                        <div className="lecturer-activity-list">
                            {applications.slice(0, 5).map((app) => (
                                <div className="lecturer-activity-item" key={app.id}>
                                    <div>
                                        <h4>{app.studentName}</h4>
                                        <p>Applied to: {app.topicTitle}</p>
                                        <span style={{ fontSize: "11px", color: "#64748b" }}>
                                            {new Date(app.createdAt).toLocaleDateString()}
                                        </span>
                                    </div>
                                    <span style={{
                                        fontSize: "12px",
                                        fontWeight: "600",
                                        padding: "3px 8px",
                                        borderRadius: "4px",
                                        background: app.status === 1 || app.status === "Approved" ? "#dcfce7" : app.status === 2 || app.status === "Rejected" ? "#fee2e2" : "#fef9c3",
                                        color: app.status === 1 || app.status === "Approved" ? "#15803d" : app.status === 2 || app.status === "Rejected" ? "#b91c1c" : "#854d0e"
                                    }}>
                                        {app.status === 1 || app.status === "Approved" ? "Approved" : app.status === 2 || app.status === "Rejected" ? "Rejected" : "Pending"}
                                    </span>
                                </div>
                            ))}
                        </div>
                    )}
                </section>
            </div>
        </div>
    );
}
