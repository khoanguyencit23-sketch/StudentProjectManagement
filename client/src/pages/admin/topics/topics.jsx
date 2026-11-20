import { useMemo, useState, useEffect, useCallback } from "react";
import { topicApi } from "../../../services/api";
import "./topics.css";

const emptyForm = {
    title: "",
    department: "Computer Science",
    domain: "Web Development",
    categoryIds: [],
    maxSlots: 3,
    description: "",
    supervisorId: "",
    status: "Open",
};

function AdminTopics() {
    const [topics, setTopics] = useState([]);
    const [loading, setLoading] = useState(true);
    const [error, setError] = useState("");
    const [search, setSearch] = useState("");
    const [statusFilter, setStatusFilter] = useState("All");
    const [departmentFilter, setDepartmentFilter] = useState("All");
    const [categories, setCategories] = useState([]);
    const [managedCategories, setManagedCategories] = useState([]);
    const [newCategoryName, setNewCategoryName] = useState("");
    const [categoryAdminError, setCategoryAdminError] = useState("");
    const [categoryAdminMessage, setCategoryAdminMessage] = useState("");
    const [categorySaving, setCategorySaving] = useState(false);
    const [supervisors, setSupervisors] = useState([]);
    const [categoryFilter, setCategoryFilter] = useState([]);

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
            if (categoryFilter.length > 0) params.categoryIds = categoryFilter;
            const res = await topicApi.getTopics(params);
            const items = res.data?.data?.items || res.data?.items || res.data || [];
            if (Array.isArray(items)) {
                setTopics(
                    items.map((t) => ({
                        id: t.id,
                        title: t.title,
                        department: t.major || "Computer Science",
                        domain: t.domain || "Web Development",
                        categories: Array.isArray(t.categories) ? t.categories : [],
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
            // Category loading is non-blocking; the topic list remains usable.
        }
    }, []);

    useEffect(() => {
        loadTopics();
    }, [loadTopics]);

    useEffect(() => {
        loadCategories();
    }, [loadCategories]);

    const loadSupervisors = useCallback(async () => {
        try {
            const res = await topicApi.getSupervisors();
            const items = res.data?.data || res.data || [];
            setSupervisors(Array.isArray(items) ? items : []);
        } catch {
            setSupervisors([]);
        }
    }, []);

    useEffect(() => {
        loadSupervisors();
    }, [loadSupervisors]);

    const loadManagedCategories = useCallback(async () => {
        try {
            const res = await topicApi.getManageCategories();
            const items = res.data?.data || res.data || [];
            setManagedCategories(Array.isArray(items) ? items : []);
            await loadCategories();
        } catch (requestError) {
            setCategoryAdminError(requestError.response?.data?.message || "Unable to load category settings.");
        }
    }, [loadCategories]);

    useEffect(() => {
        loadManagedCategories();
    }, [loadManagedCategories]);

    const handleCreateCategory = async (event) => {
        event.preventDefault();
        const name = newCategoryName.trim();
        if (!name) return;
        setCategorySaving(true);
        setCategoryAdminError("");
        setCategoryAdminMessage("");
        try {
            await topicApi.createCategory({ name });
            setNewCategoryName("");
            setCategoryAdminMessage("Category created and activated.");
            await loadManagedCategories();
        } catch (requestError) {
            setCategoryAdminError(requestError.response?.data?.message || "Unable to create category.");
        } finally {
            setCategorySaving(false);
        }
    };

    const handleToggleCategory = async (category) => {
        setCategorySaving(true);
        setCategoryAdminError("");
        setCategoryAdminMessage("");
        try {
            await topicApi.setCategoryActive(category.id, !category.isActive);
            setCategoryAdminMessage(`Category ${category.isActive ? "deactivated" : "activated"}.`);
            await loadManagedCategories();
        } catch (requestError) {
            setCategoryAdminError(requestError.response?.data?.message || "Unable to change category status.");
        } finally {
            setCategorySaving(false);
        }
    };

    const filteredTopics = useMemo(() => {
        const keyword = search.toLowerCase();

        return topics.filter((topic) => {
            const matchesSearch =
                topic.title.toLowerCase().includes(keyword) ||
                topic.lecturer.toLowerCase().includes(keyword) ||
                topic.department.toLowerCase().includes(keyword) ||
                topic.domain.toLowerCase().includes(keyword) ||
                (topic.categories || []).some((category) => category.name.toLowerCase().includes(keyword)) ||
                String(topic.id).toLowerCase().includes(keyword);

            const matchesStatus =
                statusFilter === "All" || topic.status === statusFilter;

            const matchesDepartment =
                departmentFilter === "All" ||
                topic.department === departmentFilter;

            const matchesCategory =
                categoryFilter.length === 0 ||
                (topic.categories || []).some((category) => categoryFilter.includes(category.id));

            return matchesSearch && matchesStatus && matchesDepartment && matchesCategory;
        });
    }, [topics, search, statusFilter, departmentFilter, categoryFilter]);

    const totalOpen = topics.filter((topic) => topic.status === "Open").length;
    const totalClosed = topics.filter((topic) => topic.status === "Closed").length;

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
            categoryIds: (topic.categories || []).map((category) => category.id),
            maxSlots: topic.maxSlots,
            description: topic.description,
            supervisorId: topic.supervisorId || "",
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
        setFormData((previous) => ({
            ...previous,
            [name]: value,
        }));
    };

    const toggleFormCategory = (categoryId) => {
        setFormData((previous) => ({
            ...previous,
            categoryIds: previous.categoryIds.includes(categoryId)
                ? previous.categoryIds.filter((id) => id !== categoryId)
                : [...previous.categoryIds, categoryId],
        }));
    };

    const toggleFilterCategory = (categoryId) => {
        setCategoryFilter((previous) =>
            previous.includes(categoryId)
                ? previous.filter((id) => id !== categoryId)
                : [...previous, categoryId]
        );
    };

    const handleSubmit = async (event) => {
        event.preventDefault();

        if (!formData.title.trim()) {
            setFormError("Please fill in the topic title.");
            return;
        }
        if (!editingTopic && !formData.supervisorId) {
            setFormError("Select an approved Lecturer as the topic Supervisor.");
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
                domain: formData.domain.trim() || "Web Development",
                categoryIds: formData.categoryIds,
                maxSlots: maxSlotsNum,
                supervisorId: formData.supervisorId || undefined,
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
        const confirmed = window.confirm(
            "Are you sure you want to delete this topic?"
        );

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
                    <p>
                        Manage capstone topics created by lecturers across
                        departments.
                    </p>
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
                            <option value="Software Engineering">
                                Software Engineering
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
                            <option value="Closed">Closed</option>
                        </select>
                    </div>
                </div>

                {categories.length > 0 && (
                    <div style={{ padding: "0 20px 12px", display: "flex", flexWrap: "wrap", gap: "8px", alignItems: "center" }}>
                        <span style={{ fontSize: "13px", color: "#64748b", fontWeight: 500 }}>Filter by Category:</span>
                        {categories.map((category) => (
                            <button
                                key={category.id}
                                type="button"
                                onClick={() => toggleFilterCategory(category.id)}
                                aria-pressed={categoryFilter.includes(category.id)}
                                style={{
                                    padding: "4px 12px",
                                    borderRadius: "20px",
                                    border: "1.5px solid",
                                    borderColor: categoryFilter.includes(category.id) ? "#6366f1" : "#cbd5e1",
                                    background: categoryFilter.includes(category.id) ? "#6366f1" : "#fff",
                                    color: categoryFilter.includes(category.id) ? "#fff" : "#475569",
                                    fontSize: "12px",
                                    cursor: "pointer",
                                }}
                            >
                                {category.name}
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

                <section style={{ margin: "0 20px 18px", padding: 16, border: "1px solid #e2e8f0", borderRadius: 10, background: "#fff" }}>
                    <div style={{ display: "flex", justifyContent: "space-between", gap: 12, alignItems: "center", flexWrap: "wrap" }}>
                        <div>
                            <h3 style={{ margin: 0, fontSize: 15 }}>Topic Categories</h3>
                            <p style={{ margin: "4px 0 0", color: "#64748b", fontSize: 12 }}>Used categories are retained and can only be deactivated, not physically deleted.</p>
                        </div>
                        <form onSubmit={handleCreateCategory} style={{ display: "flex", gap: 8, flexWrap: "wrap" }}>
                            <input
                                value={newCategoryName}
                                onChange={(event) => setNewCategoryName(event.target.value)}
                                maxLength={100}
                                placeholder="New category name"
                                aria-label="New category name"
                                required
                                style={{ border: "1px solid #cbd5e1", borderRadius: 7, padding: "8px 10px" }}
                            />
                            <button type="submit" disabled={categorySaving} style={{ border: 0, borderRadius: 7, padding: "8px 12px", color: "#fff", background: "#4f46e5" }}>Add Category</button>
                        </form>
                    </div>
                    {categoryAdminError && <p role="alert" style={{ color: "#b91c1c", fontSize: 12 }}>{categoryAdminError}</p>}
                    {categoryAdminMessage && <p role="status" style={{ color: "#15803d", fontSize: 12 }}>{categoryAdminMessage}</p>}
                    <div style={{ display: "flex", gap: 8, flexWrap: "wrap", marginTop: 12 }}>
                        {managedCategories.map((category) => (
                            <span key={category.id} style={{ display: "inline-flex", alignItems: "center", gap: 8, borderRadius: 18, padding: "5px 10px", background: category.isActive ? "#eef2ff" : "#f1f5f9", color: category.isActive ? "#4338ca" : "#64748b", fontSize: 12 }}>
                                {category.name} · {category.isActive ? "Active" : "Inactive"}
                                <button type="button" disabled={categorySaving} onClick={() => handleToggleCategory(category)} style={{ border: 0, background: "transparent", color: "inherit", cursor: "pointer", fontWeight: 700 }}>
                                    {category.isActive ? "Deactivate" : "Activate"}
                                </button>
                            </span>
                        ))}
                    </div>
                </section>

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
                                    <td colSpan="7" className="at-empty">
                                        Loading topics from backend...
                                    </td>
                                </tr>
                            ) : filteredTopics.length > 0 ? (
                                filteredTopics.map((topic) => (
                                    <tr key={topic.id}>
                                        <td>
                                            <div className="at-topic-cell">
                                                <strong>{topic.title}</strong>
                                                <span>{topic.domain}</span>
                                                {(topic.categories || []).length > 0 && (
                                                    <div style={{ display: "flex", flexWrap: "wrap", gap: "4px", marginTop: "5px" }}>
                                                        {topic.categories.map((category) => (
                                                            <span key={category.id} style={{ padding: "2px 8px", borderRadius: "12px", background: "#ede9fc", color: "#6d28d9", fontSize: "11px", fontWeight: 500 }}>
                                                                {category.name}
                                                            </span>
                                                        ))}
                                                    </div>
                                                )}
                                            </div>
                                        </td>

                                        <td>{topic.lecturer}</td>

                                        <td>{topic.department}</td>

                                        <td>{topic.teamSize}</td>

                                        <td>{topic.createdAt}</td>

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
                                ))
                            ) : (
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
                                    required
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
                                        <option value="Software Engineering">
                                            Software Engineering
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
                                <label>Supervisor (approved Lecturer) *</label>
                                <select
                                    name="supervisorId"
                                    value={formData.supervisorId}
                                    onChange={handleInputChange}
                                    required={!editingTopic}
                                >
                                    <option value="">Select a Lecturer</option>
                                    {supervisors.map((lecturer) => (
                                        <option key={lecturer.id} value={lecturer.id}>
                                            {lecturer.fullName} ({lecturer.email})
                                        </option>
                                    ))}
                                </select>
                            </div>

                            <div className="at-form-group">
                                <label>Categories</label>
                                {categories.length === 0 ? (
                                    <p style={{ color: "#64748b", fontSize: "13px" }}>No categories available.</p>
                                ) : (
                                    <div style={{ display: "flex", flexWrap: "wrap", gap: "8px", marginTop: "6px" }}>
                                        {categories.map((category) => (
                                            <label key={category.id} style={{
                                                display: "flex",
                                                alignItems: "center",
                                                gap: "6px",
                                                padding: "5px 12px",
                                                borderRadius: "20px",
                                                border: "1.5px solid",
                                                borderColor: formData.categoryIds.includes(category.id) ? "#6366f1" : "#cbd5e1",
                                                background: formData.categoryIds.includes(category.id) ? "#ede9fc" : "#f8fafc",
                                                cursor: "pointer",
                                                fontSize: "13px",
                                                color: formData.categoryIds.includes(category.id) ? "#4f46e5" : "#475569",
                                                userSelect: "none",
                                            }}>
                                                <input
                                                    type="checkbox"
                                                    checked={formData.categoryIds.includes(category.id)}
                                                    onChange={() => toggleFormCategory(category.id)}
                                                />
                                                {category.name}
                                            </label>
                                        ))}
                                    </div>
                                )}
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

                            {editingTopic && (
                                <div className="at-form-group">
                                    <label>Status</label>
                                    <select
                                        name="status"
                                        value={formData.status}
                                        onChange={handleInputChange}
                                    >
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
                                        boxSizing: "border-box"
                                    }}
                                />
                            </div>

                            {formError && (
                                <p className="at-form-error">{formError}</p>
                            )}

                            <div className="at-modal-actions">
                                <button
                                    type="button"
                                    className="at-cancel-button"
                                    onClick={closeModal}
                                    disabled={submitting}
                                >
                                    Cancel
                                </button>

                                <button
                                    type="submit"
                                    className="at-save-button"
                                    disabled={submitting}
                                >
                                    {submitting
                                        ? "Saving..."
                                        : editingTopic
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
