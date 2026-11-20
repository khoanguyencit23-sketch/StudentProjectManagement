<<<<<<< HEAD
import { useState, useEffect } from "react";
import { useNavigate } from "react-router-dom";
import { statsApi } from "../../../services/api";
import "./dashboard.css";

export default function AdminDashboard() {
    const navigate = useNavigate();
    const [statsData, setStatsData] = useState({
        totalStudents: 0,
        totalLecturers: 0,
        totalTopics: 0,
        openTopics: 0,
        assignedTopics: 0,
        totalMilestones: 0,
        averageGrade: 0,
        pendingRegistrations: 0,
    });
    const [topicSummaries, setTopicSummaries] = useState([]);
    const [loading, setLoading] = useState(true);
    const [exportingPdf, setExportingPdf] = useState(false);

    const loadData = async () => {
        setLoading(true);
        try {
            const [statsRes, summariesRes] = await Promise.all([
                statsApi.getDashboardStats(),
                statsApi.getTopicSummaries()
            ]);

            const stats = statsRes.data?.data || statsRes.data;
            if (stats) setStatsData(stats);

            const summaries = summariesRes.data?.data || summariesRes.data || [];
            setTopicSummaries(summaries);
        } catch (err) {
            console.error("Failed to load dashboard statistics:", err);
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
=======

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
>>>>>>> afe8e1ea225358afa79b48ab017aa68fe5c97ce9

    const stats = [
        {
            title: "Total Students",
<<<<<<< HEAD
            value: String(statsData.totalStudents ?? 0),
            change: "Enrolled",
=======
            value: "1,248",
            change: "+12.5%",
>>>>>>> afe8e1ea225358afa79b48ab017aa68fe5c97ce9
            icon: "♙",
            color: "blue",
        },
        {
            title: "Total Lecturers",
<<<<<<< HEAD
            value: String(statsData.totalLecturers ?? 0),
            change: "Faculty",
=======
            value: "86",
            change: "+4.8%",
>>>>>>> afe8e1ea225358afa79b48ab017aa68fe5c97ce9
            icon: "♟",
            color: "purple",
        },
        {
<<<<<<< HEAD
            title: "Total Topics",
            value: String(statsData.totalTopics ?? 0),
            change: `${statsData.assignedTopics} assigned`,
=======
            title: "Total Projects",
            value: "156",
            change: "+8.2%",
>>>>>>> afe8e1ea225358afa79b48ab017aa68fe5c97ce9
            icon: "▣",
            color: "green",
        },
        {
<<<<<<< HEAD
            title: "Average System Grade",
            value: statsData.averageGrade > 0 ? `${statsData.averageGrade.toFixed(2)} / 10` : "N/A",
            change: `${statsData.gradedTopics ?? 0} graded`,
            icon: "★",
=======
            title: "Available Topics",
            value: "42",
            change: "+6.3%",
            icon: "▤",
>>>>>>> afe8e1ea225358afa79b48ab017aa68fe5c97ce9
            color: "orange",
        },
    ];

    const statusData = [
<<<<<<< HEAD
        { label: "Assigned Topics", value: statsData.assignedTopics || 0, color: "#22c55e" },
        { label: "Open Topics", value: statsData.openTopics || 0, color: "#3b82f6" },
        { label: "Pending Applications", value: statsData.pendingRegistrations || 0, color: "#f59e0b" },
    ];

=======
        { label: "Completed", value: 48, color: "#22c55e" },
        { label: "In Progress", value: 72, color: "#3b82f6" },
        { label: "Pending", value: 24, color: "#f59e0b" },
        { label: "At Risk", value: 12, color: "#ef4444" },
    ];

    const totalProjects = statusData.reduce(
        (total, item) => total + item.value,
        0
    );

>>>>>>> afe8e1ea225358afa79b48ab017aa68fe5c97ce9
    return (
        <div className="admin-dashboard">
            <div className="ad-page-header">
                <div>
                    <h1>Dashboard Overview</h1>
<<<<<<< HEAD
                    <p>Real-time university capstone statistics directly connected to SQL Server.</p>
                </div>

                <div style={{ display: "flex", gap: "12px", alignItems: "center" }}>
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
                        {exportingPdf ? "Generating PDF..." : "Export PDF Report"}
                    </button>
                </div>
            </div>

            <div className="ad-stats-grid">
                {stats.map((item, index) => (
                    <div className="ad-stat-card" key={index}>
                        <div className="ad-stat-header">
                            <span className={`ad-stat-icon ${item.color}`}>
                                {item.icon}
                            </span>
                            <span className="ad-stat-change">{item.change}</span>
                        </div>
                        <h3>{item.value}</h3>
                        <p>{item.title}</p>
=======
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
>>>>>>> afe8e1ea225358afa79b48ab017aa68fe5c97ce9
                    </div>
                ))}
            </div>

            <div className="ad-main-grid">
<<<<<<< HEAD
                <div className="ad-card">
                    <div className="ad-card-header">
                        <div>
                            <h2>Capstone Project Topics</h2>
                            <p>Active topics, supervisor assignment, and milestone completion progress</p>
                        </div>
                        <button onClick={() => navigate("/admin/projects")}>View All</button>
                    </div>

                    <div className="ad-table-wrapper">
                        {loading ? (
                            <p style={{ color: "#64748b", padding: "20px" }}>Loading topics from SQL Server...</p>
                        ) : topicSummaries.length === 0 ? (
                            <p style={{ color: "#64748b", padding: "20px" }}>No capstone project topics found in database.</p>
                        ) : (
                            <table className="ad-table">
                                <thead>
                                    <tr>
                                        <th>Project Title</th>
                                        <th>Supervisor</th>
                                        <th>Slots</th>
                                        <th>Milestones Progress</th>
                                        <th>Avg Grade</th>
                                    </tr>
                                </thead>
                                <tbody>
                                    {topicSummaries.slice(0, 6).map((t) => {
                                        const progressPct = t.milestoneCount > 0
                                            ? Math.round((t.completedMilestones / t.milestoneCount) * 100)
                                            : 0;

                                        return (
                                            <tr key={t.topicId}>
                                                <td>
                                                    <strong>{t.topicTitle}</strong>
                                                </td>
                                                <td>{t.supervisorName || "—"}</td>
                                                <td>{t.currentSlots}/{t.maxSlots}</td>
                                                <td>
                                                    <div style={{ display: "flex", alignItems: "center", gap: "8px" }}>
                                                        <div className="ad-progress-bar" style={{ flex: 1, minWidth: "50px" }}>
                                                            <div style={{ width: `${progressPct}%` }}></div>
                                                        </div>
                                                        <span style={{ fontSize: "12px", color: "#64748b" }}>{progressPct}%</span>
                                                    </div>
                                                </td>
                                                <td>
                                                    {t.averageGrade ? (
                                                        <strong style={{ color: "#16a34a" }}>{t.averageGrade.toFixed(2)}</strong>
                                                    ) : (
                                                        <span style={{ color: "#94a3b8" }}>—</span>
                                                    )}
                                                </td>
                                            </tr>
                                        );
                                    })}
                                </tbody>
                            </table>
                        )}
                    </div>
                </div>

                <div className="ad-card">
                    <div className="ad-card-header">
                        <div>
                            <h2>Project Status Overview</h2>
                            <p>Topic distribution in SQL Server database</p>
                        </div>
                    </div>

                    <div className="ad-status-list">
                        {statusData.map((item, idx) => (
                            <div className="ad-status-item" key={idx}>
                                <div className="ad-status-label">
                                    <span style={{ backgroundColor: item.color }}></span>
                                    <span>{item.label}</span>
                                </div>
                                <strong>{item.value}</strong>
=======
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
>>>>>>> afe8e1ea225358afa79b48ab017aa68fe5c97ce9
                            </div>
                        ))}
                    </div>
                </div>
            </div>
        </div>
    );
}
<<<<<<< HEAD
=======

export default AdminDashboard;
>>>>>>> afe8e1ea225358afa79b48ab017aa68fe5c97ce9
