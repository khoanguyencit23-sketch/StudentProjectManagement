<<<<<<< HEAD
import { useState, useEffect } from "react";
import { Link } from "react-router-dom";
import { topicApi, milestoneApi } from "../../services/api";
import "./dashboard.css";

export default function StudentDashboard() {
    const user = JSON.parse(localStorage.getItem("user") || "{}");
    const [applications, setApplications] = useState([]);
    const [approvedProject, setApprovedProject] = useState(null);
    const [milestones, setMilestones] = useState([]);
    const [loading, setLoading] = useState(true);

    const loadData = async () => {
        setLoading(true);
        try {
            const appRes = await topicApi.getMyApplications();
            const apps = appRes.data?.data || appRes.data || [];
            setApplications(apps);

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

    const overdueCount = milestones.filter(m => new Date(m.deadline) < new Date()).length;

    return (
        <div className="student-dashboard">
            {/* Welcome */}
            <section className="dashboard-welcome">
                <h1>Welcome back, {user.fullName || "Student"} 👋</h1>
                <p>Here's your capstone project overview and upcoming tasks.</p>
            </section>

            {/* Statistics */}
            <section className="dashboard-stats">
                <div className="stat-card blue">
                    <div className="stat-icon">▣</div>
                    <div>
                        <p>Approved Project</p>
                        <h2>{approvedProject ? 1 : 0}</h2>
                    </div>
                </div>

                <div className="stat-card green">
                    <div className="stat-icon">▤</div>
                    <div>
                        <p>Total Applications</p>
                        <h2>{applications.length}</h2>
                    </div>
                </div>

                <div className="stat-card purple">
                    <div className="stat-icon">◷</div>
                    <div>
                        <p>Project Milestones</p>
                        <h2>{milestones.length}</h2>
                    </div>
                </div>

                <div className="stat-card orange">
                    <div className="stat-icon">⏳</div>
                    <div>
                        <p>Upcoming Deadlines</p>
                        <h2>{milestones.length - overdueCount}</h2>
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
                                    <span>{milestones.length} Milestones</span>
                                </div>
                            </div>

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
=======

    import "./dashboard.css";

    const upcomingDeadlines = [
    {
        title: "Midterm Report",
        date: "15/11/2026",
        type: "Report",
    },
    {
        title: "Final Report",
        date: "30/11/2026",
        type: "Submission",
    },
    {
        title: "Project Defense",
        date: "10/12/2026",
        type: "Defense",
    },
    ];

    const activities = [
    {
        title: "Your application was approved",
        date: "Nov 08, 2026",
        type: "success",
    },
    {
        title: "New feedback from Dr. Nguyen Thi B",
        date: "Nov 07, 2026",
        type: "warning",
    },
    {
        title: "Milestone 1 submitted",
        date: "Nov 05, 2026",
        type: "info",
    },
    ];

    function StudentDashboard() {
    return (
        <div className="student-dashboard">

        {/* Welcome */}
        <section className="dashboard-welcome">
            <h1>Welcome back, Nguyen Van A 👋</h1>
            <p>Here's your project overview.</p>
        </section>

        {/* Statistics */}
        <section className="dashboard-stats">

            <div className="stat-card blue">
            <div className="stat-icon">▣</div>
            <div>
                <p>My Projects</p>
                <h2>1</h2>
            </div>
            </div>

            <div className="stat-card green">
            <div className="stat-icon">▤</div>
            <div>
                <p>Applications</p>
                <h2>2/3</h2>
            </div>
            </div>

            <div className="stat-card purple">
            <div className="stat-icon">◷</div>
            <div>
                <p>Milestones</p>
                <h2>1</h2>
            </div>
            </div>

            <div className="stat-card orange">
            <div className="stat-icon">♧</div>
            <div>
                <p>Notifications</p>
                <h2>3</h2>
            </div>
            </div>

        </section>

        {/* Project and Deadlines */}
        <section className="dashboard-overview-grid">

            <div className="dashboard-panel current-project">

            <div className="panel-heading">
                <h3>Current Project</h3>
                <span>View All</span>
            </div>

            <h4>AI-based Student Recommendation System</h4>

            <p className="project-lecturer">
                ♙ Lecturer: Dr. Nguyen Thi B
            </p>

            <div className="project-progress-heading">
                <span>Progress</span>
                <strong>65%</strong>
            </div>

            <div className="progress-track">
                <div className="progress-value"></div>
            </div>

            <button className="dashboard-primary-button" type="button">
                View Details
            </button>

            </div>

            <div className="dashboard-panel deadlines-panel">

            <div className="panel-heading">
                <h3>Upcoming Deadlines</h3>
                <span>View All</span>
            </div>

            <div className="deadline-list">
                {upcomingDeadlines.map((item, index) => (
                <div className="deadline-item" key={index}>

                    <div className={`deadline-icon deadline-${index}`}>
                    {index === 0 ? "▤" : index === 1 ? "▣" : "◷"}
                    </div>

                    <div>
                    <h4>{item.title}</h4>
                    <p>{item.type}</p>
                    </div>

                    <span className="deadline-date">
                    {item.date}
                    </span>

                </div>
                ))}
            </div>

            </div>

        </section>

        {/* Activity and Quick Actions */}
        <section className="dashboard-bottom-grid">

            <div className="dashboard-panel activity-panel">

            <div className="panel-heading">
                <h3>Recent Activity</h3>
                <span>View All</span>
            </div>

            <div className="activity-list">
                {activities.map((activity, index) => (
                <div className="activity-item" key={index}>

                    <div className={`activity-dot ${activity.type}`}></div>

                    <div>
                    <h4>{activity.title}</h4>
                    <p>{activity.date}</p>
                    </div>

                </div>
                ))}
            </div>

            </div>

            <div className="dashboard-panel quick-actions-panel">

            <div className="panel-heading">
                <h3>Quick Actions</h3>
            </div>

            <button type="button" className="quick-action">
                <span>＋</span>
                Browse Topics
            </button>

            <button type="button" className="quick-action">
                <span>▣</span>
                Apply for Project
            </button>

            <button type="button" className="quick-action">
                <span>▤</span>
                Submit Milestone
            </button>

            <button type="button" className="quick-action">
                <span>♧</span>
                View Notifications
            </button>

            </div>

        </section>

        </div>
    );
    }

    export default StudentDashboard;
>>>>>>> afe8e1ea225358afa79b48ab017aa68fe5c97ce9
