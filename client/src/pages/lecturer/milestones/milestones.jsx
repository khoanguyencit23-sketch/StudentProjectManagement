
import { useMemo, useState } from "react";
import "./milestones.css";

const initialMilestones = [
    {
        id: 1,
        project: "AI-based Student Recommendation System",
        team: "AI Innovators",
        milestone: "Project Proposal",
        deadline: "2026-11-20",
        submitted: "2026-11-18",
        status: "Approved",
        feedback: "The proposal is clear and well structured.",
    },
    {
        id: 2,
        project: "E-commerce Platform",
        team: "Web Masters",
        milestone: "Requirement Analysis",
        deadline: "2026-11-22",
        submitted: "2026-11-21",
        status: "Pending Review",
        feedback: "Waiting for lecturer review.",
    },
    {
        id: 3,
        project: "Smart Home IoT System",
        team: "Smart Living",
        milestone: "System Design",
        deadline: "2026-11-25",
        submitted: "Not submitted",
        status: "Upcoming",
        feedback: "No submission received yet.",
    },
    {
        id: 4,
        project: "Cloud-based Learning Management System",
        team: "Cloud Builders",
        milestone: "Project Proposal",
        deadline: "2026-11-19",
        submitted: "Not submitted",
        status: "Overdue",
        feedback: "The submission deadline has passed.",
    },
    {
        id: 5,
        project: "AI-based Student Recommendation System",
        team: "AI Innovators",
        milestone: "Requirement Analysis",
        deadline: "2026-12-05",
        submitted: "Not submitted",
        status: "Upcoming",
        feedback: "Waiting for team submission.",
    },
    {
        id: 6,
        project: "E-commerce Platform",
        team: "Web Masters",
        milestone: "Project Proposal",
        deadline: "2026-11-15",
        submitted: "2026-11-14",
        status: "Approved",
        feedback: "Good work. Requirements are understandable.",
    },
];

function formatDate(date) {
    if (date === "Not submitted") return date;

    return new Date(`${date}T00:00:00`).toLocaleDateString("en-GB");
}

function LecturerMilestones() {
    const [milestones] = useState(initialMilestones);
    const [search, setSearch] = useState("");
    const [filter, setFilter] = useState("All");
    const [selectedMilestone, setSelectedMilestone] = useState(null);

    const filteredMilestones = useMemo(() => {
        return milestones.filter((item) => {
            const keyword = search.toLowerCase();

            const matchesSearch =
                item.project.toLowerCase().includes(keyword) ||
                item.team.toLowerCase().includes(keyword) ||
                item.milestone.toLowerCase().includes(keyword);

            const matchesFilter =
                filter === "All" || item.status === filter;

            return matchesSearch && matchesFilter;
        });
    }, [milestones, search, filter]);

    const approvedCount = milestones.filter(
        (item) => item.status === "Approved"
    ).length;

    const pendingCount = milestones.filter(
        (item) => item.status === "Pending Review"
    ).length;

    const upcomingCount = milestones.filter(
        (item) => item.status === "Upcoming"
    ).length;

    const overdueCount = milestones.filter(
        (item) => item.status === "Overdue"
    ).length;

    return (
        <div className="lecturer-milestones">
            <div className="lm-page-header">
                <div>
                    <h1>Milestones Management</h1>
                    <p>Track project milestones and review student progress.</p>
                </div>
            </div>

            <div className="lm-stat-grid">
                <div className="lm-stat-card">
                    <div className="lm-stat-icon blue">▤</div>
                    <div>
                        <p>Total Milestones</p>
                        <h2>{milestones.length}</h2>
                    </div>
                </div>

                <div className="lm-stat-card">
                    <div className="lm-stat-icon green">✓</div>
                    <div>
                        <p>Approved</p>
                        <h2>{approvedCount}</h2>
                    </div>
                </div>

                <div className="lm-stat-card">
                    <div className="lm-stat-icon orange">◷</div>
                    <div>
                        <p>Pending Review</p>
                        <h2>{pendingCount}</h2>
                    </div>
                </div>

                <div className="lm-stat-card">
                    <div className="lm-stat-icon red">!</div>
                    <div>
                        <p>Overdue</p>
                        <h2>{overdueCount}</h2>
                    </div>
                </div>
            </div>

            <div className="lm-overview-card">
                <div className="lm-overview-heading">
                    <div>
                        <h2>Milestone Overview</h2>
                        <p>Current status of all supervised project milestones.</p>
                    </div>
                    <span>{upcomingCount} upcoming</span>
                </div>

                <div className="lm-overview-bar">
                    <div
                        className="lm-bar-approved"
                        style={{
                            width: `${(approvedCount / milestones.length) * 100}%`,
                        }}
                    />
                    <div
                        className="lm-bar-pending"
                        style={{
                            width: `${(pendingCount / milestones.length) * 100}%`,
                        }}
                    />
                    <div
                        className="lm-bar-upcoming"
                        style={{
                            width: `${(upcomingCount / milestones.length) * 100}%`,
                        }}
                    />
                    <div
                        className="lm-bar-overdue"
                        style={{
                            width: `${(overdueCount / milestones.length) * 100}%`,
                        }}
                    />
                </div>

                <div className="lm-legend">
                    <span><i className="approved-dot" /> Approved</span>
                    <span><i className="pending-dot" /> Pending Review</span>
                    <span><i className="upcoming-dot" /> Upcoming</span>
                    <span><i className="overdue-dot" /> Overdue</span>
                </div>
            </div>

            <div className="lm-table-card">
                <div className="lm-table-heading">
                    <div>
                        <h2>All Milestones</h2>
                        <p>Review milestone submissions from your teams.</p>
                    </div>
                    <span className="lm-result-count">
                        {filteredMilestones.length} results
                    </span>
                </div>

                <div className="lm-toolbar">
                    <div className="lm-search">
                        <span>⌕</span>
                        <input
                            type="text"
                            placeholder="Search project, team or milestone..."
                            value={search}
                            onChange={(e) => setSearch(e.target.value)}
                        />
                    </div>

                    <select
                        value={filter}
                        onChange={(e) => setFilter(e.target.value)}
                    >
                        <option value="All">All Status</option>
                        <option value="Approved">Approved</option>
                        <option value="Pending Review">Pending Review</option>
                        <option value="Upcoming">Upcoming</option>
                        <option value="Overdue">Overdue</option>
                    </select>
                </div>

                <div className="lm-table-wrapper">
                    <table className="lm-table">
                        <thead>
                            <tr>
                                <th>PROJECT / TEAM</th>
                                <th>MILESTONE</th>
                                <th>DEADLINE</th>
                                <th>SUBMITTED</th>
                                <th>STATUS</th>
                                <th>ACTION</th>
                            </tr>
                        </thead>

                        <tbody>
                            {filteredMilestones.map((item) => (
                                <tr key={item.id}>
                                    <td>
                                        <strong>{item.project}</strong>
                                        <small>{item.team}</small>
                                    </td>
                                    <td>{item.milestone}</td>
                                    <td>{formatDate(item.deadline)}</td>
                                    <td>{formatDate(item.submitted)}</td>
                                    <td>
                                        <span
                                            className={`lm-status ${item.status
                                                .toLowerCase()
                                                .replaceAll(" ", "-")}`}
                                        >
                                            {item.status}
                                        </span>
                                    </td>
                                    <td>
                                        <button
                                            className="lm-view-btn"
                                            onClick={() =>
                                                setSelectedMilestone(item)
                                            }
                                        >
                                            View Details
                                        </button>
                                    </td>
                                </tr>
                            ))}

                            {filteredMilestones.length === 0 && (
                                <tr>
                                    <td colSpan="6" className="lm-empty">
                                        No milestones found.
                                    </td>
                                </tr>
                            )}
                        </tbody>
                    </table>
                </div>
            </div>

            {selectedMilestone && (
                <div
                    className="lm-modal-overlay"
                    onClick={() => setSelectedMilestone(null)}
                >
                    <div
                        className="lm-modal"
                        onClick={(e) => e.stopPropagation()}
                    >
                        <div className="lm-modal-header">
                            <div>
                                <h2>Milestone Details</h2>
                                <p>Review the milestone information below.</p>
                            </div>
                            <button
                                onClick={() => setSelectedMilestone(null)}
                            >
                                ×
                            </button>
                        </div>

                        <div className="lm-detail-list">
                            <div>
                                <span>Project</span>
                                <strong>{selectedMilestone.project}</strong>
                            </div>
                            <div>
                                <span>Team</span>
                                <strong>{selectedMilestone.team}</strong>
                            </div>
                            <div>
                                <span>Milestone</span>
                                <strong>{selectedMilestone.milestone}</strong>
                            </div>
                            <div>
                                <span>Deadline</span>
                                <strong>
                                    {formatDate(selectedMilestone.deadline)}
                                </strong>
                            </div>
                            <div>
                                <span>Submission Date</span>
                                <strong>
                                    {formatDate(selectedMilestone.submitted)}
                                </strong>
                            </div>
                            <div>
                                <span>Status</span>
                                <strong>{selectedMilestone.status}</strong>
                            </div>
                        </div>

                        <div className="lm-feedback">
                            <h3>Lecturer Feedback</h3>
                            <p>{selectedMilestone.feedback}</p>
                        </div>

                        <div className="lm-modal-actions">
                            <button
                                onClick={() => setSelectedMilestone(null)}
                            >
                                Close
                            </button>
                        </div>
                    </div>
                </div>
            )}
        </div>
    );
}

export default LecturerMilestones;
