import { useState, useEffect, useCallback } from "react";
import { topicApi } from "../../../services/api";
import "./topics.css";

const emptyForm = {
    title: "",
    department: "Computer Science",
    categoryIds: [],
    teamSize: "3",
    status: "Open",
    description: ""
};

function Topics() {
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

    const filteredTopics = topics.filter((topic) => {
        const matchesSearch =
            topic.title.toLowerCase().includes(searchTerm.toLowerCase()) ||
            topic.department.toLowerCase().includes(searchTerm.toLowerCase());
        const matchesStatus = statusFilter === "All" || topic.status === statusFilter;
        return matchesSearch && matchesStatus;
    });

    const openCreateForm = () => {
        setEditingId(null);
        setFormData(emptyForm);
        setFormError("");
        setShowForm(true);
    };

    const openEditForm = (topic) => {
        setEditingId(topic.id);
        setFormData({
            title: topic.title,
            department: topic.department,
            categoryIds: topic.categories.map((c) => c.id),
            teamSize: String(topic.maxSlots || 3),
            status: topic.status,
            description: topic.description
        });
        setFormError("");
        setShowForm(true);
    };

    const handleChange = (e) => {
        const { name, value } = e.target;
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
        }
    };

    const closeForm = () => {
        setShowForm(false);
        setEditingId(null);
        setFormData(emptyForm);
        setFormError("");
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
                <button className="lecturer-create-topic-btn" onClick={openCreateForm} type="button">
                    + Create New Topic
                </button>
            </div>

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
                </div>
            </div>

            <div className="lecturer-topic-toolbar">
                <input
                    type="text"
                    placeholder="Search topics by title or department..."
                    value={searchTerm}
                    onChange={(e) => setSearchTerm(e.target.value)}
                />
                <select value={statusFilter} onChange={(e) => setStatusFilter(e.target.value)}>
                    <option value="All">All Status</option>
                    <option value="Open">Open</option>
                    <option value="Closed">Closed</option>
                </select>
            </div>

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

            <div className="lecturer-topic-table-wrapper">
                <table className="lecturer-topic-table">
                    <thead>
                        <tr>
                            <th>Topic Title</th>
                            <th>Categories</th>
                            <th>Department</th>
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
                            </tr>
                        )}
                    </tbody>
                </table>
            </div>

            {showForm && (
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
                                    <select name="department" value={formData.department} onChange={handleChange}>
                                        <option value="Computer Science">Computer Science</option>
                                        <option value="Electrical Engineering">Electrical Engineering</option>
                                        <option value="Information Technology">Information Technology</option>
                                        <option value="Software Engineering">Software Engineering</option>
                                        <option value="Business Administration">Business Administration</option>
                                    </select>
                                </div>

                                <div className="lecturer-topic-form-field">
                                    <label>Max Slots (Students) *</label>
                                    <input
                                        type="number"
                                        name="teamSize"
                                        min="1"
                                        max="50"
                                        value={formData.teamSize}
                                        onChange={handleChange}
                                        required
                                    />
                                </div>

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

                            {formError && (
                                <p style={{ color: "#ef4444", fontSize: "14px", margin: "0 0 12px" }}>{formError}</p>
                            )}

                            <div className="lecturer-topic-modal-actions">
                                <button type="button" className="lecturer-topic-cancel" onClick={closeForm} disabled={submitting}>
                                    Cancel
                                </button>
                                <button type="submit" className="lecturer-topic-save" disabled={submitting}>
                                    {submitting ? "Saving..." : (editingId ? "Save Changes" : "Create Topic")}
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
