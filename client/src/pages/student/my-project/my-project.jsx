<<<<<<< HEAD
import { useState, useEffect } from "react";
import { Link } from "react-router-dom";
import { topicApi, milestoneApi, gradingApi } from "../../../services/api";
import "./my-project.css";

export default function MyProject() {
    const [project, setProject] = useState(null);
    const [milestones, setMilestones] = useState([]);
    const [progressPercentage, setProgressPercentage] = useState(0);
    const [grade, setGrade] = useState(null);
    const [loading, setLoading] = useState(true);
    const [error, setError] = useState("");

    const loadMyProject = async () => {
        setLoading(true);
        setError("");
        try {
            // Lấy applications của sinh viên
            const appRes = await topicApi.getMyApplications();
            const apps = appRes.data?.data || appRes.data || [];
            const approved = apps.find(a => a.status === 1 || a.status === "Approved");

            if (!approved) {
                setProject(null);
                return;
            }

            // Lấy thông tin chi tiết đề tài
            const topicRes = await topicApi.getTopicById(approved.topicId);
            const topicData = topicRes.data?.data || topicRes.data;

            setProject({
                id: topicData.id,
                registrationId: approved.id,
                title: topicData.title,
                domain: topicData.domain || "General",
                major: topicData.major || "Computer Science",
                description: topicData.description,
                status: topicData.status === 0 || topicData.status === "OpenForRegistration" ? "In Progress" : "Active",
                supervisorName: topicData.supervisorName || "Supervisor",
                supervisorEmail: topicData.supervisorEmail,
                createdAt: topicData.createdAt
            });

            // Lấy milestones và progress
            try {
                const [msRes, progRes, gradeRes] = await Promise.all([
                    milestoneApi.getMilestones({ topicId: approved.topicId }),
                    milestoneApi.getTopicProgress(approved.topicId).catch(() => null),
                    gradingApi.getGradeByRegistration(approved.id).catch(() => null)
                ]);

                const msItems = msRes.data?.data || msRes.data || [];
                setMilestones(msItems);

                if (progRes?.data?.data?.studentsProgress) {
                    const myProg = progRes.data.data.studentsProgress[0];
                    if (myProg) {
                        setProgressPercentage(myProg.completionPercentage);
                    }
                }

                if (gradeRes?.data?.data) {
                    setGrade(gradeRes.data.data);
                }
            } catch {
                // Ignore secondary errors
            }
        } catch (err) {
            setError(err.response?.data?.message || "Unable to load project data.");
        } finally {
            setLoading(false);
        }
    };

    useEffect(() => {
        loadMyProject();
    }, []);

    if (loading) {
        return (
            <div className="my-project-page">
                <p style={{ color: "#64748b", padding: "40px 0", textAlign: "center" }}>
                    Loading your capstone project details...
                </p>
            </div>
        );
    }

    if (!project) {
        return (
            <div className="my-project-page">
                <div className="my-project-header">
                    <div>
                        <h1>My Project</h1>
                        <p>View and manage your current capstone project.</p>
                    </div>
                </div>

                <div style={{ background: "white", border: "1px solid #e2e8f0", borderRadius: "12px", padding: "40px 20px", textAlign: "center", marginTop: "20px" }}>
                    <div style={{ fontSize: "40px", marginBottom: "12px" }}>📂</div>
                    <h3 style={{ color: "#1e293b", margin: "0 0 8px 0" }}>No Approved Project Registration</h3>
                    <p style={{ color: "#64748b", fontSize: "14px", margin: "0 0 20px 0", maxWidth: "450px", marginLeft: "auto", marginRight: "auto" }}>
                        You do not have an approved capstone project yet. Browse topics and apply to an open topic to get started.
                    </p>
                    <Link
                        to="/student/topics"
                        style={{ background: "#2563eb", color: "white", padding: "10px 20px", borderRadius: "6px", textDecoration: "none", fontWeight: "600", fontSize: "14px" }}
                    >
                        Browse Available Topics
                    </Link>
                </div>
            </div>
        );
    }

=======

import "./my-project.css";

const project = {
    title: "E-commerce Platform",
    code: "CPMS-2026-002",
    domain: "Web Development",
    department: "Computer Science",
    lecturer: "Dr. Tran Van C",
    status: "In Progress",
    progress: 65,
    startDate: "01/11/2026",
    endDate: "30/04/2027"
};

const teamMembers = [
    { id: 1, name: "Nguyen Van A", role: "Team Leader", email: "vana@student.eiu.edu.vn" },
    { id: 2, name: "Tran Thi B", role: "Frontend Developer", email: "thib@student.eiu.edu.vn" },
    { id: 3, name: "Le Van C", role: "Backend Developer", email: "vanc@student.eiu.edu.vn" }
];

const milestones = [
    { id: 1, title: "Project Proposal", date: "15/11/2026", status: "Completed" },
    { id: 2, title: "Requirement Analysis", date: "15/12/2026", status: "Completed" },
    { id: 3, title: "System Design", date: "15/01/2027", status: "In Progress" },
    { id: 4, title: "Implementation", date: "15/03/2027", status: "Upcoming" },
    { id: 5, title: "Final Submission", date: "30/04/2027", status: "Upcoming" }
];

function MyProject() {
>>>>>>> afe8e1ea225358afa79b48ab017aa68fe5c97ce9
    return (
        <div className="my-project-page">
            <div className="my-project-header">
                <div>
                    <h1>My Project</h1>
                    <p>View and manage your current capstone project.</p>
                </div>
                <span className="project-status">{project.status}</span>
            </div>

<<<<<<< HEAD
            {error && (
                <div style={{ padding: "12px 16px", background: "#fee2e2", color: "#b91c1c", borderRadius: "8px", marginBottom: "20px" }}>
                    {error}
                </div>
            )}

            <section className="project-overview">
                <div className="project-overview-top">
                    <div>
                        <span className="project-code">{project.domain}</span>
                        <h2>{project.title}</h2>
                        <p>{project.domain} · {project.major}</p>
                    </div>
                    <div className="project-progress-circle">
                        <strong>{progressPercentage}%</strong>
=======
            <section className="project-overview">
                <div className="project-overview-top">
                    <div>
                        <span className="project-code">{project.code}</span>
                        <h2>{project.title}</h2>
                        <p>{project.domain} · {project.department}</p>
                    </div>
                    <div className="project-progress-circle">
                        <strong>{project.progress}%</strong>
>>>>>>> afe8e1ea225358afa79b48ab017aa68fe5c97ce9
                        <span>Completed</span>
                    </div>
                </div>

                <div className="project-progress-info">
                    <div className="project-progress-label">
<<<<<<< HEAD
                        <span>Milestone Progress</span>
                        <strong>{progressPercentage}%</strong>
                    </div>
                    <div className="project-progress-track">
                        <div style={{ width: `${progressPercentage}%` }}></div>
=======
                        <span>Overall Progress</span>
                        <strong>{project.progress}%</strong>
                    </div>
                    <div className="project-progress-track">
                        <div style={{ width: `${project.progress}%` }}></div>
>>>>>>> afe8e1ea225358afa79b48ab017aa68fe5c97ce9
                    </div>
                </div>

                <div className="project-dates">
                    <div>
<<<<<<< HEAD
                        <span>Registered Date</span>
                        <strong>{project.createdAt ? new Date(project.createdAt).toLocaleDateString() : "N/A"}</strong>
                    </div>
                    <div>
                        <span>Final Grade</span>
                        <strong style={{ color: grade ? "#15803d" : "#64748b" }}>
                            {grade ? `${grade.totalScore.toFixed(2)} / 10` : "Pending Evaluation"}
                        </strong>
=======
                        <span>Start Date</span>
                        <strong>{project.startDate}</strong>
                    </div>
                    <div>
                        <span>Expected Completion</span>
                        <strong>{project.endDate}</strong>
>>>>>>> afe8e1ea225358afa79b48ab017aa68fe5c97ce9
                    </div>
                </div>
            </section>

            <div className="project-details-grid">
                <section className="project-panel">
                    <div className="project-panel-heading">
                        <h2>Project Supervisor</h2>
                    </div>

                    <div className="supervisor-info">
<<<<<<< HEAD
                        <div className="supervisor-avatar">
                            {project.supervisorName?.charAt(0) || "S"}
                        </div>
                        <div>
                            <h3>{project.supervisorName}</h3>
                            <p>Supervisor / Lecturer</p>
=======
                        <div className="supervisor-avatar">TC</div>
                        <div>
                            <h3>{project.lecturer}</h3>
                            <p>Project Supervisor</p>
>>>>>>> afe8e1ea225358afa79b48ab017aa68fe5c97ce9
                        </div>
                    </div>

                    <div className="supervisor-contact">
                        <span>Department</span>
<<<<<<< HEAD
                        <strong>{project.major}</strong>
                    </div>

                    {project.supervisorEmail && (
                        <div className="supervisor-contact">
                            <span>Email</span>
                            <strong>{project.supervisorEmail}</strong>
                        </div>
                    )}
=======
                        <strong>{project.department}</strong>
                    </div>

                    <button className="project-secondary-btn">
                        Contact Supervisor
                    </button>
>>>>>>> afe8e1ea225358afa79b48ab017aa68fe5c97ce9
                </section>

                <section className="project-panel">
                    <div className="project-panel-heading">
<<<<<<< HEAD
                        <h2>Project Milestones ({milestones.length})</h2>
                    </div>

                    {milestones.length === 0 ? (
                        <p style={{ color: "#64748b", margin: 0 }}>No milestones created yet.</p>
                    ) : (
                        <div style={{ display: "flex", flexDirection: "column", gap: "12px" }}>
                            {milestones.map((m) => (
                                <div key={m.id} style={{ display: "flex", justifyContent: "space-between", alignItems: "center", borderBottom: "1px solid #f1f5f9", paddingBottom: "10px" }}>
                                    <div>
                                        <strong style={{ fontSize: "14px", color: "#1e293b" }}>#{m.orderIndex} {m.title}</strong>
                                        <div style={{ fontSize: "12px", color: "#64748b" }}>
                                            Deadline: {new Date(m.deadline).toLocaleDateString()}
                                        </div>
                                    </div>
                                    <span style={{ fontSize: "12px", padding: "2px 8px", borderRadius: "4px", background: "#f1f5f9", color: "#475569" }}>
                                        {new Date(m.deadline) < new Date() ? "Deadline Passed" : "Upcoming"}
                                    </span>
                                </div>
                            ))}
                        </div>
                    )}

                    <div style={{ marginTop: "20px" }}>
                        <Link
                            to="/student/submissions"
                            style={{ display: "inline-block", background: "#2563eb", color: "white", padding: "8px 16px", borderRadius: "6px", textDecoration: "none", fontSize: "13px", fontWeight: "600" }}
                        >
                            Go to Submissions →
                        </Link>
                    </div>
                </section>
            </div>
        </div>
    );
}
=======
                        <h2>Project Team</h2>
                        <span>{teamMembers.length} Members</span>
                    </div>

                    <div className="team-member-list">
                        {teamMembers.map((member) => (
                            <div className="team-member" key={member.id}>
                                <div className="team-avatar">
                                    {member.name.split(" ").map(word => word[0]).slice(-2).join("")}
                                </div>
                                <div className="team-member-info">
                                    <h3>{member.name}</h3>
                                    <p>{member.role}</p>
                                </div>
                            </div>
                        ))}
                    </div>
                </section>
            </div>

            <section className="project-panel project-milestones">
                <div className="project-panel-heading">
                    <div>
                        <h2>Project Milestones</h2>
                        <p>Track the important stages of your project.</p>
                    </div>
                    <span>{milestones.filter(item => item.status === "Completed").length}/{milestones.length} Completed</span>
                </div>

                <div className="milestone-list">
                    {milestones.map((milestone) => (
                        <div className="milestone-item" key={milestone.id}>
                            <div className={`milestone-dot ${milestone.status.toLowerCase().replace(" ", "-")}`}></div>
                            <div className="milestone-info">
                                <h3>{milestone.title}</h3>
                                <p>{milestone.date}</p>
                            </div>
                            <span className={`milestone-status ${milestone.status.toLowerCase().replace(" ", "-")}`}>
                                {milestone.status}
                            </span>
                        </div>
                    ))}
                </div>
            </section>
        </div>
    );
}

export default MyProject;
>>>>>>> afe8e1ea225358afa79b48ab017aa68fe5c97ce9
