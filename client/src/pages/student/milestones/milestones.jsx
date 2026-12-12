import { useState, useEffect } from "react";
import { milestoneApi, topicApi } from "../../../services/api";
import StudentTaskProgressPanel from "./StudentTaskProgressPanel";
import "./milestones.css";

export default function Milestones() {
    const [milestones, setMilestones] = useState([]);
    const [topicTitle, setTopicTitle] = useState("");
    const [topicId, setTopicId] = useState("");
    const [loading, setLoading] = useState(true);
    const [error, setError] = useState("");
    const [activeFilter, setActiveFilter] = useState("All");

    const fetchMilestones = async () => {
        setLoading(true);
        setError("");
        try {
            const appRes = await topicApi.getMyApplications();
            const apps = appRes.data?.data || appRes.data || [];
            const approved = apps.find(a => a.status === 1 || a.status === "Approved");

            if (!approved) {
                setMilestones([]);
                setTopicId("");
                setTopicTitle("");
                return;
            }

            setTopicId(approved.topicId);
            setTopicTitle(approved.topicTitle);
            const response = await milestoneApi.getMilestones({ topicId: approved.topicId });
            const items = response.data?.data || response.data || [];
            const milestoneStatuses = { 0: "Planned", 1: "In Progress", 2: "Completed" };
            setMilestones(
                items.map((m) => {
                    const deadlineDate = new Date(m.deadline);
                    return {
                        id: m.id,
                        type: m.type,
                        title: m.title,
                        description: m.description,
                        startDate: m.createdAt ? new Date(m.createdAt).toLocaleDateString() : "N/A",
                        deadline: deadlineDate.toLocaleDateString(),
                        status: milestoneStatuses[m.status] || m.status || "Planned",
                        isOverdue: Boolean(m.isOverdue),
                    };
                })
            );
        } catch (err) {
            setError(err.response?.data?.message || "Unable to load milestones from server.");
            setMilestones([]);
        } finally {
            setLoading(false);
        }
    };

    useEffect(() => {
        fetchMilestones();
    }, []);

    const filteredMilestones = milestones.filter((milestone) =>
        activeFilter === "All" || milestone.status === activeFilter
    );

    const overdueCount = milestones.filter((m) => m.isOverdue).length;
    const inProgressCount = milestones.filter((m) => m.status === "In Progress").length;

    return (
        <div className="milestones-page">
            <div className="milestones-header">
                <div>
                    <h1>Project Milestones</h1>
                    <p>Track your project stages, progress, and upcoming deadlines.</p>
                </div>
                {topicTitle && (
                    <span className="milestones-project-code">{topicTitle}</span>
                )}
            </div>

            {error && (
                <div style={{ padding: "12px 16px", background: "#fee2e2", color: "#b91c1c", borderRadius: "8px", marginBottom: "20px" }}>
                    {error}
                </div>
            )}

            <div className="milestones-stats">
                <div className="milestone-stat-card">
                    <span>Total Milestones</span>
                    <h2>{milestones.length}</h2>
                </div>
                <div className="milestone-stat-card">
                    <span>Active / In Progress</span>
                    <h2 style={{ color: "#2563eb" }}>{inProgressCount}</h2>
                </div>
                <div className="milestone-stat-card">
                    <span>Passed Deadline</span>
                    <h2 style={{ color: "#dc2626" }}>{overdueCount}</h2>
                </div>
            </div>

            <div className="milestones-panel">
                <div className="milestones-toolbar">
                    <div className="milestones-filters">
                        {["All", "Planned", "In Progress", "Completed"].map((filter) => (
                            <button
                                key={filter}
                                className={`filter-btn ${activeFilter === filter ? "active" : ""}`}
                                onClick={() => setActiveFilter(filter)}
                                type="button"
                            >
                                {filter}
                            </button>
                        ))}
                    </div>
                </div>

                {loading ? (
                    <p style={{ color: "#64748b", padding: "20px 0" }}>Loading project milestones...</p>
                ) : milestones.length === 0 ? (
                    <div style={{ textAlign: "center", padding: "40px 20px" }}>
                        <div style={{ fontSize: "36px", marginBottom: "12px" }}>◷</div>
                        <h3 style={{ color: "#1e293b", margin: "0 0 8px 0" }}>No Milestones Found</h3>
                        <p style={{ color: "#64748b", fontSize: "14px", margin: 0, maxWidth: "450px", marginLeft: "auto", marginRight: "auto" }}>
                            {topicTitle
                                ? "Your supervisor has not defined milestones for this project yet."
                                : "You must be registered in an approved capstone topic to view project milestones."}
                        </p>
                    </div>
                ) : (
                    <div className="milestones-timeline">
                        {filteredMilestones.map((milestone) => (
                            <div key={milestone.id} className="milestone-item">
                                <div className="milestone-marker"></div>
                                <div className="milestone-content">
                                    <div className="milestone-top">
                                        <div>
                                            <span className="milestone-id">Milestone · {milestone.type === 1 ? "Proposal" : milestone.type === 2 ? "Midterm" : milestone.type === 3 ? "Final" : "Project stage"}</span>
                                            <h3>{milestone.title}</h3>
                                        </div>
                                        <div style={{ display: "flex", gap: 6, alignItems: "center", flexWrap: "wrap" }}>
                                            <span className={`milestone-badge ${milestone.status.toLowerCase().replace(" ", "-")}`}>{milestone.status}</span>
                                            {milestone.isOverdue && <span className="milestone-badge overdue">Overdue warning</span>}
                                        </div>
                                    </div>
                                    <p>{milestone.description}</p>
                                    <div className="milestone-dates">
                                        <span>Deadline: {milestone.deadline}</span>
                                    </div>
                                </div>
                            </div>
                        ))}
                    </div>
                )}
            </div>
            {topicId && <StudentTaskProgressPanel topicId={topicId} />}
        </div>
    );
}
