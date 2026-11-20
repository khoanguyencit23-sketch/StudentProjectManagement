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
    return (
        <div className="lecturer-dashboard">
            <div className="lecturer-welcome">
                <div>
                    <h1>Welcome Back, Dr. Nguyen!</h1>
                    <p>Here's an overview of your teaching and project supervision activities.</p>
                </div>
                <span className="lecturer-date">Academic Year 2026 - 2027</span>
            </div>

            <div className="lecturer-stats">
                <div className="lecturer-stat-card">
                    <div className="lecturer-stat-icon blue">📁</div>
                    <div>
                        <p>Active Topics</p>
                        <h2>8</h2>
                        <span>Topics you are managing</span>
                    </div>
                </div>

                <div className="lecturer-stat-card">
                    <div className="lecturer-stat-icon green">👥</div>
                    <div>
                        <p>Supervised Teams</p>
                        <h2>6</h2>
                        <span>Student teams</span>
                    </div>
                </div>

                <div className="lecturer-stat-card">
                    <div className="lecturer-stat-icon orange">📄</div>
                    <div>
                        <p>Pending Reviews</p>
                        <h2>4</h2>
                        <span>Submissions to review</span>
                    </div>
                </div>

                <div className="lecturer-stat-card">
                    <div className="lecturer-stat-icon purple">⏰</div>
                    <div>
                        <p>Upcoming Deadlines</p>
                        <h2>3</h2>
                        <span>Deadlines this week</span>
                    </div>
                </div>
            </div>

            <div className="lecturer-main-grid">
                <section className="lecturer-panel lecturer-projects">
                    <div className="lecturer-panel-header">
                        <div>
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
                </section>

                <section className="lecturer-panel lecturer-activities">
                    <div className="lecturer-panel-header">
                        <div>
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
