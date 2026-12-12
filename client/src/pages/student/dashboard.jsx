import { useState, useEffect } from "react";
import { Link } from "react-router-dom";
import { topicApi, milestoneApi, statsApi } from "../../services/api";
import "./dashboard.css";

export default function StudentDashboard() {
    const user = JSON.parse(localStorage.getItem("user") || "{}");
    const [applications, setApplications] = useState([]);
    const [approvedProject, setApprovedProject] = useState(null);
    const [milestones, setMilestones] = useState([]);
    const [statistics, setStatistics] = useState({});
    const [loading, setLoading] = useState(true);
    const [exportingReport, setExportingReport] = useState(false);

    const loadData = async () => {
        setLoading(true);
        try {
            const [appRes, statisticsRes] = await Promise.all([
                topicApi.getMyApplications(),
                statsApi.getStudentDashboardStats().catch(() => ({ data: {} }))
            ]);
            const apps = appRes.data?.data || appRes.data || [];
            const stats = statisticsRes.data?.data || statisticsRes.data || {};
            setApplications(apps);
            setStatistics(stats);

            const approved = apps.find(a => a.status === 1 || a.status === "Approved");
            if (approved) {
                setApprovedProject(approved);
                try {
                    const msRes = await milestoneApi.getMilestones({ topicId: approved.topicId });
                    const msItems = msRes.data?.data || msRes.data || [];
                    setMilestones(msItems);
                } catch {
                    setMilestones([]);
                }
            } else {
                setApprovedProject(null);
                setMilestones([]);
            }
        } catch (err) {
            console.error("Failed to load student dashboard data:", err);
        } finally {
            setLoading(false);
        }
    };

    useEffect(() => {
        loadData();
    }, []);

    const overdueCount = statistics.overdueMilestones ?? milestones.filter(m => new Date(m.deadline) < new Date()).length;

    const handleDownloadReport = async () => {
        try {
            setExportingReport(true);
            const response = await statsApi.downloadMyStudentReport();
            const blob = new Blob([response.data], { type: "application/pdf" });
            const url = window.URL.createObjectURL(blob);
            const link = document.createElement("a");
            link.href = url;
            link.download = `Student_${new Date().toISOString().slice(0, 10)}_Grade_Report.pdf`;
            document.body.appendChild(link);
            link.click();
            link.remove();
            window.URL.revokeObjectURL(url);
        } catch (err) {
            alert(err.response?.data?.message || "No published grade report is available yet.");
        } finally {
            setExportingReport(false);
        }
    };

    return (
        <div className="student-dashboard">
            {/* Welcome */}
            <section className="dashboard-welcome" style={{ display: "flex", justifyContent: "space-between", alignItems: "center", gap: 16, flexWrap: "wrap" }}>
                <div>
                    <h1>Welcome back, {user.fullName || "Student"} 👋</h1>
                    <p>Here's your personal capstone project overview and published results.</p>
                </div>
                <button onClick={handleDownloadReport} disabled={exportingReport || !(statistics.publishedResults > 0)}
                    style={{ background: "#2563eb", color: "white", border: 0, borderRadius: 6, padding: "9px 14px", fontWeight: 600,
                        cursor: exportingReport || !(statistics.publishedResults > 0) ? "not-allowed" : "pointer", opacity: statistics.publishedResults > 0 ? 1 : 0.55 }}>
                    {exportingReport ? "Generating PDF..." : "Download My Grade Report"}
                </button>
            </section>

            {/* Statistics */}
            <section className="dashboard-stats">
                <div className="stat-card blue">
                    <div className="stat-icon">▣</div>
                    <div>
                        <p>Approved Project</p>
                        <h2>{statistics.approvedProjects ?? (approvedProject ? 1 : 0)}</h2>
                    </div>
                </div>

                <div className="stat-card green">
                    <div className="stat-icon">▤</div>
                    <div>
                        <p>Total Applications</p>
                        <h2>{statistics.totalApplications ?? applications.length}</h2>
                    </div>
                </div>

                <div className="stat-card purple">
                    <div className="stat-icon">◷</div>
                    <div>
                        <p>Project Milestones</p>
                        <h2>{statistics.totalMilestones ?? milestones.length}</h2>
                    </div>
                </div>

                <div className="stat-card orange">
                    <div className="stat-icon">⏳</div>
                    <div>
                        <p>Upcoming Deadlines</p>
                        <h2>{statistics.upcomingMilestones ?? (milestones.length - overdueCount)}</h2>
                    </div>
                </div>
            </section>

            {/* Project and Deadlines */}
            <section className="dashboard-overview-grid">
                <div className="dashboard-panel current-project">
                    <div className="panel-heading">
                        <h3>Current Project</h3>
                        <Link to="/student/my-project">View Project</Link>
                    </div>

                    {loading ? (
                        <p style={{ color: "#64748b" }}>Loading project details...</p>
                    ) : approvedProject ? (
                        <>
                            <h4>{approvedProject.topicTitle}</h4>
                            <p className="project-lecturer">
                                ♙ Department: Computer Science
                            </p>

                            <div className="progress-section" style={{ marginTop: "16px" }}>
                                <div className="progress-info">
                                    <span>Milestones Defined</span>
                                    <span>{statistics.completedMilestones ?? 0}/{statistics.totalMilestones ?? milestones.length} Completed</span>
                                </div>
                            </div>

                            {statistics.publishedResults > 0 && (
                                <div style={{ marginTop: 14, padding: 12, background: "#eff6ff", borderRadius: 8 }}>
                                    <strong>Latest published result</strong>
                                    <p style={{ margin: "5px 0 0", color: "#1e40af" }}>
                                        {statistics.latestResultStatus || "Published"}{statistics.latestFinalScore != null ? ` · ${Number(statistics.latestFinalScore).toFixed(2)}/100` : ""}
                                    </p>
                                </div>
                            )}
                            <div style={{ marginTop: "18px" }}>
                                <Link
                                    to="/student/submissions"
                                    style={{
                                        display: "inline-block",
                                        background: "#2563eb",
                                        color: "white",
                                        padding: "8px 16px",
                                        borderRadius: "6px",
                                        textDecoration: "none",
                                        fontSize: "13px",
                                        fontWeight: "600"
                                    }}
                                >
                                    Submit Deliverables →
                                </Link>
                            </div>
                        </>
                    ) : (
                        <div style={{ padding: "20px 0" }}>
                            <p style={{ color: "#64748b", margin: "0 0 14px 0" }}>
                                You are not enrolled in an approved capstone topic yet.
                            </p>
                            <Link
                                to="/student/topics"
                                style={{
                                    display: "inline-block",
                                    background: "#2563eb",
                                    color: "white",
                                    padding: "8px 16px",
                                    borderRadius: "6px",
                                    textDecoration: "none",
                                    fontSize: "13px",
                                    fontWeight: "600"
                                }}
                            >
                                Browse Open Topics
                            </Link>
                        </div>
                    )}
                </div>

                <div className="dashboard-panel">
                    <div className="panel-heading">
                        <h3>Upcoming Milestones</h3>
                        <Link to="/student/milestones">View All</Link>
                    </div>

                    {loading ? (
                        <p style={{ color: "#64748b" }}>Loading milestones...</p>
                    ) : milestones.length === 0 ? (
                        <p style={{ color: "#64748b", margin: 0, padding: "20px 0" }}>
                            No upcoming milestones scheduled.
                        </p>
                    ) : (
                        <div className="deadlines-list">
                            {milestones.slice(0, 4).map((m) => {
                                const isPassed = new Date(m.deadline) < new Date();
                                return (
                                    <div className="deadline-item" key={m.id}>
                                        <div className="deadline-left">
                                            <h4>#{m.orderIndex} {m.title}</h4>
                                            <span>Deadline: {new Date(m.deadline).toLocaleDateString()}</span>
                                        </div>
                                        <span className={`deadline-tag ${isPassed ? "danger" : "normal"}`}>
                                            {isPassed ? "Passed" : "Active"}
                                        </span>
                                    </div>
                                );
                            })}
                        </div>
                    )}
                </div>
            </section>
        </div>
    );
}
