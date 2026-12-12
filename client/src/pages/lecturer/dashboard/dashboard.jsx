import { useState, useEffect } from "react";
import { Link } from "react-router-dom";
import { topicApi, statsApi } from "../../../services/api";
import "./dashboard.css";

export default function LecturerDashboard() {
    const user = JSON.parse(localStorage.getItem("user") || "{}");
    const [applications, setApplications] = useState([]);
    const [topicSummaries, setTopicSummaries] = useState([]);
    const [statsData, setStatsData] = useState({
        totalTopics: 0,
        totalStudents: 0,
        pendingRegistrations: 0,
        gradedTopics: 0,
        completedMilestones: 0,
        totalMilestones: 0,
        averageGrade: 0,
    });
    const [loading, setLoading] = useState(true);

    const loadData = async () => {
        setLoading(true);
        try {
            const [appsRes, summariesRes, statsRes] = await Promise.all([
                topicApi.getAllApplications().catch(() => ({ data: [] })),
                statsApi.getLecturerTopicSummaries(),
                statsApi.getLecturerDashboardStats(),
            ]);

            const aItems = appsRes.data?.data || appsRes.data || [];
            const sItems = summariesRes.data?.data || summariesRes.data || [];
            const stats = statsRes.data?.data || statsRes.data || {};
            setApplications(aItems);
            setTopicSummaries(sItems);
            setStatsData((current) => ({ ...current, ...stats }));
        } catch (err) {
            console.error("Failed to load lecturer-scoped statistics:", err);
        } finally {
            setLoading(false);
        }
    };

    useEffect(() => {
        loadData();
    }, []);

    const approvedStudents = applications.filter((a) => a.status === 1 || a.status === "Approved");
    const pendingApps = applications.filter((a) => a.status === 0 || a.status === "Pending");

    return (
        <div className="lecturer-dashboard">
            <div className="lecturer-welcome">
                <div>
                    <h1>Welcome Back, {user.fullName || "Lecturer"}!</h1>
                    <p>Statistics are limited to topics and student groups you supervise.</p>
                </div>
                <span className="lecturer-date">Supervision Overview</span>
            </div>

            <div className="lecturer-stats">
                <div className="lecturer-stat-card">
                    <div className="lecturer-stat-icon blue">📁</div>
                    <div><p>Supervised Topics</p><h2>{statsData.totalTopics ?? topicSummaries.length}</h2><span>Your assigned topics</span></div>
                </div>
                <div className="lecturer-stat-card">
                    <div className="lecturer-stat-icon green">👥</div>
                    <div><p>Supervised Students</p><h2>{statsData.totalStudents ?? approvedStudents.length}</h2><span>Approved project roster</span></div>
                </div>
                <div className="lecturer-stat-card">
                    <div className="lecturer-stat-icon orange">📄</div>
                    <div><p>Pending Applications</p><h2>{statsData.pendingRegistrations ?? pendingApps.length}</h2><span>Awaiting review</span></div>
                </div>
                <div className="lecturer-stat-card">
                    <div className="lecturer-stat-icon purple">★</div>
                    <div><p>Published Results</p><h2>{statsData.publishedResults ?? 0}</h2><span>Average {statsData.publishedResults > 0 ? `${Number(statsData.averageGrade).toFixed(2)} / 100` : "not available"}</span></div>
                </div>
            </div>

            <div className="lecturer-main-grid">
                <section className="lecturer-panel lecturer-projects">
                    <div className="lecturer-panel-header">
                        <div><h2>Your Capstone Topics</h2><p>Supervisor-specific progress and published evaluation</p></div>
                        <Link to="/lecturer/topics" className="lecturer-panel-link">View All Topics</Link>
                    </div>
                    {loading ? (
                        <p style={{ color: "#64748b", padding: "20px" }}>Loading your supervised topics...</p>
                    ) : topicSummaries.length === 0 ? (
                        <p style={{ color: "#64748b", padding: "20px" }}>No supervised topics found.</p>
                    ) : (
                        <div className="lecturer-project-list">
                            {topicSummaries.slice(0, 6).map((topic) => {
                                const progressPct = topic.milestoneCount > 0
                                    ? Math.round((topic.completedMilestones / topic.milestoneCount) * 100)
                                    : 0;
                                return (
                                    <div className="lecturer-project-item" key={topic.topicId}>
                                        <div className="lecturer-project-left">
                                            <h3>{topic.topicTitle}</h3>
                                            <p>Students: {topic.studentCount} · Groups: {topic.groupRegistrations} · Enrolments: {topic.approvedRegistrations}</p>
                                        </div>
                                        <div className="lecturer-project-center">
                                            <div className="lecturer-progress-bar"><div style={{ width: `${progressPct}%` }} /></div>
                                            <span>{topic.completedMilestones}/{topic.milestoneCount} milestones completed</span>
                                        </div>
                                        <div className="lecturer-project-right">
                                            <span className="lecturer-badge in-progress">{topic.averageGrade == null ? "Not published" : `${Number(topic.averageGrade).toFixed(2)} / 100`}</span>
                                        </div>
                                    </div>
                                );
                            })}
                        </div>
                    )}
                </section>

                <section className="lecturer-panel lecturer-activities">
                    <div className="lecturer-panel-header">
                        <div><h2>Recent Student Applications</h2><p>Applications assigned to your supervised topics</p></div>
                        <Link to="/lecturer/applications" className="lecturer-panel-link">Manage</Link>
                    </div>
                    {loading ? (
                        <p style={{ color: "#64748b", padding: "20px" }}>Loading applications...</p>
                    ) : applications.length === 0 ? (
                        <p style={{ color: "#64748b", padding: "20px" }}>No applications found.</p>
                    ) : (
                        <div className="lecturer-activity-list">
                            {applications.slice(0, 5).map((app) => (
                                <div className="lecturer-activity-item" key={app.id}>
                                    <div>
                                        <h4>{app.groupName || app.studentName || "Student group"}</h4>
                                        <p>Applied to: {app.topicTitle}</p>
                                        <span style={{ fontSize: "11px", color: "#64748b" }}>{new Date(app.createdAt).toLocaleDateString()}</span>
                                    </div>
                                    <span style={{ fontSize: "12px", fontWeight: 600, padding: "3px 8px", borderRadius: 4,
                                        background: app.status === 1 || app.status === "Approved" ? "#dcfce7" : app.status === 2 || app.status === "Rejected" ? "#fee2e2" : "#fef9c3",
                                        color: app.status === 1 || app.status === "Approved" ? "#15803d" : app.status === 2 || app.status === "Rejected" ? "#b91c1c" : "#854d0e" }}>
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
