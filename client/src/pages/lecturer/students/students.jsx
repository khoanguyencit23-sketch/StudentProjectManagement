
import { useState } from "react";
import "./students.css";

const initialTeams = [
    {
        id: "CPMS-2026-001",
        project: "AI-based Student Recommendation System",
        teamName: "AI Innovators",
        leader: "Nguyen Van A",
        members: [
            { name: "Nguyen Van A", studentId: "EIU20230001", email: "vana@eiu.edu.vn" },
            { name: "Tran Thi B", studentId: "EIU20230002", email: "thib@eiu.edu.vn" },
            { name: "Le Van C", studentId: "EIU20230003", email: "vanc@eiu.edu.vn" }
        ],
        progress: 75,
        status: "In Progress",
        startDate: "2026-09-01",
        deadline: "2026-12-20",
        description: "Develop an AI-powered recommendation system to suggest suitable learning paths for university students."
    },
    {
        id: "CPMS-2026-002",
        project: "E-commerce Platform",
        teamName: "Web Masters",
        leader: "Pham Thi D",
        members: [
            { name: "Pham Thi D", studentId: "EIU20230004", email: "thid@eiu.edu.vn" },
            { name: "Hoang Van E", studentId: "EIU20230005", email: "vane@eiu.edu.vn" },
            { name: "Do Thi F", studentId: "EIU20230006", email: "thif@eiu.edu.vn" }
        ],
        progress: 55,
        status: "In Progress",
        startDate: "2026-09-05",
        deadline: "2026-12-25",
        description: "Build an e-commerce platform with product management, shopping cart, and order processing."
    },
    {
        id: "CPMS-2026-003",
        project: "Smart Home IoT System",
        teamName: "Smart Living",
        leader: "Hoang Van G",
        members: [
            { name: "Hoang Van G", studentId: "EIU20230007", email: "vang@eiu.edu.vn" },
            { name: "Nguyen Thi H", studentId: "EIU20230008", email: "thih@eiu.edu.vn" }
        ],
        progress: 90,
        status: "Review",
        startDate: "2026-08-20",
        deadline: "2026-12-18",
        description: "Design an IoT system to monitor and control smart home devices."
    },
    {
        id: "CPMS-2026-004",
        project: "Cloud-based Learning Management System",
        teamName: "Cloud Builders",
        leader: "Tran Van I",
        members: [
            { name: "Tran Van I", studentId: "EIU20230009", email: "vani@eiu.edu.vn" },
            { name: "Pham Van K", studentId: "EIU20230010", email: "vank@eiu.edu.vn" },
            { name: "Le Thi L", studentId: "EIU20230011", email: "thil@eiu.edu.vn" }
        ],
        progress: 30,
        status: "At Risk",
        startDate: "2026-09-10",
        deadline: "2027-01-15",
        description: "Create a cloud-based learning management system for university courses."
    }
];

function Students() {
    const [teams] = useState(initialTeams);
    const [searchTerm, setSearchTerm] = useState("");
    const [statusFilter, setStatusFilter] = useState("All");
    const [selectedTeam, setSelectedTeam] = useState(null);

    const filteredTeams = teams.filter((team) => {
        const keyword = searchTerm.toLowerCase();

        const matchesSearch =
            team.project.toLowerCase().includes(keyword) ||
            team.teamName.toLowerCase().includes(keyword) ||
            team.leader.toLowerCase().includes(keyword) ||
            team.members.some((member) =>
                member.name.toLowerCase().includes(keyword)
            );

        const matchesStatus =
            statusFilter === "All" || team.status === statusFilter;

        return matchesSearch && matchesStatus;
    });

    const formatDate = (date) => {
        return new Date(`${date}T00:00:00`).toLocaleDateString("en-GB");
    };

    return (
        <div className="lecturer-students-page">
            <div className="lecturer-students-header">
                <div>
                    <h1>Supervise Students</h1>
                    <p>Monitor your student teams and their capstone project progress.</p>
                </div>
            </div>

            <div className="lecturer-student-stats">
                <div className="lecturer-student-stat">
                    <span>Total Teams</span>
                    <strong>{teams.length}</strong>
                </div>

                <div className="lecturer-student-stat">
                    <span>Total Students</span>
                    <strong>
                        {teams.reduce((total, team) => total + team.members.length, 0)}
                    </strong>
                </div>

                <div className="lecturer-student-stat">
                    <span>In Progress</span>
                    <strong>
                        {teams.filter((team) => team.status === "In Progress").length}
                    </strong>
                </div>

                <div className="lecturer-student-stat">
                    <span>Need Attention</span>
                    <strong>
                        {teams.filter((team) => team.status === "At Risk").length}
                    </strong>
                </div>
            </div>

            <div className="lecturer-students-toolbar">
                <input
                    type="text"
                    placeholder="Search by project, team or student..."
                    value={searchTerm}
                    onChange={(e) => setSearchTerm(e.target.value)}
                />

                <select
                    value={statusFilter}
                    onChange={(e) => setStatusFilter(e.target.value)}
                >
                    <option value="All">All Status</option>
                    <option value="In Progress">In Progress</option>
                    <option value="Review">Review</option>
                    <option value="At Risk">At Risk</option>
                </select>
            </div>

            <div className="lecturer-students-table-wrapper">
                <table className="lecturer-students-table">
                    <thead>
                        <tr>
                            <th>Project / Team</th>
                            <th>Team Leader</th>
                            <th>Members</th>
                            <th>Progress</th>
                            <th>Deadline</th>
                            <th>Status</th>
                            <th>Action</th>
                        </tr>
                    </thead>

                    <tbody>
                        {filteredTeams.map((team) => (
                            <tr key={team.id}>
                                <td>
                                    <div className="lecturer-student-project">
                                        <strong>{team.project}</strong>
                                        <span>{team.teamName} · {team.id}</span>
                                    </div>
                                </td>

                                <td>{team.leader}</td>
                                <td>{team.members.length} Students</td>

                                <td>
                                    <div className="lecturer-student-progress">
                                        <div>
                                            <span>{team.progress}%</span>
                                        </div>
                                        <div className="lecturer-student-progress-track">
                                            <div
                                                style={{ width: `${team.progress}%` }}
                                            ></div>
                                        </div>
                                    </div>
                                </td>

                                <td>{formatDate(team.deadline)}</td>

                                <td>
                                    <span className={`lecturer-student-status ${team.status.toLowerCase().replace(" ", "-")}`}>
                                        {team.status}
                                    </span>
                                </td>

                                <td>
                                    <button
                                        className="lecturer-student-view-btn"
                                        onClick={() => setSelectedTeam(team)}
                                    >
                                        View Details
                                    </button>
                                </td>
                            </tr>
                        ))}

                        {filteredTeams.length === 0 && (
                            <tr>
                                <td colSpan="7" className="lecturer-students-empty">
                                    No student teams found.
                                </td>
                            </tr>
                        )}
                    </tbody>
                </table>
            </div>

            {selectedTeam && (
                <div
                    className="lecturer-student-modal-overlay"
                    onClick={() => setSelectedTeam(null)}
                >
                    <div
                        className="lecturer-student-modal"
                        onClick={(e) => e.stopPropagation()}
                    >
                        <div className="lecturer-student-modal-header">
                            <div>
                                <h2>Team Details</h2>
                                <p>{selectedTeam.id}</p>
                            </div>

                            <button
                                type="button"
                                onClick={() => setSelectedTeam(null)}
                            >
                                ×
                            </button>
                        </div>

                        <div className="lecturer-student-detail-section">
                            <span>PROJECT</span>
                            <h3>{selectedTeam.project}</h3>
                            <p>{selectedTeam.description}</p>
                        </div>

                        <div className="lecturer-student-detail-grid">
                            <div>
                                <span>Team Name</span>
                                <strong>{selectedTeam.teamName}</strong>
                            </div>

                            <div>
                                <span>Team Leader</span>
                                <strong>{selectedTeam.leader}</strong>
                            </div>

                            <div>
                                <span>Start Date</span>
                                <strong>{formatDate(selectedTeam.startDate)}</strong>
                            </div>

                            <div>
                                <span>Deadline</span>
                                <strong>{formatDate(selectedTeam.deadline)}</strong>
                            </div>
                        </div>

                        <div className="lecturer-student-detail-section">
                            <div className="lecturer-student-detail-title">
                                <h3>Project Progress</h3>
                                <strong>{selectedTeam.progress}%</strong>
                            </div>

                            <div className="lecturer-student-progress-track large">
                                <div style={{ width: `${selectedTeam.progress}%` }}></div>
                            </div>
                        </div>

                        <div className="lecturer-student-detail-section">
                            <h3>Team Members</h3>

                            <div className="lecturer-student-member-list">
                                {selectedTeam.members.map((member) => (
                                    <div
                                        className="lecturer-student-member"
                                        key={member.studentId}
                                    >
                                        <div className="lecturer-student-member-avatar">
                                            {member.name.charAt(0)}
                                        </div>

                                        <div>
                                            <strong>{member.name}</strong>
                                            <span>{member.studentId}</span>
                                            <span>{member.email}</span>
                                        </div>

                                        {member.name === selectedTeam.leader && (
                                            <span className="lecturer-student-leader">
                                                Leader
                                            </span>
                                        )}
                                    </div>
                                ))}
                            </div>
                        </div>

                        <div className="lecturer-student-modal-actions">
                            <button
                                type="button"
                                onClick={() => setSelectedTeam(null)}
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

export default Students;
