import { useState, useEffect } from "react";
import { topicApi } from "../../../services/api";
import "./topics.css";

const fallbackTopics = [
    {
        id: "1",
        title: "AI-based Student Recommendation System",
        department: "Computer Science",
        domain: "Artificial Intelligence",
        teamSize: "2-3 Students",
        maxSlots: 3,
        deadline: "2026-12-15",
        status: "Open",
        description: "Develop an AI system to recommend suitable learning paths for students."
    },
    {
        id: "2",
        title: "E-commerce Platform",
        department: "Computer Science",
        domain: "Web Development",
        teamSize: "3-4 Students",
        maxSlots: 4,
        deadline: "2026-12-20",
        status: "Open",
        description: "Build a modern e-commerce platform with product and order management."
    }
];

const emptyForm = {
    title: "",
    department: "Computer Science",
    domain: "",
    teamSize: "3",
    status: "Open",
    description: ""
};

function Topics() {
    const [topics, setTopics] = useState([]);
    const [loading, setLoading] = useState(true);
    const [searchTerm, setSearchTerm] = useState("");
    const [statusFilter, setStatusFilter] = useState("All");
    const [showForm, setShowForm] = useState(false);
    const [editingId, setEditingId] = useState(null);
    const [formData, setFormData] = useState(emptyForm);

    const loadTopics = async () => {
        setLoading(true);
        try {
            const res = await topicApi.getTopics();
            const items = res.data?.data?.items || res.data?.items || res.data || [];
            if (Array.isArray(items) && items.length > 0) {
                setTopics(
                    items.map((t) => ({
                        id: t.id,
                        title: t.title,
                        department: t.major || "Computer Science",
                        domain: t.domain || "General",
                        teamSize: `${t.currentSlots || 0}/${t.maxSlots || 3} Students`,
                        maxSlots: t.maxSlots || 3,
                        deadline: t.createdAt ? new Date(t.createdAt).toLocaleDateString() : "N/A",
                        status: t.status === 0 || t.status === "OpenForRegistration" ? "Open" : "Closed",
                        description: t.description || ""
                    }))
                );
            } else {
                setTopics(fallbackTopics);
            }
        } catch (err) {
            console.warn("Could not load topics from backend, fallback:", err.message);
            setTopics(fallbackTopics);
        } finally {
            setLoading(false);
        }
    };

    useEffect(() => {
        loadTopics();
    }, []);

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
            teamSize: String(topic.maxSlots || 3),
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

    const handleSubmit = async (e) => {
        e.preventDefault();

        const maxSlotsNum = parseInt(formData.teamSize) || 3;

        try {
            if (editingId !== null) {
                await topicApi.updateTopic(editingId, {
                    title: formData.title.trim(),
                    description: formData.description.trim() || formData.title.trim(),
                    major: formData.department.trim(),
                    domain: formData.domain.trim() || "General",
                    maxSlots: maxSlotsNum
                });
            } else {
                await topicApi.createTopic({
                    title: formData.title.trim(),
                    description: formData.description.trim() || formData.title.trim(),
                    major: formData.department.trim(),
                    domain: formData.domain.trim() || "General",
                    maxSlots: maxSlotsNum
                });
            }
            await loadTopics();
            closeForm();
        } catch (err) {
            alert(err.response?.data?.message || err.message || "Failed to save topic.");
        }
    };

    const handleDelete = async (id) => {
        const confirmed = window.confirm(
            "Are you sure you want to delete this topic?"
        );

        if (!confirmed) return;

        try {
            await topicApi.deleteTopic(id);
            setTopics((previous) => previous.filter((topic) => topic.id !== id));
        } catch (err) {
            alert(err.response?.data?.message || err.message || "Cannot delete topic.");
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
                    type="button"
                >
                    + Create New Topic
                </button>
            </div>

            <div className="lecturer-topic-stats">
                <div className="lecturer-topic-stat">
                    <span>Total Topics</span>
                    <strong>{loading ? "..." : topics.length}</strong>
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
                            <th>Topic Title</th>
                            <th>Department</th>
                            <th>Domain</th>
                            <th>Slots</th>
                            <th>Created Date</th>
                            <th>Status</th>
                            <th>Actions</th>
                        </tr>
                    </thead>
                    <tbody>
                        {loading ? (
                            <tr>
                                <td colSpan="7" className="lecturer-topic-empty">
                                    Loading topics from backend...
                                </td>
                            </tr>
                        ) : filteredTopics.length > 0 ? (
                            filteredTopics.map((topic) => (
                                <tr key={topic.id}>
                                    <td>
                                        <div className="lecturer-topic-name">
                                            <strong>{topic.title}</strong>
                                            <span>{topic.description}</span>
                                        </div>
                                    </td>
                                    <td>{topic.department}</td>
                                    <td>{topic.domain}</td>
                                    <td>{topic.teamSize}</td>
                                    <td>{topic.deadline}</td>
                                    <td>
                                        <span className={`lecturer-topic-status ${topic.status.toLowerCase()}`}>
                                            {topic.status}
                                        </span>
                                    </td>
                                    <td>
                                        <div className="lecturer-topic-actions">
                                            <button
                                                className="edit"
                                                type="button"
                                                onClick={() => openEditForm(topic)}
                                            >
                                                Edit
                                            </button>
                                            <button
                                                className="delete"
                                                type="button"
                                                onClick={() => handleDelete(topic.id)}
                                            >
                                                Delete
                                            </button>
                                        </div>
                                    </td>
                                </tr>
                            ))
                        ) : (
                            <tr>
                                <td colSpan="7" className="lecturer-topic-empty">
                                    No topics found.
                                </td>
                            </tr>
                        )}
                    </tbody>
                </table>
            </div>

            {showForm && (
                <div className="lecturer-topic-modal-overlay" onClick={closeForm}>
                    <div
                        className="lecturer-topic-modal"
                        onClick={(e) => e.stopPropagation()}
                    >
                        <div className="lecturer-topic-modal-header">
                            <div>
                                <h2>{editingId ? "Edit Topic" : "Create New Topic"}</h2>
                                <p>
                                    {editingId
                                        ? "Update your project topic details."
                                        : "Fill in the details to create a new project topic."}
                                </p>
                            </div>
                            <button
                                className="lecturer-topic-close"
                                onClick={closeForm}
                                type="button"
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
                                        placeholder="e.g. AI-based Student Recommendation"
                                        required
                                    />
                                </div>

                                <div className="lecturer-topic-form-field">
                                    <label>Department *</label>
                                    <select
                                        name="department"
                                        value={formData.department}
                                        onChange={handleChange}
                                    >
                                        <option value="Computer Science">Computer Science</option>
                                        <option value="Electrical Engineering">Electrical Engineering</option>
                                        <option value="Information Technology">Information Technology</option>
                                        <option value="Software Engineering">Software Engineering</option>
                                    </select>
                                </div>

                                <div className="lecturer-topic-form-field">
                                    <label>Domain *</label>
                                    <input
                                        type="text"
                                        name="domain"
                                        value={formData.domain}
                                        onChange={handleChange}
                                        placeholder="e.g. Artificial Intelligence"
                                        required
                                    />
                                </div>

                                <div className="lecturer-topic-form-field">
                                    <label>Max Slots (Students) *</label>
                                    <input
                                        type="number"
                                        name="teamSize"
                                        min="1"
                                        max="10"
                                        value={formData.teamSize}
                                        onChange={handleChange}
                                        required
                                    />
                                </div>

                                <div className="lecturer-topic-form-field full">
                                    <label>Description *</label>
                                    <textarea
                                        name="description"
                                        rows="4"
                                        value={formData.description}
                                        onChange={handleChange}
                                        placeholder="Write a brief topic description..."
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
                                    {editingId ? "Save Changes" : "Create Topic"}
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
