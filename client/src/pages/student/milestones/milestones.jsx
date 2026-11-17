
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

    return (
        <div className="milestones-page">
            <div className="milestones-header">
                <div>
                    <h1>Project Milestones</h1>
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
                            >
                                {filter}
                            </button>
                        ))}
                    </div>
                </div>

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
                                        <span>Deadline: {milestone.deadline}</span>
                                    </div>
                                </div>
                            </div>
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
