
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
    return (
        <div className="my-project-page">
            <div className="my-project-header">
                <div>
                    <h1>My Project</h1>
                    <p>View and manage your current capstone project.</p>
                </div>
                <span className="project-status">{project.status}</span>
            </div>

            <section className="project-overview">
                <div className="project-overview-top">
                    <div>
                        <span className="project-code">{project.code}</span>
                        <h2>{project.title}</h2>
                        <p>{project.domain} · {project.department}</p>
                    </div>
                    <div className="project-progress-circle">
                        <strong>{project.progress}%</strong>
                        <span>Completed</span>
                    </div>
                </div>

                <div className="project-progress-info">
                    <div className="project-progress-label">
                        <span>Overall Progress</span>
                        <strong>{project.progress}%</strong>
                    </div>
                    <div className="project-progress-track">
                        <div style={{ width: `${project.progress}%` }}></div>
                    </div>
                </div>

                <div className="project-dates">
                    <div>
                        <span>Start Date</span>
                        <strong>{project.startDate}</strong>
                    </div>
                    <div>
                        <span>Expected Completion</span>
                        <strong>{project.endDate}</strong>
                    </div>
                </div>
            </section>

            <div className="project-details-grid">
                <section className="project-panel">
                    <div className="project-panel-heading">
                        <h2>Project Supervisor</h2>
                    </div>

                    <div className="supervisor-info">
                        <div className="supervisor-avatar">TC</div>
                        <div>
                            <h3>{project.lecturer}</h3>
                            <p>Project Supervisor</p>
                        </div>
                    </div>

                    <div className="supervisor-contact">
                        <span>Department</span>
                        <strong>{project.department}</strong>
                    </div>

                    <button className="project-secondary-btn">
                        Contact Supervisor
                    </button>
                </section>

                <section className="project-panel">
                    <div className="project-panel-heading">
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
