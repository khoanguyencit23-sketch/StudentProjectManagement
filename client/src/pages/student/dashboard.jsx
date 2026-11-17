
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
