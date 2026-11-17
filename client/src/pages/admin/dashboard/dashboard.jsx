
import { useState } from "react";
import { useNavigate } from "react-router-dom";
import "./dashboard.css";

const projects = [
    {
        id: "CPMS-2026-001",
        name: "AI-based Student Recommendation System",
        leader: "Nguyen Van A",
        department: "Computer Science",
        progress: 75,
        status: "In Progress",
    },
    {
        id: "CPMS-2026-002",
        name: "E-commerce Platform",
        leader: "Pham Thi D",
        department: "Computer Science",
        progress: 55,
        status: "In Progress",
    },
    {
        id: "CPMS-2026-003",
        name: "Smart Home IoT System",
        leader: "Hoang Van G",
        department: "Electrical Engineering",
        progress: 100,
        status: "Completed",
    },
    {
        id: "CPMS-2026-004",
        name: "Cloud-based Learning Management System",
        leader: "Tran Van I",
        department: "Computer Science",
        progress: 30,
        status: "At Risk",
    },
];

const activities = [
    {
        icon: "♙",
        title: "New student registered",
        detail: "Nguyen Van K joined the system.",
        time: "10 minutes ago",
    },
    {
        icon: "▤",
        title: "New topic created",
        detail: "Dr. Nguyen Van B created a new topic.",
        time: "1 hour ago",
    },
    {
        icon: "▣",
        title: "Project submitted",
        detail: "AI Innovators submitted their proposal.",
        time: "3 hours ago",
    },
    {
        icon: "✓",
        title: "Project completed",
        detail: "Smart Home IoT System was completed.",
        time: "Yesterday",
    },
];

function AdminDashboard() {
    const navigate = useNavigate();
    const [selectedPeriod, setSelectedPeriod] = useState("This Semester");

    const stats = [
        {
            title: "Total Students",
            value: "1,248",
            change: "+12.5%",
            icon: "♙",
            color: "blue",
        },
        {
            title: "Total Lecturers",
            value: "86",
            change: "+4.8%",
            icon: "♟",
            color: "purple",
        },
        {
            title: "Total Projects",
            value: "156",
            change: "+8.2%",
            icon: "▣",
            color: "green",
        },
        {
            title: "Available Topics",
            value: "42",
            change: "+6.3%",
            icon: "▤",
            color: "orange",
        },
    ];

    const statusData = [
        { label: "Completed", value: 48, color: "#22c55e" },
        { label: "In Progress", value: 72, color: "#3b82f6" },
        { label: "Pending", value: 24, color: "#f59e0b" },
        { label: "At Risk", value: 12, color: "#ef4444" },
    ];

    const totalProjects = statusData.reduce(
        (total, item) => total + item.value,
        0
    );

    return (
        <div className="admin-dashboard">
            <div className="ad-page-header">
                <div>
                    <h1>Dashboard Overview</h1>
                    <p>Welcome back, Administrator. Here's what's happening today.</p>
                </div>

                <select
                    value={selectedPeriod}
                    onChange={(e) => setSelectedPeriod(e.target.value)}
                >
                    <option>This Semester</option>
                    <option>This Academic Year</option>
                    <option>All Time</option>
                </select>
            </div>

            <div className="ad-stat-grid">
                {stats.map((item) => (
                    <div className="ad-stat-card" key={item.title}>
                        <div className={`ad-stat-icon ${item.color}`}>
                            {item.icon}
                        </div>

                        <div className="ad-stat-info">
                            <p>{item.title}</p>
                            <h2>{item.value}</h2>
                            <span>{item.change} from last period</span>
                        </div>
                    </div>
                ))}
            </div>

            <div className="ad-main-grid">
                <div className="ad-card ad-project-chart">
                    <div className="ad-card-heading">
                        <div>
                            <h2>Project Statistics</h2>
                            <p>Project distribution by status</p>
                        </div>
                    </div>

                    <div className="ad-chart-content">
                        <div
                            className="ad-donut"
                            style={{
                                background: `conic-gradient(
                                    ${statusData
                                        .map((item, index) => {
                                            const start = statusData
                                                .slice(0, index)
                                                .reduce(
                                                    (sum, current) =>
                                                        sum + current.value,
                                                    0
                                                );

                                            const end = start + item.value;

                                            return `${item.color} ${
                                                (start / totalProjects) * 100
                                            }% ${
                                                (end / totalProjects) * 100
                                            }%`;
                                        })
                                        .join(", ")}
                                )`,
                            }}
                        >
                            <div className="ad-donut-center">
                                <strong>{totalProjects}</strong>
                                <span>Projects</span>
                            </div>
                        </div>

                        <div className="ad-chart-legend">
                            {statusData.map((item) => (
                                <div key={item.label}>
                                    <span>
                                        <i style={{ background: item.color }} />
                                        {item.label}
                                    </span>
                                    <strong>{item.value}</strong>
                                </div>
                            ))}
                        </div>
                    </div>
                </div>

                <div className="ad-card ad-quick-actions">
                    <div className="ad-card-heading">
                        <div>
                            <h2>Quick Actions</h2>
                            <p>Common administrative tasks</p>
                        </div>
                    </div>

                    <button onClick={() => navigate("/admin/users")}>
                        <span className="ad-action-icon blue">♙</span>
                        <span>
                            <strong>Manage Users</strong>
                            <small>View and manage accounts</small>
                        </span>
                        <b>→</b>
                    </button>

                    <button onClick={() => navigate("/admin/topics")}>
                        <span className="ad-action-icon orange">▤</span>
                        <span>
                            <strong>Manage Topics</strong>
                            <small>Create and manage topics</small>
                        </span>
                        <b>→</b>
                    </button>

                    <button onClick={() => navigate("/admin/projects")}>
                        <span className="ad-action-icon green">▣</span>
                        <span>
                            <strong>Manage Projects</strong>
                            <small>Monitor project activities</small>
                        </span>
                        <b>→</b>
                    </button>

                    <button onClick={() => navigate("/admin/departments")}>
                        <span className="ad-action-icon purple">⌂</span>
                        <span>
                            <strong>Departments</strong>
                            <small>Manage academic departments</small>
                        </span>
                        <b>→</b>
                    </button>
                </div>
            </div>

            <div className="ad-bottom-grid">
                <div className="ad-card ad-recent-projects">
                    <div className="ad-card-heading">
                        <div>
                            <h2>Recent Projects</h2>
                            <p>Latest projects in the system</p>
                        </div>
                        <button onClick={() => navigate("/admin/projects")}>
                            View All →
                        </button>
                    </div>

                    <div className="ad-project-list">
                        {projects.map((project) => (
                            <div className="ad-project-row" key={project.id}>
                                <div className="ad-project-name">
                                    <strong>{project.name}</strong>
                                    <span>
                                        {project.id} · {project.leader}
                                    </span>
                                    <small>{project.department}</small>
                                </div>

                                <div className="ad-project-progress">
                                    <div className="ad-progress-label">
                                        <span>{project.progress}%</span>
                                    </div>
                                    <div className="ad-progress-track">
                                        <div
                                            style={{
                                                width: `${project.progress}%`,
                                            }}
                                        />
                                    </div>
                                </div>

                                <span
                                    className={`ad-project-status ${project.status
                                        .toLowerCase()
                                        .replaceAll(" ", "-")}`}
                                >
                                    {project.status}
                                </span>
                            </div>
                        ))}
                    </div>
                </div>

                <div className="ad-card ad-activity">
                    <div className="ad-card-heading">
                        <div>
                            <h2>Recent Activities</h2>
                            <p>Latest system activities</p>
                        </div>
                    </div>

                    <div className="ad-activity-list">
                        {activities.map((activity, index) => (
                            <div className="ad-activity-item" key={index}>
                                <div className="ad-activity-icon">
                                    {activity.icon}
                                </div>
                                <div>
                                    <strong>{activity.title}</strong>
                                    <p>{activity.detail}</p>
                                    <span>{activity.time}</span>
                                </div>
                            </div>
                        ))}
                    </div>
                </div>
            </div>
        </div>
    );
}

export default AdminDashboard;
