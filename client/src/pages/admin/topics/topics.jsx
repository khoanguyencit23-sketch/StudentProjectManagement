import { useMemo, useState, useEffect, useCallback } from "react";
import { topicApi } from "../../../services/api";
import "./topics.css";

const emptyForm = {
    title: "",
    department: "Computer Science",
    categoryIds: [],
    maxSlots: 3,
    description: "",
    status: "Open",
};

function AdminTopics() {
    const [topics, setTopics] = useState([]);
    const [categories, setCategories] = useState([]);
    const [loading, setLoading] = useState(true);
    const [error, setError] = useState("");
    const [search, setSearch] = useState("");
    const [statusFilter, setStatusFilter] = useState("All");
    const [departmentFilter, setDepartmentFilter] = useState("All");
    const [categoryFilter, setCategoryFilter] = useState([]); // multi-select

    const [showModal, setShowModal] = useState(false);
    const [editingTopic, setEditingTopic] = useState(null);
    const [formData, setFormData] = useState(emptyForm);
    const [formError, setFormError] = useState("");
    const [submitting, setSubmitting] = useState(false);

    const loadTopics = useCallback(async () => {
        setLoading(true);
        setError("");
        try {
            const params = { pageSize: 100 };
            if (categoryFilter.length > 0) {
                params.categoryIds = categoryFilter;
            }
            const res = await topicApi.getTopics(params);
            const items = res.data?.data?.items || res.data?.items || res.data || [];
            if (Array.isArray(items)) {
                setTopics(
                    items.map((t) => ({
                        id: t.id,
                        title: t.title,
                        department: t.major || "Computer Science",
                        categories: t.categories || [],
                        lecturer: t.supervisorName || "Assigned Lecturer",
                        teamSize: `${t.currentSlots || 0}/${t.maxSlots || 3} Students`,
                        currentSlots: t.currentSlots || 0,
                        maxSlots: t.maxSlots || 3,
                        createdAt: t.createdAt ? new Date(t.createdAt).toLocaleDateString("en-GB") : "N/A",
                        status: (t.status === 2 || t.status === "OpenForRegistration" || t.status === "Open") ? "Open" : "Closed",
                        rawStatus: t.status,
                        description: t.description || "",
                    }))
                );
            } else {
                setTopics([]);
            }
        } catch (err) {
            setError(err.response?.data?.message || err.message || "Failed to load topics from backend.");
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

    useEffect(() => {
        loadTopics();
    }, [loadTopics]);

    useEffect(() => {
        loadCategories();
    }, [loadCategories]);

    const filteredTopics = useMemo(() => {
        const keyword = search.toLowerCase();
        return topics.filter((topic) => {
            const matchesSearch =
                topic.title.toLowerCase().includes(keyword) ||
                topic.lecturer.toLowerCase().includes(keyword) ||
                topic.department.toLowerCase().includes(keyword) ||
                String(topic.id).toLowerCase().includes(keyword);
            const matchesStatus = statusFilter === "All" || topic.status === statusFilter;
            const matchesDepartment = departmentFilter === "All" || topic.department === departmentFilter;
            return matchesSearch && matchesStatus && matchesDepartment;
        });
    }, [topics, search, statusFilter, departmentFilter]);

    const totalOpen = topics.filter((t) => t.status === "Open").length;
    const totalClosed = topics.filter((t) => t.status === "Closed").length;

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
            categoryIds: topic.categories.map((c) => c.id),
            maxSlots: topic.maxSlots,
            description: topic.description,
            status: topic.status === "Open" ? "Open" : "Closed",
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

    const handleSubmit = async (event) => {
        event.preventDefault();
        if (!formData.title.trim()) {
            setFormError("Please fill in the topic title.");
            return;
        }
        const maxSlotsNum = parseInt(formData.maxSlots, 10) || 1;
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
            if (editingTopic) {
                payload.status = formData.status === "Open" ? 2 : 4;
                await topicApi.updateTopic(editingTopic.id, payload);
            } else {
                await topicApi.createTopic(payload);
            }
            closeModal();
            await loadTopics();
        } catch (err) {
            setFormError(err.response?.data?.message || err.message || "Failed to save topic.");
        } finally {
            setSubmitting(false);
        }
    };

    const deleteTopic = async (topicId) => {
        const confirmed = window.confirm("Are you sure you want to delete this topic?");
        if (!confirmed) return;
        try {
            await topicApi.deleteTopic(topicId);
            setTopics((previous) => previous.filter((topic) => topic.id !== topicId));
        } catch (err) {
            alert(err.response?.data?.message || err.message || "Cannot delete topic. Note: Topics with assigned students cannot be deleted.");
        }
    };

    return (
        <div className="admin-topics">
            <div className="at-page-header">
                <div>
                    <h1>Topic Management</h1>
                    <p>Manage capstone topics created by lecturers across departments.</p>
                </div>
                <button className="at-add-button" onClick={openAddModal}>
                    + Add New Topic
                </button>
            </div>

            {error && (
                <div style={{ padding: "12px 16px", background: "#fee2e2", color: "#b91c1c", borderRadius: "8px", marginBottom: "20px" }}>
                    {error}
                </div>
            )}

            <div className="at-stat-grid">
                <div className="at-stat-card">
                    <div className="at-stat-icon blue">▤</div>
                    <div>
                        <p>Total Topics</p>
                        <h2>{loading ? "..." : topics.length}</h2>
                    </div>
                </div>
                <div className="at-stat-card">
                    <div className="at-stat-icon green">✓</div>
                    <div>
                        <p>Open Topics</p>
                        <h2>{loading ? "..." : totalOpen}</h2>
                    </div>
                </div>
                <div className="at-stat-card">
                    <div className="at-stat-icon gray">⊘</div>
                    <div>
                        <p>Closed Topics</p>
                        <h2>{loading ? "..." : totalClosed}</h2>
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
                            onChange={(event) => setDepartmentFilter(event.target.value)}
                        >
                            <option value="All">All Departments</option>
                            <option value="Computer Science">Computer Science</option>
                            <option value="Electrical Engineering">Electrical Engineering</option>
                            <option value="Software Engineering">Software Engineering</option>
                            <option value="Business Administration">Business Administration</option>
                        </select>
                        <select
                            value={statusFilter}
                            onChange={(event) => setStatusFilter(event.target.value)}
                        >
                            <option value="All">All Status</option>
                            <option value="Open">Open</option>
                            <option value="Closed">Closed</option>
                        </select>
                    </div>
                </div>

                {/* Category multi-filter pills */}
                {categories.length > 0 && (
                    <div style={{ padding: "0 20px 12px", display: "flex", flexWrap: "wrap", gap: "8px", alignItems: "center" }}>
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

                <div className="at-table-heading">
                    <div>
                        <h2>All Topics</h2>
                        <p>{loading ? "Loading..." : `${filteredTopics.length} topics found`}</p>
                    </div>
                </div>

                <div className="at-table-wrapper">
                    <table className="at-table">
                        <thead>
                            <tr>
                                <th>Topic</th>
                                <th>Categories</th>
                                <th>Lecturer</th>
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
                                    <td colSpan="8" className="at-empty">
                                        Loading topics from backend...
                                    </td>
                                </tr>
                            ) : filteredTopics.length > 0 ? (
                                filteredTopics.map((topic) => (
                                    <tr key={topic.id}>
                                        <td>
                                            <div className="at-topic-cell">
                                                <strong>{topic.title}</strong>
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
                                        <td>{topic.lecturer}</td>
                                        <td>{topic.department}</td>
                                        <td>{topic.teamSize}</td>
                                        <td>{topic.createdAt}</td>
                                        <td>
                                            <span className={`at-status ${topic.status.toLowerCase()}`}>
                                                <i />
                                                {topic.status}
                                            </span>
                                        </td>
                                        <td>
                                            <div className="at-actions">
                                                <button className="edit" title="Edit topic" onClick={() => openEditModal(topic)}>✎</button>
                                                <button className="delete" title="Delete topic" onClick={() => deleteTopic(topic.id)}>×</button>
                                            </div>
                                        </td>
                                    </tr>
                                ))
                            ) : (
                                <tr>
                                    <td colSpan="8" className="at-empty">No topics found.</td>
                                </tr>
                            )}
                        </tbody>
                    </table>
                </div>
            </div>

            {showModal && (
                <div className="at-modal-overlay" onMouseDown={closeModal}>
                    <div className="at-modal" onMouseDown={(event) => event.stopPropagation()}>
                        <div className="at-modal-header">
                            <div>
                                <h2>{editingTopic ? "Edit Topic" : "Add New Topic"}</h2>
                                <p>Enter the topic information below.</p>
                            </div>
                            <button type="button" className="at-close-button" onClick={closeModal}>×</button>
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
                                    required
                                />
                            </div>

                            <div className="at-form-row">
                                <div className="at-form-group">
                                    <label>Department</label>
                                    <select name="department" value={formData.department} onChange={handleInputChange}>
                                        <option value="Computer Science">Computer Science</option>
                                        <option value="Electrical Engineering">Electrical Engineering</option>
                                        <option value="Software Engineering">Software Engineering</option>
                                        <option value="Business Administration">Business Administration</option>
                                    </select>
                                </div>
                                <div className="at-form-group">
                                    <label>Max Slots (Students) *</label>
                                    <input
                                        type="number"
                                        name="maxSlots"
                                        min="1"
                                        max="50"
                                        value={formData.maxSlots}
                                        onChange={handleInputChange}
                                        required
                                    />
                                </div>
                            </div>

                            {/* Categories multi-select checkboxes */}
                            <div className="at-form-group">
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

                            {editingTopic && (
                                <div className="at-form-group">
                                    <label>Status</label>
                                    <select name="status" value={formData.status} onChange={handleInputChange}>
                                        <option value="Open">Open</option>
                                        <option value="Closed">Closed</option>
                                    </select>
                                </div>
                            )}

                            <div className="at-form-group">
                                <label>Description *</label>
                                <textarea
                                    name="description"
                                    rows="4"
                                    value={formData.description}
                                    onChange={handleInputChange}
                                    placeholder="Enter topic description"
                                    required
                                    style={{
                                        width: "100%",
                                        padding: "10px",
                                        borderRadius: "8px",
                                        border: "1px solid #cbd5e1",
                                        fontFamily: "inherit",
                                        fontSize: "14px",
                                        boxSizing: "border-box",
                                    }}
                                />
                            </div>

                            {formError && <p className="at-form-error">{formError}</p>}

                            <div className="at-modal-actions">
                                <button type="button" className="at-cancel-button" onClick={closeModal} disabled={submitting}>
                                    Cancel
                                </button>
                                <button type="submit" className="at-save-button" disabled={submitting}>
                                    {submitting ? "Saving..." : editingTopic ? "Save Changes" : "Create Topic"}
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
