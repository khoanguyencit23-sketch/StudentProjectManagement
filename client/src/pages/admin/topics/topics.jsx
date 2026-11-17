
import { useMemo, useState } from "react";
import "./topics.css";

const initialTopics = [
    {
        id: "TOP001",
        title: "AI-based Student Recommendation System",
        department: "Computer Science",
        domain: "Artificial Intelligence",
        lecturer: "Dr. Nguyen Van B",
        teamSize: "2–3 Students",
        deadline: "2026-12-15",
        status: "Open",
    },
    {
        id: "TOP002",
        title: "E-commerce Platform",
        department: "Computer Science",
        domain: "Web Development",
        lecturer: "Dr. Tran Van C",
        teamSize: "3–4 Students",
        deadline: "2026-12-20",
        status: "Open",
    },
    {
        id: "TOP003",
        title: "Smart Home IoT System",
        department: "Electrical Engineering",
        domain: "Internet of Things",
        lecturer: "Dr. Pham Van K",
        teamSize: "2–3 Students",
        deadline: "2027-01-10",
        status: "Closed",
    },
    {
        id: "TOP004",
        title: "Cloud-based Learning Management System",
        department: "Computer Science",
        domain: "Cloud Computing",
        lecturer: "Dr. Le Thi N",
        teamSize: "3–4 Students",
        deadline: "2027-01-15",
        status: "Pending",
    },
    {
        id: "TOP005",
        title: "University Event Management System",
        department: "Business Administration",
        domain: "Web Development",
        lecturer: "Dr. Nguyen Van B",
        teamSize: "2–4 Students",
        deadline: "2027-01-20",
        status: "Open",
    },
];

const emptyForm = {
    title: "",
    department: "Computer Science",
    domain: "Web Development",
    lecturer: "",
    teamSize: "2–3 Students",
    deadline: "",
    status: "Open",
};

function AdminTopics() {
    const [topics, setTopics] = useState(initialTopics);
    const [search, setSearch] = useState("");
    const [statusFilter, setStatusFilter] = useState("All");
    const [departmentFilter, setDepartmentFilter] = useState("All");

    const [showModal, setShowModal] = useState(false);
    const [editingTopic, setEditingTopic] = useState(null);
    const [formData, setFormData] = useState(emptyForm);
    const [formError, setFormError] = useState("");

    const filteredTopics = useMemo(() => {
        const keyword = search.toLowerCase();

        return topics.filter((topic) => {
            const matchesSearch =
                topic.title.toLowerCase().includes(keyword) ||
                topic.lecturer.toLowerCase().includes(keyword) ||
                topic.department.toLowerCase().includes(keyword) ||
                topic.domain.toLowerCase().includes(keyword) ||
                topic.id.toLowerCase().includes(keyword);

            const matchesStatus =
                statusFilter === "All" || topic.status === statusFilter;

            const matchesDepartment =
                departmentFilter === "All" ||
                topic.department === departmentFilter;

            return matchesSearch && matchesStatus && matchesDepartment;
        });
    }, [topics, search, statusFilter, departmentFilter]);

    const totalOpen = topics.filter(
        (topic) => topic.status === "Open"
    ).length;

    const totalClosed = topics.filter(
        (topic) => topic.status === "Closed"
    ).length;

    const totalPending = topics.filter(
        (topic) => topic.status === "Pending"
    ).length;

    const openAddModal = () => {
        setEditingTopic(null);
        setFormData(emptyForm);
        setFormError("");
        setShowModal(true);
    };

    const openEditModal = (topic) => {
        setEditingTopic(topic);
        setFormData({
            title: topic.title,
            department: topic.department,
            domain: topic.domain,
            lecturer: topic.lecturer,
            teamSize: topic.teamSize,
            deadline: topic.deadline,
            status: topic.status,
        });
        setFormError("");
        setShowModal(true);
    };

    const closeModal = () => {
        setShowModal(false);
        setEditingTopic(null);
        setFormData(emptyForm);
        setFormError("");
    };

    const handleInputChange = (event) => {
        const { name, value } = event.target;

        setFormData((previous) => ({
            ...previous,
            [name]: value,
        }));
    };

    const handleSubmit = (event) => {
        event.preventDefault();

        if (
            !formData.title.trim() ||
            !formData.lecturer.trim() ||
            !formData.deadline
        ) {
            setFormError(
                "Please fill in the topic title, lecturer and deadline."
            );
            return;
        }

        if (editingTopic) {
            setTopics((previous) =>
                previous.map((topic) =>
                    topic.id === editingTopic.id
                        ? {
                              ...topic,
                              ...formData,
                              title: formData.title.trim(),
                              lecturer: formData.lecturer.trim(),
                          }
                        : topic
                )
            );
        } else {
            const nextNumber =
                topics.reduce((max, topic) => {
                    const number = Number(topic.id.replace("TOP", ""));
                    return Math.max(max, number);
                }, 0) + 1;

            const newTopic = {
                id: `TOP${String(nextNumber).padStart(3, "0")}`,
                ...formData,
                title: formData.title.trim(),
                lecturer: formData.lecturer.trim(),
            };

            setTopics((previous) => [newTopic, ...previous]);
        }

        closeModal();
    };

    const toggleTopicStatus = (topicId) => {
        setTopics((previous) =>
            previous.map((topic) => {
                if (topic.id !== topicId) return topic;

                return {
                    ...topic,
                    status: topic.status === "Open" ? "Closed" : "Open",
                };
            })
        );
    };

    const deleteTopic = (topicId) => {
        const confirmed = window.confirm(
            "Are you sure you want to delete this topic?"
        );

        if (!confirmed) return;

        setTopics((previous) =>
            previous.filter((topic) => topic.id !== topicId)
        );
    };

    return (
        <div className="admin-topics">
            <div className="at-page-header">
                <div>
                    <h1>Topic Management</h1>
                    <p>
                        Manage capstone topics created by lecturers across
                        departments.
                    </p>
                </div>

                <button className="at-add-button" onClick={openAddModal}>
                    + Add New Topic
                </button>
            </div>

            <div className="at-stat-grid">
                <div className="at-stat-card">
                    <div className="at-stat-icon blue">▤</div>
                    <div>
                        <p>Total Topics</p>
                        <h2>{topics.length}</h2>
                    </div>
                </div>

                <div className="at-stat-card">
                    <div className="at-stat-icon green">✓</div>
                    <div>
                        <p>Open Topics</p>
                        <h2>{totalOpen}</h2>
                    </div>
                </div>

                <div className="at-stat-card">
                    <div className="at-stat-icon orange">◷</div>
                    <div>
                        <p>Pending Topics</p>
                        <h2>{totalPending}</h2>
                    </div>
                </div>

                <div className="at-stat-card">
                    <div className="at-stat-icon gray">⊘</div>
                    <div>
                        <p>Closed Topics</p>
                        <h2>{totalClosed}</h2>
                    </div>
                </div>
            </div>

            <div className="at-table-card">
                <div className="at-toolbar">
                    <div className="at-search">
                        <span>⌕</span>
                        <input
                            type="text"
                            placeholder="Search topic, lecturer or department..."
                            value={search}
                            onChange={(event) => setSearch(event.target.value)}
                        />
                    </div>

                    <div className="at-filters">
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
                            <option value="Open">Open</option>
                            <option value="Pending">Pending</option>
                            <option value="Closed">Closed</option>
                        </select>
                    </div>
                </div>

                <div className="at-table-heading">
                    <div>
                        <h2>All Topics</h2>
                        <p>{filteredTopics.length} topics found</p>
                    </div>
                </div>

                <div className="at-table-wrapper">
                    <table className="at-table">
                        <thead>
                            <tr>
                                <th>Topic</th>
                                <th>Lecturer</th>
                                <th>Department</th>
                                <th>Team Size</th>
                                <th>Deadline</th>
                                <th>Status</th>
                                <th>Actions</th>
                            </tr>
                        </thead>

                        <tbody>
                            {filteredTopics.map((topic) => (
                                <tr key={topic.id}>
                                    <td>
                                        <div className="at-topic-cell">
                                            <strong>{topic.title}</strong>
                                            <span>
                                                {topic.id} · {topic.domain}
                                            </span>
                                        </div>
                                    </td>

                                    <td>{topic.lecturer}</td>

                                    <td>{topic.department}</td>

                                    <td>{topic.teamSize}</td>

                                    <td>
                                        {new Date(
                                            `${topic.deadline}T00:00:00`
                                        ).toLocaleDateString("en-GB")}
                                    </td>

                                    <td>
                                        <span
                                            className={`at-status ${topic.status.toLowerCase()}`}
                                        >
                                            <i />
                                            {topic.status}
                                        </span>
                                    </td>

                                    <td>
                                        <div className="at-actions">
                                            <button
                                                className="edit"
                                                title="Edit topic"
                                                onClick={() =>
                                                    openEditModal(topic)
                                                }
                                            >
                                                ✎
                                            </button>

                                            <button
                                                className="toggle"
                                                title={
                                                    topic.status === "Open"
                                                        ? "Close topic"
                                                        : "Open topic"
                                                }
                                                onClick={() =>
                                                    toggleTopicStatus(topic.id)
                                                }
                                            >
                                                {topic.status === "Open"
                                                    ? "⊘"
                                                    : "✓"}
                                            </button>

                                            <button
                                                className="delete"
                                                title="Delete topic"
                                                onClick={() =>
                                                    deleteTopic(topic.id)
                                                }
                                            >
                                                ×
                                            </button>
                                        </div>
                                    </td>
                                </tr>
                            ))}

                            {filteredTopics.length === 0 && (
                                <tr>
                                    <td colSpan="7" className="at-empty">
                                        No topics found.
                                    </td>
                                </tr>
                            )}
                        </tbody>
                    </table>
                </div>
            </div>

            {showModal && (
                <div
                    className="at-modal-overlay"
                    onMouseDown={closeModal}
                >
                    <div
                        className="at-modal"
                        onMouseDown={(event) => event.stopPropagation()}
                    >
                        <div className="at-modal-header">
                            <div>
                                <h2>
                                    {editingTopic
                                        ? "Edit Topic"
                                        : "Add New Topic"}
                                </h2>
                                <p>
                                    Enter the topic information below.
                                </p>
                            </div>

                            <button
                                type="button"
                                className="at-close-button"
                                onClick={closeModal}
                            >
                                ×
                            </button>
                        </div>

                        <form onSubmit={handleSubmit}>
                            <div className="at-form-group">
                                <label>Topic Title *</label>
                                <input
                                    type="text"
                                    name="title"
                                    value={formData.title}
                                    onChange={handleInputChange}
                                    placeholder="Enter topic title"
                                />
                            </div>

                            <div className="at-form-row">
                                <div className="at-form-group">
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

                                <div className="at-form-group">
                                    <label>Domain</label>
                                    <select
                                        name="domain"
                                        value={formData.domain}
                                        onChange={handleInputChange}
                                    >
                                        <option value="Web Development">
                                            Web Development
                                        </option>
                                        <option value="Artificial Intelligence">
                                            Artificial Intelligence
                                        </option>
                                        <option value="Internet of Things">
                                            Internet of Things
                                        </option>
                                        <option value="Cloud Computing">
                                            Cloud Computing
                                        </option>
                                        <option value="Data Science">
                                            Data Science
                                        </option>
                                    </select>
                                </div>
                            </div>

                            <div className="at-form-group">
                                <label>Lecturer *</label>
                                <input
                                    type="text"
                                    name="lecturer"
                                    value={formData.lecturer}
                                    onChange={handleInputChange}
                                    placeholder="Enter lecturer name"
                                />
                            </div>

                            <div className="at-form-row">
                                <div className="at-form-group">
                                    <label>Team Size</label>
                                    <select
                                        name="teamSize"
                                        value={formData.teamSize}
                                        onChange={handleInputChange}
                                    >
                                        <option value="2–3 Students">
                                            2–3 Students
                                        </option>
                                        <option value="3–4 Students">
                                            3–4 Students
                                        </option>
                                        <option value="4–5 Students">
                                            4–5 Students
                                        </option>
                                    </select>
                                </div>

                                <div className="at-form-group">
                                    <label>Deadline *</label>
                                    <input
                                        type="date"
                                        name="deadline"
                                        value={formData.deadline}
                                        onChange={handleInputChange}
                                    />
                                </div>
                            </div>

                            <div className="at-form-group">
                                <label>Status</label>
                                <select
                                    name="status"
                                    value={formData.status}
                                    onChange={handleInputChange}
                                >
                                    <option value="Open">Open</option>
                                    <option value="Pending">Pending</option>
                                    <option value="Closed">Closed</option>
                                </select>
                            </div>

                            {formError && (
                                <p className="at-form-error">{formError}</p>
                            )}

                            <div className="at-modal-actions">
                                <button
                                    type="button"
                                    className="at-cancel-button"
                                    onClick={closeModal}
                                >
                                    Cancel
                                </button>

                                <button
                                    type="submit"
                                    className="at-save-button"
                                >
                                    {editingTopic
                                        ? "Save Changes"
                                        : "Create Topic"}
                                </button>
                            </div>
                        </form>
                    </div>
                </div>
            )}
        </div>
    );
}

export default AdminTopics;
