import { useState, useEffect } from "react";
import { Link, useNavigate } from "react-router-dom";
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

    const stats = [
        {
            title: "Total Students",
            value: String(statsData.totalStudents ?? 0),
            change: "Enrolled",
            icon: "♙",
            color: "blue",
        },
        {
            title: "Total Lecturers",
            value: String(statsData.totalLecturers ?? 0),
            change: "Faculty",
            icon: "♟",
            color: "purple",
        },
        {
            title: "Total Topics",
            value: String(statsData.totalTopics ?? 0),
            change: `${statsData.assignedTopics} assigned`,
            icon: "▣",
            color: "green",
        },
        {
            title: "Average System Grade",
            value: statsData.publishedResults > 0 ? `${statsData.averageGrade.toFixed(2)} / 100` : "N/A",
            change: `${statsData.gradedTopics ?? 0} graded`,
            icon: "★",
            color: "orange",
        },
    ];

    const statusData = [
        { label: "Assigned Topics", value: statsData.assignedTopics || 0, color: "#22c55e" },
        { label: "Open Topics", value: statsData.openTopics || 0, color: "#3b82f6" },
        { label: "Pending Applications", value: statsData.pendingRegistrations || 0, color: "#f59e0b" },
    ];

    return (
        <div className="admin-dashboard">
            <div className="ad-page-header">
                <div>
                    <h1>Dashboard Overview</h1>
                    <p>Real-time university capstone statistics directly connected to SQL Server.</p>
                </div>

                <div style={{ display: "flex", gap: "12px", alignItems: "center" }}>
                    <Link to="/admin/reports" style={{ color: "#1d4ed8", fontSize: "13px", fontWeight: 600, textDecoration: "none" }}>
                        Statistics & Reports →
                    </Link>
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
                    </div>
                ))}
            </div>

            <div className="ad-main-grid">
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
                                        <th>Avg Grade / 100</th>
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
                                                    {t.averageGrade != null ? (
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
                            </div>
                        ))}
                    </div>
                </div>
            </div>
        </div>
    );
}
