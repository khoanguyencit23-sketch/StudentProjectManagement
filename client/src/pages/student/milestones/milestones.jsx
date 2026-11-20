<<<<<<< HEAD
import { useState, useEffect } from "react";
import { milestoneApi, topicApi } from "../../../services/api";
import "./milestones.css";

export default function Milestones() {
    const [milestones, setMilestones] = useState([]);
    const [topicTitle, setTopicTitle] = useState("");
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
                return;
            }

            setTopicTitle(approved.topicTitle);
            const response = await milestoneApi.getMilestones({ topicId: approved.topicId });
            const items = response.data?.data || response.data || [];
            const now = new Date();

            setMilestones(
                items.map((m) => {
                    const deadlineDate = new Date(m.deadline);
                    const isOverdue = deadlineDate < now;
                    return {
                        id: m.id,
                        orderIndex: m.orderIndex,
                        title: m.title,
                        description: m.description,
                        startDate: m.createdAt ? new Date(m.createdAt).toLocaleDateString() : "N/A",
                        deadline: deadlineDate.toLocaleDateString(),
                        status: isOverdue ? "Overdue" : "In Progress",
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

    const filteredMilestones = milestones.filter((milestone) => {
        return activeFilter === "All" || milestone.status === activeFilter;
    });

    const overdueCount = milestones.filter(m => m.status === "Overdue").length;
    const inProgressCount = milestones.filter(m => m.status === "In Progress").length;
=======

import { useState } from "react";
import "./milestones.css";

const milestoneData = [
    {
        id: 1,
        title: "Project Proposal",
        description: "Submit the initial project proposal and objectives.",
        startDate: "01/11/2026",
        deadline: "15/11/2026",
        status: "Completed"
    },
    {
        id: 2,
        title: "Requirement Analysis",
        description: "Collect and analyze system requirements.",
        startDate: "16/11/2026",
        deadline: "15/12/2026",
        status: "Completed"
    },
    {
        id: 3,
        title: "System Design",
        description: "Prepare system architecture, database and UI designs.",
        startDate: "16/12/2026",
        deadline: "15/01/2027",
        status: "In Progress"
    },
    {
        id: 4,
        title: "Implementation",
        description: "Develop and integrate the main system features.",
        startDate: "16/01/2027",
        deadline: "15/03/2027",
        status: "Upcoming"
    },
    {
        id: 5,
        title: "Testing & Evaluation",
        description: "Test the system and fix identified issues.",
        startDate: "16/03/2027",
        deadline: "15/04/2027",
        status: "Upcoming"
    },
    {
        id: 6,
        title: "Final Submission",
        description: "Submit the completed project and final documentation.",
        startDate: "16/04/2027",
        deadline: "30/04/2027",
        status: "Upcoming"
    }
];

function Milestones() {
    const [activeFilter, setActiveFilter] = useState("All");

    const filteredMilestones = milestoneData.filter((milestone) => {
        return activeFilter === "All" || milestone.status === activeFilter;
    });

    const completedCount = milestoneData.filter(
        (milestone) => milestone.status === "Completed"
    ).length;

    const progress = Math.round(
        (completedCount / milestoneData.length) * 100
    );
>>>>>>> afe8e1ea225358afa79b48ab017aa68fe5c97ce9

    return (
        <div className="milestones-page">
            <div className="milestones-header">
                <div>
                    <h1>Project Milestones</h1>
<<<<<<< HEAD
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
                        {["All", "In Progress", "Overdue"].map((filter) => (
                            <button
                                key={filter}
                                className={`filter-btn ${activeFilter === filter ? "active" : ""}`}
                                onClick={() => setActiveFilter(filter)}
                                type="button"
=======
                    <p>Track your project stages, progress and deadlines.</p>
                </div>
                <span className="milestones-project-code">CPMS-2026-002</span>
            </div>

            <div className="milestones-stats">
                <div className="milestone-stat-card">
                    <span>Total Milestones</span>
                    <h2>{milestoneData.length}</h2>
                </div>

                <div className="milestone-stat-card">
                    <span>Completed</span>
                    <h2>{completedCount}</h2>
                </div>

                <div className="milestone-stat-card">
                    <span>In Progress</span>
                    <h2>{milestoneData.filter(m => m.status === "In Progress").length}</h2>
                </div>

                <div className="milestone-stat-card">
                    <span>Upcoming</span>
                    <h2>{milestoneData.filter(m => m.status === "Upcoming").length}</h2>
                </div>
            </div>

            <section className="milestones-progress-panel">
                <div className="milestones-progress-heading">
                    <div>
                        <h2>Overall Progress</h2>
                        <p>Project milestone completion</p>
                    </div>
                    <strong>{progress}%</strong>
                </div>

                <div className="milestones-progress-track">
                    <div style={{ width: `${progress}%` }}></div>
                </div>

                <p className="milestones-progress-note">
                    {completedCount} out of {milestoneData.length} milestones completed
                </p>
            </section>

            <section className="milestones-list-panel">
                <div className="milestones-toolbar">
                    <h2>Milestone Timeline</h2>

                    <div className="milestones-filters">
                        {["All", "Completed", "In Progress", "Upcoming"].map((filter) => (
                            <button
                                key={filter}
                                className={activeFilter === filter ? "active" : ""}
                                onClick={() => setActiveFilter(filter)}
>>>>>>> afe8e1ea225358afa79b48ab017aa68fe5c97ce9
                            >
                                {filter}
                            </button>
                        ))}
                    </div>
                </div>

<<<<<<< HEAD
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
                                            <span className="milestone-id">Milestone #{milestone.orderIndex}</span>
                                            <h3>{milestone.title}</h3>
                                        </div>
                                        <span className={`milestone-badge ${milestone.status.toLowerCase().replace(" ", "-")}`}>
                                            {milestone.status}
                                        </span>
                                    </div>
                                    <p>{milestone.description}</p>
                                    <div className="milestone-dates">
=======
                <div className="milestones-list">
                    {filteredMilestones.length > 0 ? (
                        filteredMilestones.map((milestone) => (
                            <div className="milestone-card" key={milestone.id}>
                                <div className={`milestone-indicator ${milestone.status.toLowerCase().replace(" ", "-")}`}>
                                    {milestone.status === "Completed" ? "✓" : milestone.id}
                                </div>

                                <div className="milestone-card-content">
                                    <div className="milestone-card-heading">
                                        <h3>{milestone.title}</h3>
                                        <span className={`milestone-card-status ${milestone.status.toLowerCase().replace(" ", "-")}`}>
                                            {milestone.status}
                                        </span>
                                    </div>

                                    <p>{milestone.description}</p>

                                    <div className="milestone-card-dates">
                                        <span>Start: {milestone.startDate}</span>
>>>>>>> afe8e1ea225358afa79b48ab017aa68fe5c97ce9
                                        <span>Deadline: {milestone.deadline}</span>
                                    </div>
                                </div>
                            </div>
<<<<<<< HEAD
                        ))}
                    </div>
                )}
            </div>
        </div>
    );
}
=======
                        ))
                    ) : (
                        <p className="milestones-empty">No milestones found.</p>
                    )}
                </div>
            </section>
        </div>
    );
}

export default Milestones;
>>>>>>> afe8e1ea225358afa79b48ab017aa68fe5c97ce9
