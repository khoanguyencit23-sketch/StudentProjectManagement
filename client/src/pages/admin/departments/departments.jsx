import { useMemo, useState, useEffect } from "react";
import { departmentApi } from "../../../services/api";
import "./departments.css";

const emptyForm = {
    name: "",
    code: "",
    head: "",
    description: "",
    status: "Active",
};

export default function Departments() {
    const [departments, setDepartments] = useState([]);
    const [loading, setLoading] = useState(true);
    const [error, setError] = useState("");
    const [search, setSearch] = useState("");
    const [statusFilter, setStatusFilter] = useState("All");
    const [showModal, setShowModal] = useState(false);
    const [editingDepartment, setEditingDepartment] = useState(null);
    const [form, setForm] = useState(emptyForm);
    const [submitting, setSubmitting] = useState(false);

    const loadDepartments = async () => {
        setLoading(true);
        setError("");
        try {
            const res = await departmentApi.getDepartments();
            const data = res.data?.data || res.data || [];
            setDepartments(data);
        } catch (err) {
            setError(err.response?.data?.message || "Failed to load departments from server.");
            setDepartments([]);
        } finally {
            setLoading(false);
        }
    };

    useEffect(() => {
        loadDepartments();
    }, []);

    const filteredDepartments = useMemo(() => {
        return departments.filter((department) => {
            const keyword = search.toLowerCase();

            const matchesSearch =
                (department.name && department.name.toLowerCase().includes(keyword)) ||
                (department.code && department.code.toLowerCase().includes(keyword)) ||
                (department.head && department.head.toLowerCase().includes(keyword));

            const matchesStatus =
                statusFilter === "All" ||
                department.status === statusFilter;

            return matchesSearch && matchesStatus;
        });
    }, [departments, search, statusFilter]);

    const totalStudents = departments.reduce(
        (total, department) => total + (department.students || 0),
        0
    );

    const totalLecturers = departments.reduce(
        (total, department) => total + (department.lecturers || 0),
        0
    );

    const totalProjects = departments.reduce(
        (total, department) => total + (department.projects || 0),
        0
    );

    const openAddModal = () => {
        setEditingDepartment(null);
        setForm(emptyForm);
        setShowModal(true);
    };

    const openEditModal = (department) => {
        setEditingDepartment(department);
        setForm({
            name: department.name,
            code: department.code,
            head: department.head,
            description: department.description || "",
            status: department.status,
        });
        setShowModal(true);
    };

    const closeModal = () => {
        setShowModal(false);
        setEditingDepartment(null);
        setForm(emptyForm);
    };

    const handleChange = (event) => {
        const { name, value } = event.target;
        setForm((previous) => ({
            ...previous,
            [name]: value,
        }));
    };

    const handleSubmit = async (event) => {
        event.preventDefault();
        if (!form.name.trim() || !form.code.trim()) {
            alert("Please fill in Department Name and Code.");
            return;
        }

        setSubmitting(true);
        setError("");

        try {
            const payload = {
                name: form.name.trim(),
                code: form.code.trim().toUpperCase(),
                head: form.head.trim(),
                description: form.description?.trim(),
                isActive: form.status === "Active"
            };

            if (editingDepartment) {
                await departmentApi.updateDepartment(editingDepartment.id, payload);
            } else {
                await departmentApi.createDepartment(payload);
            }

            closeModal();
            loadDepartments();
        } catch (err) {
            alert(err.response?.data?.message || "Failed to save department.");
        } finally {
            setSubmitting(false);
        }
    };

    const handleDelete = async (department) => {
        const confirmed = window.confirm(
            `Are you sure you want to delete ${department.name}?`
        );

        if (!confirmed) return;

        try {
            await departmentApi.deleteDepartment(department.id);
            loadDepartments();
        } catch (err) {
            alert(err.response?.data?.message || "Failed to delete department.");
        }
    };

    return (
        <div className="adp-page">
            <div className="adp-header">
                <div>
                    <h1>Department Management</h1>
                    <p>Manage university academic departments, faculty leaders, and enrolled quotas.</p>
                </div>
                <button
                    className="adp-primary-btn"
                    type="button"
                    onClick={openAddModal}
                >
                    + Add Department
                </button>
            </div>

            {error && (
                <div style={{ padding: "12px 16px", background: "#fee2e2", color: "#b91c1c", borderRadius: "8px", marginBottom: "20px" }}>
                    {error}
                </div>
            )}

            <div className="adp-stats">
                <div className="adp-stat-card">
                    <div className="adp-stat-icon blue">⌂</div>
                    <div>
                        <p>Total Departments</p>
                        <h2>{departments.length}</h2>
                    </div>
                </div>

                <div className="adp-stat-card">
                    <div className="adp-stat-icon green">♙</div>
                    <div>
                        <p>Enrolled Students</p>
                        <h2>{totalStudents}</h2>
                    </div>
                </div>

                <div className="adp-stat-card">
                    <div className="adp-stat-icon purple">♟</div>
                    <div>
                        <p>Faculty Lecturers</p>
                        <h2>{totalLecturers}</h2>
                    </div>
                </div>

                <div className="adp-stat-card">
                    <div className="adp-stat-icon orange">▣</div>
                    <div>
                        <p>Active Capstone Projects</p>
                        <h2>{totalProjects}</h2>
                    </div>
                </div>
            </div>

            <div className="adp-content">
                <div className="adp-toolbar">
                    <div className="adp-search">
                        <span>🔍</span>
                        <input
                            type="text"
                            placeholder="Search departments by name, code or head..."
                            value={search}
                            onChange={(e) => setSearch(e.target.value)}
                        />
                    </div>

                    <select
                        value={statusFilter}
                        onChange={(e) => setStatusFilter(e.target.value)}
                    >
                        <option value="All">All Status</option>
                        <option value="Active">Active</option>
                        <option value="Inactive">Inactive</option>
                    </select>
                </div>

                {loading ? (
                    <p style={{ color: "#64748b", padding: "20px" }}>Loading departments from SQL Server...</p>
                ) : filteredDepartments.length === 0 ? (
                    <div className="adp-empty">No departments found.</div>
                ) : (
                    <div className="adp-table-wrapper">
                        <table className="adp-table">
                            <thead>
                                <tr>
                                    <th>Department</th>
                                    <th>Code</th>
                                    <th>Dean / Department Head</th>
                                    <th>Students</th>
                                    <th>Lecturers</th>
                                    <th>Projects</th>
                                    <th>Status</th>
                                    <th>Actions</th>
                                </tr>
                            </thead>
                            <tbody>
                                {filteredDepartments.map((dept) => (
                                    <tr key={dept.id}>
                                        <td>
                                            <strong>{dept.name}</strong>
                                            {dept.description && (
                                                <div style={{ fontSize: "12px", color: "#64748b" }}>{dept.description}</div>
                                            )}
                                        </td>
                                        <td>
                                            <span className="adp-code-badge">{dept.code}</span>
                                        </td>
                                        <td>{dept.head || "—"}</td>
                                        <td>{dept.students}</td>
                                        <td>{dept.lecturers}</td>
                                        <td>{dept.projects}</td>
                                        <td>
                                            <span
                                                className={`adp-status ${dept.status === "Active" ? "active" : "inactive"}`}
                                            >
                                                {dept.status}
                                            </span>
                                        </td>
                                        <td>
                                            <div className="adp-actions">
                                                <button
                                                    type="button"
                                                    className="adp-edit-btn"
                                                    onClick={() => openEditModal(dept)}
                                                >
                                                    Edit
                                                </button>
                                                <button
                                                    type="button"
                                                    className="adp-delete-btn"
                                                    onClick={() => handleDelete(dept)}
                                                >
                                                    Delete
                                                </button>
                                            </div>
                                        </td>
                                    </tr>
                                ))}
                            </tbody>
                        </table>
                    </div>
                )}
            </div>

            {/* Modal Add/Edit */}
            {showModal && (
                <div className="adp-modal-overlay">
                    <div className="adp-modal">
                        <div className="adp-modal-header">
                            <h2>
                                {editingDepartment ? "Edit Department" : "Add New Department"}
                            </h2>
                            <button
                                type="button"
                                className="adp-close-btn"
                                onClick={closeModal}
                            >
                                ✕
                            </button>
                        </div>

                        <form onSubmit={handleSubmit} className="adp-modal-form">
                            <div className="adp-form-group">
                                <label>Department Name *</label>
                                <input
                                    type="text"
                                    name="name"
                                    placeholder="e.g. Computer Science"
                                    value={form.name}
                                    onChange={handleChange}
                                    required
                                />
                            </div>

                            <div className="adp-form-row">
                                <div className="adp-form-group">
                                    <label>Code *</label>
                                    <input
                                        type="text"
                                        name="code"
                                        placeholder="e.g. CS"
                                        value={form.code}
                                        onChange={handleChange}
                                        required
                                    />
                                </div>

                                <div className="adp-form-group">
                                    <label>Status</label>
                                    <select
                                        name="status"
                                        value={form.status}
                                        onChange={handleChange}
                                    >
                                        <option value="Active">Active</option>
                                        <option value="Inactive">Inactive</option>
                                    </select>
                                </div>
                            </div>

                            <div className="adp-form-group">
                                <label>Department Head</label>
                                <input
                                    type="text"
                                    name="head"
                                    placeholder="e.g. Dr. Nguyen Van B"
                                    value={form.head}
                                    onChange={handleChange}
                                />
                            </div>

                            <div className="adp-form-group">
                                <label>Description</label>
                                <textarea
                                    name="description"
                                    placeholder="Faculty introduction and responsibilities..."
                                    value={form.description}
                                    onChange={handleChange}
                                    rows={3}
                                    style={{ width: "100%", padding: "10px", border: "1px solid #cbd5e1", borderRadius: "6px", boxSizing: "border-box" }}
                                />
                            </div>

                            <div className="adp-modal-actions">
                                <button
                                    type="button"
                                    className="adp-btn-secondary"
                                    onClick={closeModal}
                                >
                                    Cancel
                                </button>
                                <button
                                    type="submit"
                                    className="adp-btn-primary"
                                    disabled={submitting}
                                >
                                    {submitting ? "Saving..." : editingDepartment ? "Update Department" : "Create Department"}
                                </button>
                            </div>
                        </form>
                    </div>
                </div>
            )}
        </div>
    );
}
