<<<<<<< HEAD
import { useState, useEffect, useCallback } from "react";
import { topicApi } from "../../../services/api";
import "./topics.css";

const emptyForm = {
    title: "",
    department: "Computer Science",
    categoryIds: [],
    teamSize: "3",
=======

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
>>>>>>> afe8e1ea225358afa79b48ab017aa68fe5c97ce9
    status: "Open",
    description: ""
};

function Topics() {
<<<<<<< HEAD
    const [topics, setTopics] = useState([]);
    const [categories, setCategories] = useState([]);
    const [loading, setLoading] = useState(true);
    const [error, setError] = useState("");
    const [searchTerm, setSearchTerm] = useState("");
    const [statusFilter, setStatusFilter] = useState("All");
    const [categoryFilter, setCategoryFilter] = useState([]);

    const [showForm, setShowForm] = useState(false);
    const [editingId, setEditingId] = useState(null);
    const [formData, setFormData] = useState(emptyForm);
    const [submitting, setSubmitting] = useState(false);
    const [formError, setFormError] = useState("");

    const loadTopics = useCallback(async () => {
        setLoading(true);
        setError("");
        try {
            const params = { pageSize: 100 };
            if (categoryFilter.length > 0) params.categoryIds = categoryFilter;
            const res = await topicApi.getTopics(params);
            const items = res.data?.data?.items || res.data?.items || res.data || [];
            if (Array.isArray(items)) {
                setTopics(
                    items.map((t) => ({
                        id: t.id,
                        title: t.title,
                        department: t.major || "Computer Science",
                        categories: t.categories || [],
                        teamSize: `${t.currentSlots || 0}/${t.maxSlots || 3} Students`,
                        currentSlots: t.currentSlots || 0,
                        maxSlots: t.maxSlots || 3,
                        deadline: t.createdAt ? new Date(t.createdAt).toLocaleDateString("en-GB") : "N/A",
                        status: (t.status === 2 || t.status === "OpenForRegistration" || t.status === "Open") ? "Open" : "Closed",
                        description: t.description || ""
                    }))
                );
            } else {
                setTopics([]);
            }
        } catch (err) {
            setError(err.response?.data?.message || err.message || "Could not load topics from backend.");
            setTopics([]);
        } finally {
            setLoading(false);
        }
    }, [categoryFilter]);

    const loadCategories = useCallback(async () => {
        try {
            const res = await topicApi.getCategories();
            const items = res.data?.data || res.data || [];
            if (Array.isArray(items)) setCategories(items);
        } catch {
            // silent
        }
    }, []);

    useEffect(() => { loadTopics(); }, [loadTopics]);
    useEffect(() => { loadCategories(); }, [loadCategories]);
=======
    const [topics, setTopics] = useState(initialTopics);
    const [searchTerm, setSearchTerm] = useState("");
    const [statusFilter, setStatusFilter] = useState("All");
    const [showForm, setShowForm] = useState(false);
    const [editingId, setEditingId] = useState(null);
    const [formData, setFormData] = useState(emptyForm);
>>>>>>> afe8e1ea225358afa79b48ab017aa68fe5c97ce9

    const filteredTopics = topics.filter((topic) => {
        const matchesSearch =
            topic.title.toLowerCase().includes(searchTerm.toLowerCase()) ||
<<<<<<< HEAD
            topic.department.toLowerCase().includes(searchTerm.toLowerCase());
        const matchesStatus = statusFilter === "All" || topic.status === statusFilter;
=======
            topic.domain.toLowerCase().includes(searchTerm.toLowerCase());

        const matchesStatus =
            statusFilter === "All" || topic.status === statusFilter;

>>>>>>> afe8e1ea225358afa79b48ab017aa68fe5c97ce9
        return matchesSearch && matchesStatus;
    });

    const openCreateForm = () => {
        setEditingId(null);
        setFormData(emptyForm);
<<<<<<< HEAD
        setFormError("");
=======
>>>>>>> afe8e1ea225358afa79b48ab017aa68fe5c97ce9
        setShowForm(true);
    };

    const openEditForm = (topic) => {
        setEditingId(topic.id);
        setFormData({
            title: topic.title,
            department: topic.department,
<<<<<<< HEAD
            categoryIds: topic.categories.map((c) => c.id),
            teamSize: String(topic.maxSlots || 3),
            status: topic.status,
            description: topic.description
        });
        setFormError("");
=======
            domain: topic.domain,
            teamSize: topic.teamSize,
            deadline: topic.deadline,
            status: topic.status,
            description: topic.description
        });
>>>>>>> afe8e1ea225358afa79b48ab017aa68fe5c97ce9
        setShowForm(true);
    };

    const handleChange = (e) => {
        const { name, value } = e.target;
<<<<<<< HEAD
        setFormData((previous) => ({ ...previous, [name]: value }));
    };

    const toggleFormCategory = (catId) => {
        setFormData((prev) => ({
            ...prev,
            categoryIds: prev.categoryIds.includes(catId)
                ? prev.categoryIds.filter((id) => id !== catId)
                : [...prev.categoryIds, catId],
        }));
    };

    const toggleFilterCategory = (catId) => {
        setCategoryFilter((prev) =>
            prev.includes(catId) ? prev.filter((id) => id !== catId) : [...prev, catId]
        );
    };

    const handleSubmit = async (e) => {
        e.preventDefault();
        if (!formData.title.trim()) {
            setFormError("Topic Title is required.");
            return;
        }
        const maxSlotsNum = parseInt(formData.teamSize, 10) || 3;
        setSubmitting(true);
        setFormError("");
        try {
            const payload = {
                title: formData.title.trim(),
                description: formData.description.trim() || formData.title.trim(),
                major: formData.department.trim(),
                domain: formData.categoryIds.length > 0
                    ? categories.find((c) => c.id === formData.categoryIds[0])?.name || "General"
                    : "General",
                maxSlots: maxSlotsNum,
                categoryIds: formData.categoryIds,
            };
            if (editingId !== null) {
                payload.status = formData.status === "Open" ? 2 : 4;
                await topicApi.updateTopic(editingId, payload);
            } else {
                await topicApi.createTopic(payload);
            }
            await loadTopics();
            closeForm();
        } catch (err) {
            setFormError(err.response?.data?.message || err.message || "Failed to save topic.");
        } finally {
            setSubmitting(false);
        }
    };

    const handleDelete = async (id) => {
        const confirmed = window.confirm("Are you sure you want to delete this topic?");
        if (!confirmed) return;
        try {
            await topicApi.deleteTopic(id);
            setTopics((previous) => previous.filter((topic) => topic.id !== id));
        } catch (err) {
            alert(err.response?.data?.message || err.message || "Cannot delete topic. Students may already be registered or you might not be the owner.");
=======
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
>>>>>>> afe8e1ea225358afa79b48ab017aa68fe5c97ce9
        }
    };

    const closeForm = () => {
        setShowForm(false);
        setEditingId(null);
        setFormData(emptyForm);
<<<<<<< HEAD
        setFormError("");
=======
>>>>>>> afe8e1ea225358afa79b48ab017aa68fe5c97ce9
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
<<<<<<< HEAD
                <button className="lecturer-create-topic-btn" onClick={openCreateForm} type="button">
=======

                <button
                    className="lecturer-create-topic-btn"
                    onClick={openCreateForm}
                >
>>>>>>> afe8e1ea225358afa79b48ab017aa68fe5c97ce9
                    + Create New Topic
                </button>
            </div>

<<<<<<< HEAD
            {error && (
                <div style={{ padding: "12px 16px", background: "#fee2e2", color: "#b91c1c", borderRadius: "8px", marginBottom: "20px" }}>
                    {error}
                </div>
            )}

            <div className="lecturer-topic-stats">
                <div className="lecturer-topic-stat">
                    <span>Total Topics</span>
                    <strong>{loading ? "..." : topics.length}</strong>
                </div>
                <div className="lecturer-topic-stat">
                    <span>Open Topics</span>
                    <strong>{loading ? "..." : openCount}</strong>
                </div>
                <div className="lecturer-topic-stat">
                    <span>Closed Topics</span>
                    <strong>{loading ? "..." : closedCount}</strong>
=======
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
>>>>>>> afe8e1ea225358afa79b48ab017aa68fe5c97ce9
                </div>
            </div>

            <div className="lecturer-topic-toolbar">
                <input
                    type="text"
<<<<<<< HEAD
                    placeholder="Search topics by title or department..."
                    value={searchTerm}
                    onChange={(e) => setSearchTerm(e.target.value)}
                />
                <select value={statusFilter} onChange={(e) => setStatusFilter(e.target.value)}>
=======
                    placeholder="Search topics by title or domain..."
                    value={searchTerm}
                    onChange={(e) => setSearchTerm(e.target.value)}
                />

                <select
                    value={statusFilter}
                    onChange={(e) => setStatusFilter(e.target.value)}
                >
>>>>>>> afe8e1ea225358afa79b48ab017aa68fe5c97ce9
                    <option value="All">All Status</option>
                    <option value="Open">Open</option>
                    <option value="Closed">Closed</option>
                </select>
            </div>

<<<<<<< HEAD
            {/* Category multi-filter pills */}
            {categories.length > 0 && (
                <div style={{ padding: "0 0 12px", display: "flex", flexWrap: "wrap", gap: "8px", alignItems: "center" }}>
                    <span style={{ fontSize: "13px", color: "#64748b", fontWeight: 500 }}>Filter by Category:</span>
                    {categories.map((cat) => (
                        <button
                            key={cat.id}
                            type="button"
                            onClick={() => toggleFilterCategory(cat.id)}
                            style={{
                                padding: "4px 12px",
                                borderRadius: "20px",
                                border: "1.5px solid",
                                borderColor: categoryFilter.includes(cat.id) ? "#6366f1" : "#cbd5e1",
                                background: categoryFilter.includes(cat.id) ? "#6366f1" : "#fff",
                                color: categoryFilter.includes(cat.id) ? "#fff" : "#475569",
                                fontSize: "12px",
                                cursor: "pointer",
                                transition: "all 0.15s",
                            }}
                        >
                            {cat.name}
                        </button>
                    ))}
                    {categoryFilter.length > 0 && (
                        <button
                            type="button"
                            onClick={() => setCategoryFilter([])}
                            style={{ fontSize: "12px", color: "#ef4444", background: "none", border: "none", cursor: "pointer" }}
                        >
                            Clear
                        </button>
                    )}
                </div>
            )}

=======
>>>>>>> afe8e1ea225358afa79b48ab017aa68fe5c97ce9
            <div className="lecturer-topic-table-wrapper">
                <table className="lecturer-topic-table">
                    <thead>
                        <tr>
<<<<<<< HEAD
                            <th>Topic Title</th>
                            <th>Categories</th>
                            <th>Department</th>
                            <th>Slots</th>
                            <th>Created Date</th>
=======
                            <th>Topic Information</th>
                            <th>Department</th>
                            <th>Team Size</th>
                            <th>Deadline</th>
>>>>>>> afe8e1ea225358afa79b48ab017aa68fe5c97ce9
                            <th>Status</th>
                            <th>Actions</th>
                        </tr>
                    </thead>
<<<<<<< HEAD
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
                                    <td>
                                        <div style={{ display: "flex", flexWrap: "wrap", gap: "4px" }}>
                                            {topic.categories.length > 0 ? topic.categories.map((cat) => (
                                                <span key={cat.id} style={{
                                                    padding: "2px 8px",
                                                    borderRadius: "12px",
                                                    background: "#ede9fe",
                                                    color: "#6d28d9",
                                                    fontSize: "11px",
                                                    fontWeight: 500,
                                                }}>{cat.name}</span>
                                            )) : <span style={{ color: "#94a3b8", fontSize: "12px" }}>—</span>}
                                        </div>
                                    </td>
                                    <td>{topic.department}</td>
                                    <td>{topic.teamSize}</td>
                                    <td>{topic.deadline}</td>
                                    <td>
                                        <span className={`lecturer-topic-status ${topic.status.toLowerCase()}`}>
                                            {topic.status}
                                        </span>
                                    </td>
                                    <td>
                                        <div className="lecturer-topic-actions">
                                            <button className="edit" type="button" onClick={() => openEditForm(topic)}>Edit</button>
                                            <button className="delete" type="button" onClick={() => handleDelete(topic.id)}>Delete</button>
                                        </div>
                                    </td>
                                </tr>
                            ))
                        ) : (
                            <tr>
                                <td colSpan="7" className="lecturer-topic-empty">No topics found.</td>
=======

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
>>>>>>> afe8e1ea225358afa79b48ab017aa68fe5c97ce9
                            </tr>
                        )}
                    </tbody>
                </table>
            </div>

            {showForm && (
<<<<<<< HEAD
                <div className="lecturer-topic-modal-overlay" onClick={closeForm}>
                    <div className="lecturer-topic-modal" onClick={(e) => e.stopPropagation()}>
                        <div className="lecturer-topic-modal-header">
                            <div>
                                <h2>{editingId ? "Edit Topic" : "Create New Topic"}</h2>
                                <p>{editingId ? "Update the topic details below." : "Fill in the details to create a new topic."}</p>
                            </div>
                            <button type="button" className="lecturer-topic-modal-close" onClick={closeForm}>×</button>
                        </div>

                        <form onSubmit={handleSubmit} className="lecturer-topic-form">
=======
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
>>>>>>> afe8e1ea225358afa79b48ab017aa68fe5c97ce9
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
<<<<<<< HEAD
                                    <select name="department" value={formData.department} onChange={handleChange}>
                                        <option value="Computer Science">Computer Science</option>
                                        <option value="Electrical Engineering">Electrical Engineering</option>
                                        <option value="Information Technology">Information Technology</option>
                                        <option value="Software Engineering">Software Engineering</option>
                                        <option value="Business Administration">Business Administration</option>
=======
                                    <select
                                        name="department"
                                        value={formData.department}
                                        onChange={handleChange}
                                        required
                                    >
                                        <option>Computer Science</option>
                                        <option>Electrical Engineering</option>
                                        <option>Business Administration</option>
>>>>>>> afe8e1ea225358afa79b48ab017aa68fe5c97ce9
                                    </select>
                                </div>

                                <div className="lecturer-topic-form-field">
<<<<<<< HEAD
                                    <label>Max Slots (Students) *</label>
                                    <input
                                        type="number"
                                        name="teamSize"
                                        min="1"
                                        max="50"
                                        value={formData.teamSize}
                                        onChange={handleChange}
=======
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
>>>>>>> afe8e1ea225358afa79b48ab017aa68fe5c97ce9
                                        required
                                    />
                                </div>

<<<<<<< HEAD
                                {editingId !== null && (
                                    <div className="lecturer-topic-form-field">
                                        <label>Status</label>
                                        <select name="status" value={formData.status} onChange={handleChange}>
                                            <option value="Open">Open</option>
                                            <option value="Closed">Closed</option>
                                        </select>
                                    </div>
                                )}

                                {/* Categories checkboxes */}
                                <div className="lecturer-topic-form-field full">
                                    <label>Categories</label>
                                    <div style={{ display: "flex", flexWrap: "wrap", gap: "8px", marginTop: "6px" }}>
                                        {categories.map((cat) => (
                                            <label key={cat.id} style={{
                                                display: "flex",
                                                alignItems: "center",
                                                gap: "6px",
                                                padding: "5px 12px",
                                                borderRadius: "20px",
                                                border: "1.5px solid",
                                                borderColor: formData.categoryIds.includes(cat.id) ? "#6366f1" : "#cbd5e1",
                                                background: formData.categoryIds.includes(cat.id) ? "#ede9fe" : "#f8fafc",
                                                cursor: "pointer",
                                                fontSize: "13px",
                                                color: formData.categoryIds.includes(cat.id) ? "#4f46e5" : "#475569",
                                                userSelect: "none",
                                            }}>
                                                <input
                                                    type="checkbox"
                                                    checked={formData.categoryIds.includes(cat.id)}
                                                    onChange={() => toggleFormCategory(cat.id)}
                                                    style={{ display: "none" }}
                                                />
                                                {formData.categoryIds.includes(cat.id) ? "✓ " : ""}{cat.name}
                                            </label>
                                        ))}
                                    </div>
=======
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
>>>>>>> afe8e1ea225358afa79b48ab017aa68fe5c97ce9
                                </div>

                                <div className="lecturer-topic-form-field full">
                                    <label>Description *</label>
                                    <textarea
                                        name="description"
<<<<<<< HEAD
                                        rows="4"
                                        value={formData.description}
                                        onChange={handleChange}
                                        placeholder="Write a brief topic description..."
=======
                                        value={formData.description}
                                        onChange={handleChange}
                                        placeholder="Describe the project topic..."
                                        rows="4"
>>>>>>> afe8e1ea225358afa79b48ab017aa68fe5c97ce9
                                        required
                                    />
                                </div>
                            </div>

<<<<<<< HEAD
                            {formError && (
                                <p style={{ color: "#ef4444", fontSize: "14px", margin: "0 0 12px" }}>{formError}</p>
                            )}

                            <div className="lecturer-topic-modal-actions">
                                <button type="button" className="lecturer-topic-cancel" onClick={closeForm} disabled={submitting}>
                                    Cancel
                                </button>
                                <button type="submit" className="lecturer-topic-save" disabled={submitting}>
                                    {submitting ? "Saving..." : (editingId ? "Save Changes" : "Create Topic")}
=======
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
>>>>>>> afe8e1ea225358afa79b48ab017aa68fe5c97ce9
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
