<<<<<<< HEAD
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

=======
import "./dashboard.css";

const projects = [
    {
        id: "CPMS-2026-001",
        name: "AI-based Student Recommendation System",
        students: "Nguyen Van A, Tran Thi B",
        progress: 75,
        status: "In Progress",
        deadline: "20 Dec 2026"
    },
    {
        id: "CPMS-2026-002",
        name: "E-commerce Platform",
        students: "Le Van C, Pham Thi D",
        progress: 55,
        status: "In Progress",
        deadline: "25 Dec 2026"
    },
    {
        id: "CPMS-2026-003",
        name: "Smart Home IoT System",
        students: "Hoang Van E, Nguyen Thi F",
        progress: 90,
        status: "Review",
        deadline: "18 Dec 2026"
    }
];

const activities = [
    {
        title: "New project submission",
        description: "Nguyen Van A submitted the Project Proposal.",
        time: "10 minutes ago"
    },
    {
        title: "New student application",
        description: "A student applied for your AI-based project topic.",
        time: "2 hours ago"
    },
    {
        title: "Milestone completed",
        description: "E-commerce Platform completed Requirement Analysis.",
        time: "Yesterday"
    }
];

function Dashboard() {
>>>>>>> afe8e1ea225358afa79b48ab017aa68fe5c97ce9
    return (
        <div className="lecturer-dashboard">
            <div className="lecturer-welcome">
                <div>
<<<<<<< HEAD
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
=======
                    <h1>Welcome Back, Dr. Nguyen!</h1>
                    <p>Here's an overview of your teaching and project supervision activities.</p>
                </div>
                <span className="lecturer-date">Academic Year 2026 - 2027</span>
>>>>>>> afe8e1ea225358afa79b48ab017aa68fe5c97ce9
            </div>

            <div className="lecturer-stats">
                <div className="lecturer-stat-card">
                    <div className="lecturer-stat-icon blue">📁</div>
                    <div>
<<<<<<< HEAD
                        <p>Managed Topics</p>
                        <h2>{topics.length}</h2>
                        <span>Active in system</span>
=======
                        <p>Active Topics</p>
                        <h2>8</h2>
                        <span>Topics you are managing</span>
>>>>>>> afe8e1ea225358afa79b48ab017aa68fe5c97ce9
                    </div>
                </div>

                <div className="lecturer-stat-card">
                    <div className="lecturer-stat-icon green">👥</div>
                    <div>
<<<<<<< HEAD
                        <p>Supervised Students</p>
                        <h2>{approvedStudents.length}</h2>
                        <span>Approved students</span>
=======
                        <p>Supervised Teams</p>
                        <h2>6</h2>
                        <span>Student teams</span>
>>>>>>> afe8e1ea225358afa79b48ab017aa68fe5c97ce9
                    </div>
                </div>

                <div className="lecturer-stat-card">
                    <div className="lecturer-stat-icon orange">📄</div>
                    <div>
<<<<<<< HEAD
                        <p>Pending Applications</p>
                        <h2>{pendingApps.length}</h2>
                        <span>Awaiting your review</span>
=======
                        <p>Pending Reviews</p>
                        <h2>4</h2>
                        <span>Submissions to review</span>
>>>>>>> afe8e1ea225358afa79b48ab017aa68fe5c97ce9
                    </div>
                </div>

                <div className="lecturer-stat-card">
<<<<<<< HEAD
                    <div className="lecturer-stat-icon purple">★</div>
                    <div>
                        <p>Graded Registrations</p>
                        <h2>{topicSummaries.filter(s => s.averageGrade !== null).length}</h2>
                        <span>Evaluated topics</span>
=======
                    <div className="lecturer-stat-icon purple">⏰</div>
                    <div>
                        <p>Upcoming Deadlines</p>
                        <h2>3</h2>
                        <span>Deadlines this week</span>
>>>>>>> afe8e1ea225358afa79b48ab017aa68fe5c97ce9
                    </div>
                </div>
            </div>

            <div className="lecturer-main-grid">
                <section className="lecturer-panel lecturer-projects">
                    <div className="lecturer-panel-header">
                        <div>
<<<<<<< HEAD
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
=======
                            <h2>Supervised Projects</h2>
                            <p>Track the progress of your student teams.</p>
                        </div>
                        <span className="lecturer-view-all">View All</span>
                    </div>

                    <div className="lecturer-project-list">
                        {projects.map((project) => (
                            <div className="lecturer-project-item" key={project.id}>
                                <div className="lecturer-project-top">
                                    <div>
                                        <h3>{project.name}</h3>
                                        <span>{project.id}</span>
                                    </div>
                                    <span className={`lecturer-project-status ${project.status === "Review" ? "review" : ""}`}>
                                        {project.status}
                                    </span>
                                </div>

                                <p className="lecturer-project-students">
                                    Students: {project.students}
                                </p>

                                <div className="lecturer-progress-info">
                                    <span>Project Progress</span>
                                    <strong>{project.progress}%</strong>
                                </div>

                                <div className="lecturer-progress-track">
                                    <div
                                        className="lecturer-progress-fill"
                                        style={{ width: `${project.progress}%` }}
                                    ></div>
                                </div>

                                <p className="lecturer-project-deadline">
                                    Deadline: {project.deadline}
                                </p>
                            </div>
                        ))}
                    </div>
>>>>>>> afe8e1ea225358afa79b48ab017aa68fe5c97ce9
                </section>

                <section className="lecturer-panel lecturer-activities">
                    <div className="lecturer-panel-header">
                        <div>
<<<<<<< HEAD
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
=======
                            <h2>Recent Activities</h2>
                            <p>Latest updates from your projects.</p>
                        </div>
                    </div>

                    <div className="lecturer-activity-list">
                        {activities.map((activity, index) => (
                            <div className="lecturer-activity-item" key={index}>
                                <div className="lecturer-activity-dot"></div>
                                <div>
                                    <h3>{activity.title}</h3>
                                    <p>{activity.description}</p>
                                    <span>{activity.time}</span>
                                </div>
                            </div>
                        ))}
                    </div>
                </section>
            </div>

            <section className="lecturer-panel lecturer-quick-actions">
                <div className="lecturer-panel-header">
                    <div>
                        <h2>Quick Actions</h2>
                        <p>Frequently used lecturer functions.</p>
                    </div>
                </div>

                <div className="lecturer-action-list">
                    <button type="button">
                        <span>＋</span>
                        Create New Topic
                    </button>

                    <button type="button">
                        <span>📄</span>
                        Review Submissions
                    </button>

                    <button type="button">
                        <span>👥</span>
                        View Student Teams
                    </button>
                </div>
            </section>
        </div>
    );
}

export default Dashboard;
>>>>>>> afe8e1ea225358afa79b48ab017aa68fe5c97ce9
