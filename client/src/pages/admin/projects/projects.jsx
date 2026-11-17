
import { useMemo, useState } from "react";
import "./projects.css";

const initialProjects = [
    {
        id: "CPMS-2026-001",
        name: "AI-based Student Recommendation System",
        team: "AI Innovators",
        leader: "Nguyen Van A",
        members: ["Nguyen Van A", "Le Thi B", "Tran Van C"],
        lecturer: "Dr. Nguyen Van B",
        department: "Computer Science",
        progress: 75,
        status: "In Progress",
        deadline: "2026-12-20",
        description:
            "An AI-powered system that recommends suitable learning paths and academic resources for students.",
    },
    {
        id: "CPMS-2026-002",
        name: "E-commerce Platform",
        team: "Web Masters",
        leader: "Pham Thi D",
        members: ["Pham Thi D", "Hoang Van E", "Do Thi F"],
        lecturer: "Dr. Tran Van C",
        department: "Computer Science",
        progress: 55,
        status: "In Progress",
        deadline: "2026-12-25",
        description:
            "A modern online shopping platform with product management, shopping cart and order processing.",
    },
    {
        id: "CPMS-2026-003",
        name: "Smart Home IoT System",
        team: "Smart Living",
        leader: "Hoang Van G",
        members: ["Hoang Van G", "Nguyen Van H"],
        lecturer: "Dr. Pham Van K",
        department: "Electrical Engineering",
        progress: 100,
        status: "Completed",
        deadline: "2026-12-18",
        description:
            "An IoT solution for controlling and monitoring smart home devices.",
    },
    {
        id: "CPMS-2026-004",
        name: "Cloud-based Learning Management System",
        team: "Cloud Builders",
        leader: "Tran Van I",
        members: ["Tran Van I", "Le Van J", "Pham Thi K"],
        lecturer: "Dr. Le Thi N",
        department: "Computer Science",
        progress: 30,
        status: "At Risk",
        deadline: "2027-01-15",
        description:
            "A cloud-based platform for managing courses, learning materials and student activities.",
    },
    {
        id: "CPMS-2026-005",
        name: "University Event Management System",
        team: "Campus Connect",
        leader: "Nguyen Thi L",
        members: ["Nguyen Thi L", "Tran Van M", "Do Van N"],
        lecturer: "Dr. Nguyen Van B",
        department: "Business Administration",
        progress: 10,
        status: "Pending",
        deadline: "2027-01-20",
        description:
            "A system for organizing university events and managing student registrations.",
    },
];

function AdminProjects() {
    const [projects, setProjects] = useState(initialProjects);
    const [search, setSearch] = useState("");
    const [statusFilter, setStatusFilter] = useState("All");
    const [departmentFilter, setDepartmentFilter] = useState("All");

    const [selectedProject, setSelectedProject] = useState(null);
    const [editingProject, setEditingProject] = useState(null);
    const [formData, setFormData] = useState(null);
    const [formError, setFormError] = useState("");

    const filteredProjects = useMemo(() => {
        const keyword = search.toLowerCase();

        return projects.filter((project) => {
            const matchesSearch =
                project.name.toLowerCase().includes(keyword) ||
                project.id.toLowerCase().includes(keyword) ||
                project.team.toLowerCase().includes(keyword) ||
                project.leader.toLowerCase().includes(keyword) ||
                project.lecturer.toLowerCase().includes(keyword);

            const matchesStatus =
                statusFilter === "All" || project.status === statusFilter;

            const matchesDepartment =
                departmentFilter === "All" ||
                project.department === departmentFilter;

            return matchesSearch && matchesStatus && matchesDepartment;
        });
    }, [projects, search, statusFilter, departmentFilter]);

    const totalInProgress = projects.filter(
        (project) => project.status === "In Progress"
    ).length;

    const totalCompleted = projects.filter(
        (project) => project.status === "Completed"
    ).length;

    const totalAtRisk = projects.filter(
        (project) => project.status === "At Risk"
    ).length;

    const openEditModal = (project) => {
        setEditingProject(project);
        setFormData({
            name: project.name,
            team: project.team,
            leader: project.leader,
            lecturer: project.lecturer,
            department: project.department,
            progress: project.progress,
            status: project.status,
            deadline: project.deadline,
            description: project.description,
        });
        setFormError("");
    };

    const closeEditModal = () => {
        setEditingProject(null);
        setFormData(null);
        setFormError("");
    };

    const handleInputChange = (event) => {
        const { name, value } = event.target;

        setFormData((previous) => ({
            ...previous,
            [name]: name === "progress" ? Number(value) : value,
        }));
    };

    const handleUpdateProject = (event) => {
        event.preventDefault();

        if (
            !formData.name.trim() ||
            !formData.team.trim() ||
            !formData.leader.trim() ||
            !formData.lecturer.trim() ||
            !formData.deadline
        ) {
            setFormError("Please fill in all required fields.");
            return;
        }

        setProjects((previous) =>
            previous.map((project) =>
                project.id === editingProject.id
                    ? {
                          ...project,
                          ...formData,
                          name: formData.name.trim(),
                          team: formData.team.trim(),
                          leader: formData.leader.trim(),
                          lecturer: formData.lecturer.trim(),
                      }
                    : project
            )
        );

        if (selectedProject?.id === editingProject.id) {
            setSelectedProject((previous) => ({
                ...previous,
                ...formData,
            }));
        }

        closeEditModal();
    };

    const updateProjectStatus = (projectId, newStatus) => {
        setProjects((previous) =>
            previous.map((project) =>
                project.id === projectId
                    ? { ...project, status: newStatus }
                    : project
            )
        );

        setSelectedProject((previous) =>
            previous?.id === projectId
                ? { ...previous, status: newStatus }
                : previous
        );
    };

    const deleteProject = (projectId) => {
        const confirmed = window.confirm(
            "Are you sure you want to delete this project?"
        );

        if (!confirmed) return;

        setProjects((previous) =>
            previous.filter((project) => project.id !== projectId)
        );

        if (selectedProject?.id === projectId) {
            setSelectedProject(null);
        }
    };

    const openProjectDetails = (project) => {
        setSelectedProject(project);
    };

    return (
        <div className="admin-projects">
            <div className="ap-page-header">
                <div>
                    <h1>Project Management</h1>
                    <p>
                        Monitor and manage all capstone projects across the
                        university.
                    </p>
                </div>
            </div>

            <div className="ap-stat-grid">
                <div className="ap-stat-card">
                    <div className="ap-stat-icon blue">▣</div>
                    <div>
                        <p>Total Projects</p>
                        <h2>{projects.length}</h2>
                    </div>
                </div>

                <div className="ap-stat-card">
                    <div className="ap-stat-icon blue-light">◷</div>
                    <div>
                        <p>In Progress</p>
                        <h2>{totalInProgress}</h2>
                    </div>
                </div>

                <div className="ap-stat-card">
                    <div className="ap-stat-icon green">✓</div>
                    <div>
                        <p>Completed</p>
                        <h2>{totalCompleted}</h2>
                    </div>
                </div>

                <div className="ap-stat-card">
                    <div className="ap-stat-icon red">!</div>
                    <div>
                        <p>At Risk</p>
                        <h2>{totalAtRisk}</h2>
                    </div>
                </div>
            </div>

            <div className="ap-table-card">
                <div className="ap-toolbar">
                    <div className="ap-search">
                        <span>⌕</span>
                        <input
                            type="text"
                            placeholder="Search project, team, leader or lecturer..."
                            value={search}
                            onChange={(event) => setSearch(event.target.value)}
                        />
                    </div>

                    <div className="ap-filters">
                        <select
                            value={departmentFilter}
                            onChange={(event) =>
                                setDepartmentFilter(event.target.value)
                            }
                        >
                            <option value="All">All Departments</option>
                            <option value="Computer Science">
                                Computer Science
                            </option>
                            <option value="Electrical Engineering">
                                Electrical Engineering
                            </option>
                            <option value="Business Administration">
                                Business Administration
                            </option>
                        </select>

                        <select
                            value={statusFilter}
                            onChange={(event) =>
                                setStatusFilter(event.target.value)
                            }
                        >
                            <option value="All">All Status</option>
                            <option value="Pending">Pending</option>
                            <option value="In Progress">In Progress</option>
                            <option value="Completed">Completed</option>
                            <option value="At Risk">At Risk</option>
                        </select>
                    </div>
                </div>

                <div className="ap-table-heading">
                    <div>
                        <h2>All Projects</h2>
                        <p>{filteredProjects.length} projects found</p>
                    </div>
                </div>

                <div className="ap-table-wrapper">
                    <table className="ap-table">
                        <thead>
                            <tr>
                                <th>Project</th>
                                <th>Team / Leader</th>
                                <th>Supervisor</th>
                                <th>Department</th>
                                <th>Progress</th>
                                <th>Deadline</th>
                                <th>Status</th>
                                <th>Actions</th>
                            </tr>
                        </thead>

                        <tbody>
                            {filteredProjects.map((project) => (
                                <tr key={project.id}>
                                    <td>
                                        <div className="ap-project-cell">
                                            <strong>{project.name}</strong>
                                            <span>{project.id}</span>
                                        </div>
                                    </td>

                                    <td>
                                        <div className="ap-team-cell">
                                            <strong>{project.team}</strong>
                                            <span>{project.leader}</span>
                                        </div>
                                    </td>

                                    <td>{project.lecturer}</td>

                                    <td>{project.department}</td>

                                    <td>
                                        <div className="ap-progress-cell">
                                            <strong>{project.progress}%</strong>
                                            <div className="ap-progress-track">
                                                <div
                                                    style={{
                                                        width: `${project.progress}%`,
                                                    }}
                                                />
                                            </div>
                                        </div>
                                    </td>

                                    <td>
                                        {new Date(
                                            `${project.deadline}T00:00:00`
                                        ).toLocaleDateString("en-GB")}
                                    </td>

                                    <td>
                                        <span
                                            className={`ap-status ${project.status
                                                .toLowerCase()
                                                .replaceAll(" ", "-")}`}
                                        >
                                            {project.status}
                                        </span>
                                    </td>

                                    <td>
                                        <div className="ap-actions">
                                            <button
                                                className="view"
                                                title="View details"
                                                onClick={() =>
                                                    openProjectDetails(project)
                                                }
                                            >
                                                ◉
                                            </button>

                                            <button
                                                className="edit"
                                                title="Edit project"
                                                onClick={() =>
                                                    openEditModal(project)
                                                }
                                            >
                                                ✎
                                            </button>

                                            <button
                                                className="delete"
                                                title="Delete project"
                                                onClick={() =>
                                                    deleteProject(project.id)
                                                }
                                            >
                                                ×
                                            </button>
                                        </div>
                                    </td>
                                </tr>
                            ))}

                            {filteredProjects.length === 0 && (
                                <tr>
                                    <td colSpan="8" className="ap-empty">
                                        No projects found.
                                    </td>
                                </tr>
                            )}
                        </tbody>
                    </table>
                </div>
            </div>

            {selectedProject && (
                <div
                    className="ap-modal-overlay"
                    onMouseDown={() => setSelectedProject(null)}
                >
                    <div
                        className="ap-modal ap-details-modal"
                        onMouseDown={(event) => event.stopPropagation()}
                    >
                        <div className="ap-modal-header">
                            <div>
                                <span className="ap-modal-eyebrow">
                                    PROJECT DETAILS
                                </span>
                                <h2>{selectedProject.name}</h2>
                                <p>{selectedProject.id}</p>
                            </div>

                            <button
                                className="ap-close-button"
                                onClick={() => setSelectedProject(null)}
                            >
                                ×
                            </button>
                        </div>

                        <div className="ap-details-content">
                            <div className="ap-detail-block">
                                <span>Project Description</span>
                                <p>{selectedProject.description}</p>
                            </div>

                            <div className="ap-detail-grid">
                                <div className="ap-detail-block">
                                    <span>Team Name</span>
                                    <strong>{selectedProject.team}</strong>
                                </div>

                                <div className="ap-detail-block">
                                    <span>Team Leader</span>
                                    <strong>{selectedProject.leader}</strong>
                                </div>

                                <div className="ap-detail-block">
                                    <span>Supervisor</span>
                                    <strong>{selectedProject.lecturer}</strong>
                                </div>

                                <div className="ap-detail-block">
                                    <span>Department</span>
                                    <strong>{selectedProject.department}</strong>
                                </div>

                                <div className="ap-detail-block">
                                    <span>Deadline</span>
                                    <strong>
                                        {new Date(
                                            `${selectedProject.deadline}T00:00:00`
                                        ).toLocaleDateString("en-GB")}
                                    </strong>
                                </div>

                                <div className="ap-detail-block">
                                    <span>Team Members</span>
                                    <strong>
                                        {selectedProject.members.length} Students
                                    </strong>
                                </div>
                            </div>

                            <div className="ap-detail-block">
                                <span>Team Members List</span>
                                <div className="ap-member-list">
                                    {selectedProject.members.map(
                                        (member, index) => (
                                            <div key={member}>
                                                <span className="ap-member-avatar">
                                                    {member
                                                        .split(" ")
                                                        .map((part) => part[0])
                                                        .slice(-2)
                                                        .join("")
                                                        .toUpperCase()}
                                                </span>
                                                <strong>{member}</strong>
                                                {member ===
                                                    selectedProject.leader && (
                                                    <small>Team Leader</small>
                                                )}
                                            </div>
                                        )
                                    )}
                                </div>
                            </div>

                            <div className="ap-detail-block">
                                <div className="ap-detail-progress-heading">
                                    <span>Project Progress</span>
                                    <strong>{selectedProject.progress}%</strong>
                                </div>

                                <div className="ap-progress-track large">
                                    <div
                                        style={{
                                            width: `${selectedProject.progress}%`,
                                        }}
                                    />
                                </div>
                            </div>

                            <div className="ap-detail-block">
                                <label>Update Project Status</label>
                                <select
                                    value={selectedProject.status}
                                    onChange={(event) =>
                                        updateProjectStatus(
                                            selectedProject.id,
                                            event.target.value
                                        )
                                    }
                                >
                                    <option value="Pending">Pending</option>
                                    <option value="In Progress">
                                        In Progress
                                    </option>
                                    <option value="Completed">Completed</option>
                                    <option value="At Risk">At Risk</option>
                                </select>
                            </div>
                        </div>

                        <div className="ap-modal-actions">
                            <button
                                className="ap-cancel-button"
                                onClick={() => setSelectedProject(null)}
                            >
                                Close
                            </button>

                            <button
                                className="ap-save-button"
                                onClick={() => {
                                    openEditModal(selectedProject);
                                    setSelectedProject(null);
                                }}
                            >
                                Edit Project
                            </button>
                        </div>
                    </div>
                </div>
            )}

            {editingProject && formData && (
                <div
                    className="ap-modal-overlay"
                    onMouseDown={closeEditModal}
                >
                    <div
                        className="ap-modal"
                        onMouseDown={(event) => event.stopPropagation()}
                    >
                        <div className="ap-modal-header">
                            <div>
                                <h2>Edit Project</h2>
                                <p>Update project information.</p>
                            </div>

                            <button
                                className="ap-close-button"
                                onClick={closeEditModal}
                            >
                                ×
                            </button>
                        </div>

                        <form onSubmit={handleUpdateProject}>
                            <div className="ap-form-group">
                                <label>Project Name *</label>
                                <input
                                    name="name"
                                    value={formData.name}
                                    onChange={handleInputChange}
                                />
                            </div>

                            <div className="ap-form-row">
                                <div className="ap-form-group">
                                    <label>Team Name *</label>
                                    <input
                                        name="team"
                                        value={formData.team}
                                        onChange={handleInputChange}
                                    />
                                </div>

                                <div className="ap-form-group">
                                    <label>Team Leader *</label>
                                    <input
                                        name="leader"
                                        value={formData.leader}
                                        onChange={handleInputChange}
                                    />
                                </div>
                            </div>

                            <div className="ap-form-group">
                                <label>Supervisor *</label>
                                <input
                                    name="lecturer"
                                    value={formData.lecturer}
                                    onChange={handleInputChange}
                                />
                            </div>

                            <div className="ap-form-group">
                                <label>Department</label>
                                <select
                                    name="department"
                                    value={formData.department}
                                    onChange={handleInputChange}
                                >
                                    <option value="Computer Science">
                                        Computer Science
                                    </option>
                                    <option value="Electrical Engineering">
                                        Electrical Engineering
                                    </option>
                                    <option value="Business Administration">
                                        Business Administration
                                    </option>
                                </select>
                            </div>

                            <div className="ap-form-row">
                                <div className="ap-form-group">
                                    <label>Progress (%)</label>
                                    <input
                                        type="number"
                                        name="progress"
                                        min="0"
                                        max="100"
                                        value={formData.progress}
                                        onChange={handleInputChange}
                                    />
                                </div>

                                <div className="ap-form-group">
                                    <label>Deadline</label>
                                    <input
                                        type="date"
                                        name="deadline"
                                        value={formData.deadline}
                                        onChange={handleInputChange}
                                    />
                                </div>
                            </div>

                            <div className="ap-form-group">
                                <label>Status</label>
                                <select
                                    name="status"
                                    value={formData.status}
                                    onChange={handleInputChange}
                                >
                                    <option value="Pending">Pending</option>
                                    <option value="In Progress">
                                        In Progress
                                    </option>
                                    <option value="Completed">Completed</option>
                                    <option value="At Risk">At Risk</option>
                                </select>
                            </div>

                            <div className="ap-form-group">
                                <label>Description</label>
                                <textarea
                                    name="description"
                                    rows="3"
                                    value={formData.description}
                                    onChange={handleInputChange}
                                />
                            </div>

                            {formError && (
                                <p className="ap-form-error">{formError}</p>
                            )}

                            <div className="ap-modal-actions">
                                <button
                                    type="button"
                                    className="ap-cancel-button"
                                    onClick={closeEditModal}
                                >
                                    Cancel
                                </button>

                                <button
                                    type="submit"
                                    className="ap-save-button"
                                >
                                    Save Changes
                                </button>
                            </div>
                        </form>
                    </div>
                </div>
            )}
        </div>
    );
}

export default AdminProjects;
