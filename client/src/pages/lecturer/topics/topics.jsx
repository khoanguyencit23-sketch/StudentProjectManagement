
import { useState } from "react";
import "./topics.css";

const initialTopics = [
    {
        id: 1,
        title: "AI-based Student Recommendation System",
        department: "Computer Science",
        domain: "Artificial Intelligence",
        teamSize: "2-3 Students",
        deadline: "2026-12-15",
        status: "Open",
        description: "Develop an AI system to recommend suitable learning paths for students."
    },
    {
        id: 2,
        title: "E-commerce Platform",
        department: "Computer Science",
        domain: "Web Development",
        teamSize: "3-4 Students",
        deadline: "2026-12-20",
        status: "Open",
        description: "Build a modern e-commerce platform with product and order management."
    },
    {
        id: 3,
        title: "Smart Home IoT System",
        department: "Electrical Engineering",
        domain: "Internet of Things",
        teamSize: "2-3 Students",
        deadline: "2027-01-10",
        status: "Closed",
        description: "Design an IoT-based system for monitoring and controlling home devices."
    },
    {
        id: 4,
        title: "Cloud-based Learning Management System",
        department: "Computer Science",
        domain: "Cloud Computing",
        teamSize: "3-4 Students",
        deadline: "2027-01-15",
        status: "Open",
        description: "Create a cloud-based platform for managing courses and learning activities."
    }
];

const emptyForm = {
    title: "",
    department: "Computer Science",
    domain: "",
    teamSize: "2-3 Students",
    deadline: "",
    status: "Open",
    description: ""
};

function Topics() {
    const [topics, setTopics] = useState(initialTopics);
    const [searchTerm, setSearchTerm] = useState("");
    const [statusFilter, setStatusFilter] = useState("All");
    const [showForm, setShowForm] = useState(false);
    const [editingId, setEditingId] = useState(null);
    const [formData, setFormData] = useState(emptyForm);

    const filteredTopics = topics.filter((topic) => {
        const matchesSearch =
            topic.title.toLowerCase().includes(searchTerm.toLowerCase()) ||
            topic.domain.toLowerCase().includes(searchTerm.toLowerCase());

        const matchesStatus =
            statusFilter === "All" || topic.status === statusFilter;

        return matchesSearch && matchesStatus;
    });

    const openCreateForm = () => {
        setEditingId(null);
        setFormData(emptyForm);
        setShowForm(true);
    };

    const openEditForm = (topic) => {
        setEditingId(topic.id);
        setFormData({
            title: topic.title,
            department: topic.department,
            domain: topic.domain,
            teamSize: topic.teamSize,
            deadline: topic.deadline,
            status: topic.status,
            description: topic.description
        });
        setShowForm(true);
    };

    const handleChange = (e) => {
        const { name, value } = e.target;
        setFormData((previous) => ({
            ...previous,
            [name]: value
        }));
    };

    const handleSubmit = (e) => {
        e.preventDefault();

        if (editingId !== null) {
            setTopics((previous) =>
                previous.map((topic) =>
                    topic.id === editingId
                        ? { ...formData, id: editingId }
                        : topic
                )
            );
        } else {
            const newTopic = {
                ...formData,
                id: Date.now()
            };

            setTopics((previous) => [newTopic, ...previous]);
        }

        setShowForm(false);
        setEditingId(null);
        setFormData(emptyForm);
    };

    const handleDelete = (id) => {
        const confirmed = window.confirm(
            "Are you sure you want to delete this topic?"
        );

        if (confirmed) {
            setTopics((previous) =>
                previous.filter((topic) => topic.id !== id)
            );
        }
    };

    const closeForm = () => {
        setShowForm(false);
        setEditingId(null);
        setFormData(emptyForm);
    };

    const openCount = topics.filter((topic) => topic.status === "Open").length;
    const closedCount = topics.filter((topic) => topic.status === "Closed").length;

    return (
        <div className="lecturer-topics-page">
            <div className="lecturer-topics-header">
                <div>
                    <h1>Manage Topics</h1>
                    <p>Create and manage your capstone project topics.</p>
                </div>

                <button
                    className="lecturer-create-topic-btn"
                    onClick={openCreateForm}
                >
                    + Create New Topic
                </button>
            </div>

            <div className="lecturer-topic-stats">
                <div className="lecturer-topic-stat">
                    <span>Total Topics</span>
                    <strong>{topics.length}</strong>
                </div>

                <div className="lecturer-topic-stat">
                    <span>Open Topics</span>
                    <strong>{openCount}</strong>
                </div>

                <div className="lecturer-topic-stat">
                    <span>Closed Topics</span>
                    <strong>{closedCount}</strong>
                </div>
            </div>

            <div className="lecturer-topic-toolbar">
                <input
                    type="text"
                    placeholder="Search topics by title or domain..."
                    value={searchTerm}
                    onChange={(e) => setSearchTerm(e.target.value)}
                />

                <select
                    value={statusFilter}
                    onChange={(e) => setStatusFilter(e.target.value)}
                >
                    <option value="All">All Status</option>
                    <option value="Open">Open</option>
                    <option value="Closed">Closed</option>
                </select>
            </div>

            <div className="lecturer-topic-table-wrapper">
                <table className="lecturer-topic-table">
                    <thead>
                        <tr>
                            <th>Topic Information</th>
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
                                    <div className="lecturer-topic-name">
                                        <strong>{topic.title}</strong>
                                        <span>{topic.domain}</span>
                                    </div>
                                </td>

                                <td>{topic.department}</td>
                                <td>{topic.teamSize}</td>
                                <td>
                                    {new Date(
                                        `${topic.deadline}T00:00:00`
                                    ).toLocaleDateString("en-GB")}
                                </td>

                                <td>
                                    <span className={`lecturer-topic-status ${topic.status.toLowerCase()}`}>
                                        {topic.status}
                                    </span>
                                </td>

                                <td>
                                    <div className="lecturer-topic-actions">
                                        <button
                                            type="button"
                                            className="edit"
                                            onClick={() => openEditForm(topic)}
                                        >
                                            Edit
                                        </button>

                                        <button
                                            type="button"
                                            className="delete"
                                            onClick={() => handleDelete(topic.id)}
                                        >
                                            Delete
                                        </button>
                                    </div>
                                </td>
                            </tr>
                        ))}

                        {filteredTopics.length === 0 && (
                            <tr>
                                <td colSpan="6" className="lecturer-topic-empty">
                                    No topics found.
                                </td>
                            </tr>
                        )}
                    </tbody>
                </table>
            </div>

            {showForm && (
                <div className="lecturer-topic-modal-overlay">
                    <div className="lecturer-topic-modal">
                        <div className="lecturer-topic-modal-header">
                            <div>
                                <h2>
                                    {editingId !== null ? "Edit Topic" : "Create New Topic"}
                                </h2>
                                <p>Enter the project topic information below.</p>
                            </div>

                            <button
                                type="button"
                                className="lecturer-topic-close"
                                onClick={closeForm}
                            >
                                ×
                            </button>
                        </div>

                        <form onSubmit={handleSubmit}>
                            <div className="lecturer-topic-form-grid">
                                <div className="lecturer-topic-form-field full">
                                    <label>Topic Title *</label>
                                    <input
                                        type="text"
                                        name="title"
                                        value={formData.title}
                                        onChange={handleChange}
                                        placeholder="Enter topic title"
                                        required
                                    />
                                </div>

                                <div className="lecturer-topic-form-field">
                                    <label>Department *</label>
                                    <select
                                        name="department"
                                        value={formData.department}
                                        onChange={handleChange}
                                        required
                                    >
                                        <option>Computer Science</option>
                                        <option>Electrical Engineering</option>
                                        <option>Business Administration</option>
                                    </select>
                                </div>

                                <div className="lecturer-topic-form-field">
                                    <label>Domain *</label>
                                    <input
                                        type="text"
                                        name="domain"
                                        value={formData.domain}
                                        onChange={handleChange}
                                        placeholder="e.g. Web Development"
                                        required
                                    />
                                </div>

                                <div className="lecturer-topic-form-field">
                                    <label>Team Size</label>
                                    <select
                                        name="teamSize"
                                        value={formData.teamSize}
                                        onChange={handleChange}
                                    >
                                        <option>1-2 Students</option>
                                        <option>2-3 Students</option>
                                        <option>3-4 Students</option>
                                        <option>4-5 Students</option>
                                    </select>
                                </div>

                                <div className="lecturer-topic-form-field">
                                    <label>Application Deadline *</label>
                                    <input
                                        type="date"
                                        name="deadline"
                                        value={formData.deadline}
                                        onChange={handleChange}
                                        required
                                    />
                                </div>

                                <div className="lecturer-topic-form-field">
                                    <label>Status</label>
                                    <select
                                        name="status"
                                        value={formData.status}
                                        onChange={handleChange}
                                    >
                                        <option>Open</option>
                                        <option>Closed</option>
                                    </select>
                                </div>

                                <div className="lecturer-topic-form-field full">
                                    <label>Description *</label>
                                    <textarea
                                        name="description"
                                        value={formData.description}
                                        onChange={handleChange}
                                        placeholder="Describe the project topic..."
                                        rows="4"
                                        required
                                    />
                                </div>
                            </div>

                            <div className="lecturer-topic-modal-actions">
                                <button
                                    type="button"
                                    className="lecturer-topic-cancel"
                                    onClick={closeForm}
                                >
                                    Cancel
                                </button>

                                <button
                                    type="submit"
                                    className="lecturer-topic-save"
                                >
                                    {editingId !== null ? "Save Changes" : "Create Topic"}
                                </button>
                            </div>
                        </form>
                    </div>
                </div>
            )}
        </div>
    );
}

export default Topics;
