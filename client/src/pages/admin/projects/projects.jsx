import { useMemo, useState, useEffect } from "react";
import { statsApi, topicApi } from "../../../services/api";
import "./projects.css";

export default function AdminProjects() {
    const [projects, setProjects] = useState([]);
    const [loading, setLoading] = useState(true);
    const [error, setError] = useState("");
    const [search, setSearch] = useState("");
    const [statusFilter, setStatusFilter] = useState("All");
    const [selectedProject, setSelectedProject] = useState(null);

    const loadProjects = async () => {
        setLoading(true);
        setError("");
        try {
            const [summariesRes, topicsRes] = await Promise.all([
                statsApi.getTopicSummaries(),
                topicApi.getTopics()
            ]);

            const summaries = summariesRes.data?.data || summariesRes.data || [];
            const topics = topicsRes.data?.data?.items || topicsRes.data?.items || topicsRes.data || [];

            const combined = summaries.map((s) => {
                const topicDetails = topics.find(t => t.id === s.topicId) || {};
                const progressPct = s.milestoneCount > 0
                    ? Math.round((s.completedMilestones / s.milestoneCount) * 100)
                    : 0;

                return {
                    id: s.topicId,
                    name: s.topicTitle,
                    team: s.currentSlots > 0 ? `Student Team (${s.currentSlots})` : "Unassigned",
                    leader: s.supervisorName || "Supervisor not assigned yet",
                    lecturer: s.supervisorName || "Supervisor not assigned yet",
                    department: topicDetails.major || "Computer Science",
                    domain: topicDetails.domain || "General",
                    progress: progressPct,
                    status: s.status === "0" || s.status === "OpenForRegistration" ? "Open" : "Assigned",
                    slots: `${s.currentSlots}/${s.maxSlots}`,
                    milestones: `${s.completedMilestones}/${s.milestoneCount}`,
                    averageGrade: s.averageGrade,
                    description: topicDetails.description || "Capstone project research topic."
                };
            });

            setProjects(combined);
        } catch (err) {
            setError(err.response?.data?.message || "Failed to load projects from server.");
            setProjects([]);
        } finally {
            setLoading(false);
        }
    };

    useEffect(() => {
        loadProjects();
    }, []);

    const filteredProjects = useMemo(() => {
        return projects.filter((project) => {
            const keyword = search.toLowerCase();

            const matchesSearch =
                project.name.toLowerCase().includes(keyword) ||
                project.lecturer.toLowerCase().includes(keyword) ||
                project.department.toLowerCase().includes(keyword);

            const matchesStatus =
                statusFilter === "All" || project.status === statusFilter;

            return matchesSearch && matchesStatus;
        });
    }, [projects, search, statusFilter]);

    const totalAssigned = projects.filter(p => p.status === "Assigned").length;
    const totalOpen = projects.filter(p => p.status === "Open").length;
    const avgProgress = projects.length > 0
        ? Math.round(projects.reduce((acc, p) => acc + p.progress, 0) / projects.length)
        : 0;

    return (
        <div className="admin-projects">
            <div className="ap-page-header">
                <div>
                    <h1>Project Management</h1>
                    <p>Track all active capstone projects, milestones completion, and academic supervision.</p>
                </div>
            </div>

            {error && (
                <div style={{ padding: "12px 16px", background: "#fee2e2", color: "#b91c1c", borderRadius: "8px", marginBottom: "20px" }}>
                    {error}
                </div>
            )}

            <div className="ap-stat-grid">
                <div className="ap-stat-card">
                    <div className="ap-stat-icon blue">▣</div>
                    <div>
                        <p>Total Projects</p>
                        <h2>{projects.length}</h2>
                    </div>
                </div>

                <div className="ap-stat-card">
                    <div className="ap-stat-icon blue-light">⏳</div>
                    <div>
                        <p>Assigned Projects</p>
                        <h2>{totalAssigned}</h2>
                    </div>
                </div>

                <div className="ap-stat-card">
                    <div className="ap-stat-icon green">✓</div>
                    <div>
                        <p>Open for Registration</p>
                        <h2>{totalOpen}</h2>
                    </div>
                </div>

                <div className="ap-stat-card">
                    <div className="ap-stat-icon red">★</div>
                    <div>
                        <p>Avg Milestone Progress</p>
                        <h2>{avgProgress}%</h2>
                    </div>
                </div>
            </div>

            <div className="ap-table-card">
                <div className="ap-toolbar">
                    <div className="ap-search">
                        <span>🔍</span>
                        <input
                            type="text"
                            placeholder="Search projects by title, supervisor or department..."
                            value={search}
                            onChange={(e) => setSearch(e.target.value)}
                        />
                    </div>

                    <div className="ap-filters">
                        <select
                            value={statusFilter}
                            onChange={(e) => setStatusFilter(e.target.value)}
                        >
                            <option value="All">All Status</option>
                            <option value="Assigned">Assigned</option>
                            <option value="Open">Open</option>
                        </select>
                    </div>
                </div>

                {loading ? (
                    <p style={{ color: "#64748b", padding: "20px" }}>Loading projects from SQL Server...</p>
                ) : filteredProjects.length === 0 ? (
                    <div className="ap-empty">No capstone projects found.</div>
                ) : (
                    <div className="ap-table-wrapper">
                        <table className="ap-table">
                            <thead>
                                <tr>
                                    <th>Project Title</th>
                                    <th>Department</th>
                                    <th>Supervisor</th>
                                    <th>Slots</th>
                                    <th>Milestones Progress</th>
                                    <th>Avg Grade</th>
                                    <th>Status</th>
                                    <th>Actions</th>
                                </tr>
                            </thead>
                            <tbody>
                                {filteredProjects.map((p) => (
                                    <tr key={p.id}>
                                        <td className="ap-project-cell">
                                            <strong>{p.name}</strong>
                                            <span>{p.domain}</span>
                                        </td>
                                        <td>{p.department}</td>
                                        <td>{p.lecturer}</td>
                                        <td>{p.slots}</td>
                                        <td className="ap-progress-cell">
                                            <div style={{ display: "flex", justifyContent: "space-between", marginBottom: "4px" }}>
                                                <span style={{ fontSize: "11px", fontWeight: "600", color: "#334155" }}>{p.progress}%</span>
                                                <span style={{ fontSize: "10px", color: "#94a3b8" }}>{p.milestones}</span>
                                            </div>
                                            <div className="ap-progress-track">
                                                <div style={{ width: `${p.progress}%` }}></div>
                                            </div>
                                        </td>
                                        <td>
                                            {p.averageGrade ? (
                                                <strong style={{ color: "#15803d" }}>{p.averageGrade.toFixed(2)}</strong>
                                            ) : (
                                                <span style={{ color: "#94a3b8" }}>—</span>
                                            )}
                                        </td>
                                        <td>
                                            <span className={`ap-status ${p.status === "Open" ? "in-progress" : "completed"}`}>
                                                {p.status}
                                            </span>
                                        </td>
                                        <td>
                                            <div className="ap-actions">
                                                <button
                                                    className="view"
                                                    title="View Details"
                                                    onClick={() => setSelectedProject(p)}
                                                    style={{ width: "auto", padding: "5px 12px", fontSize: "12px", fontWeight: "600" }}
                                                >
                                                    Details
                                                </button>
                                            </div>
                                        </td>
                                    </tr>
                                ))}
                            </tbody>
                        </table>
                    </div>
                )}
            </div>

            {/* Modal Details */}
            {selectedProject && (
                <div className="ap-modal-overlay" onClick={() => setSelectedProject(null)}>
                    <div className="ap-modal ap-details-modal" onClick={(e) => e.stopPropagation()}>
                        <div className="ap-modal-header">
                            <div>
                                <span className="ap-modal-eyebrow">
                                    {selectedProject.status.toUpperCase()}
                                </span>
                                <h2>{selectedProject.name}</h2>
                                <p>
                                    {selectedProject.domain} · {selectedProject.department}
                                </p>
                            </div>
                            <button className="ap-close-button" onClick={() => setSelectedProject(null)}>✕</button>
                        </div>

                        <div className="ap-details-content">
                            <div className="ap-detail-block">
                                <label>Description</label>
                                <p>{selectedProject.description}</p>
                            </div>

                            <div className="ap-detail-grid">
                                <div className="ap-detail-block">
                                    <span>Supervisor</span>
                                    <strong>{selectedProject.lecturer}</strong>
                                </div>
                                <div className="ap-detail-block">
                                    <span>Slots Enrolled</span>
                                    <strong>{selectedProject.slots} Students</strong>
                                </div>
                                <div className="ap-detail-block">
                                    <span>Milestone Progress</span>
                                    <strong style={{ color: "#2563eb" }}>{selectedProject.progress}% ({selectedProject.milestones})</strong>
                                </div>
                                <div className="ap-detail-block">
                                    <span>Average Grade</span>
                                    <strong style={{ color: selectedProject.averageGrade ? "#15803d" : "#64748b" }}>
                                        {selectedProject.averageGrade ? `${selectedProject.averageGrade.toFixed(2)} / 10` : "Not graded"}
                                    </strong>
                                </div>
                            </div>

                            <div className="ap-modal-actions">
                                <button
                                    className="ap-cancel-button"
                                    onClick={() => setSelectedProject(null)}
                                >
                                    Close
                                </button>
                            </div>
                        </div>
                    </div>
                </div>
            )}
        </div>
    );
}
