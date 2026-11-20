<<<<<<< HEAD
import { useMemo, useState, useEffect } from "react";
import { departmentApi } from "../../../services/api";
import "./departments.css";

=======

import { useMemo, useState } from "react";
import "./departments.css";

const initialDepartments = [
    {
        id: "DEP001",
        name: "Computer Science",
        code: "CS",
        head: "Dr. Nguyen Van B",
        students: 320,
        lecturers: 25,
        projects: 42,
        status: "Active",
    },
    {
        id: "DEP002",
        name: "Electrical Engineering",
        code: "EE",
        head: "Dr. Pham Van K",
        students: 210,
        lecturers: 18,
        projects: 28,
        status: "Active",
    },
    {
        id: "DEP003",
        name: "Business Administration",
        code: "BA",
        head: "Dr. Le Thi N",
        students: 280,
        lecturers: 22,
        projects: 35,
        status: "Active",
    },
    {
        id: "DEP004",
        name: "Information Technology",
        code: "IT",
        head: "Dr. Tran Van C",
        students: 190,
        lecturers: 16,
        projects: 31,
        status: "Inactive",
    },
    {
        id: "DEP005",
        name: "Civil Engineering",
        code: "CE",
        head: "Dr. Hoang Van M",
        students: 150,
        lecturers: 14,
        projects: 19,
        status: "Active",
    },
];

>>>>>>> afe8e1ea225358afa79b48ab017aa68fe5c97ce9
const emptyForm = {
    name: "",
    code: "",
    head: "",
<<<<<<< HEAD
    description: "",
    status: "Active",
};

export default function Departments() {
    const [departments, setDepartments] = useState([]);
    const [loading, setLoading] = useState(true);
    const [error, setError] = useState("");
=======
    status: "Active",
};

function Departments() {
    const [departments, setDepartments] = useState(initialDepartments);
>>>>>>> afe8e1ea225358afa79b48ab017aa68fe5c97ce9
    const [search, setSearch] = useState("");
    const [statusFilter, setStatusFilter] = useState("All");
    const [showModal, setShowModal] = useState(false);
    const [editingDepartment, setEditingDepartment] = useState(null);
    const [form, setForm] = useState(emptyForm);
<<<<<<< HEAD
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
=======
>>>>>>> afe8e1ea225358afa79b48ab017aa68fe5c97ce9

    const filteredDepartments = useMemo(() => {
        return departments.filter((department) => {
            const keyword = search.toLowerCase();

            const matchesSearch =
<<<<<<< HEAD
                (department.name && department.name.toLowerCase().includes(keyword)) ||
                (department.code && department.code.toLowerCase().includes(keyword)) ||
                (department.head && department.head.toLowerCase().includes(keyword));
=======
                department.name.toLowerCase().includes(keyword) ||
                department.code.toLowerCase().includes(keyword) ||
                department.head.toLowerCase().includes(keyword);
>>>>>>> afe8e1ea225358afa79b48ab017aa68fe5c97ce9

            const matchesStatus =
                statusFilter === "All" ||
                department.status === statusFilter;

            return matchesSearch && matchesStatus;
        });
    }, [departments, search, statusFilter]);

    const totalStudents = departments.reduce(
<<<<<<< HEAD
        (total, department) => total + (department.students || 0),
=======
        (total, department) => total + department.students,
>>>>>>> afe8e1ea225358afa79b48ab017aa68fe5c97ce9
        0
    );

    const totalLecturers = departments.reduce(
<<<<<<< HEAD
        (total, department) => total + (department.lecturers || 0),
        0
    );

    const totalProjects = departments.reduce(
        (total, department) => total + (department.projects || 0),
=======
        (total, department) => total + department.lecturers,
>>>>>>> afe8e1ea225358afa79b48ab017aa68fe5c97ce9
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
<<<<<<< HEAD
            description: department.description || "",
=======
>>>>>>> afe8e1ea225358afa79b48ab017aa68fe5c97ce9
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
<<<<<<< HEAD
=======

>>>>>>> afe8e1ea225358afa79b48ab017aa68fe5c97ce9
        setForm((previous) => ({
            ...previous,
            [name]: value,
        }));
    };

<<<<<<< HEAD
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
=======
    const handleSubmit = (event) => {
        event.preventDefault();

        if (!form.name.trim() || !form.code.trim() || !form.head.trim()) {
            alert("Please fill in all required fields.");
            return;
        }

        const duplicateCode = departments.some(
            (department) =>
                department.code.toLowerCase() === form.code.trim().toLowerCase() &&
                department.id !== editingDepartment?.id
        );

        if (duplicateCode) {
            alert("Department code already exists.");
            return;
        }

        if (editingDepartment) {
            setDepartments((previous) =>
                previous.map((department) =>
                    department.id === editingDepartment.id
                        ? {
                              ...department,
                              name: form.name.trim(),
                              code: form.code.trim().toUpperCase(),
                              head: form.head.trim(),
                              status: form.status,
                          }
                        : department
                )
            );
        } else {
            const newDepartment = {
                id: `DEP${String(Date.now()).slice(-4)}`,
                name: form.name.trim(),
                code: form.code.trim().toUpperCase(),
                head: form.head.trim(),
                students: 0,
                lecturers: 0,
                projects: 0,
                status: form.status,
            };

            setDepartments((previous) => [...previous, newDepartment]);
        }

        closeModal();
    };

    const handleDelete = (department) => {
>>>>>>> afe8e1ea225358afa79b48ab017aa68fe5c97ce9
        const confirmed = window.confirm(
            `Are you sure you want to delete ${department.name}?`
        );

<<<<<<< HEAD
        if (!confirmed) return;

        try {
            await departmentApi.deleteDepartment(department.id);
            loadDepartments();
        } catch (err) {
            alert(err.response?.data?.message || "Failed to delete department.");
=======
        if (confirmed) {
            setDepartments((previous) =>
                previous.filter((item) => item.id !== department.id)
            );
>>>>>>> afe8e1ea225358afa79b48ab017aa68fe5c97ce9
        }
    };

    return (
        <div className="adp-page">
            <div className="adp-header">
                <div>
                    <h1>Department Management</h1>
<<<<<<< HEAD
                    <p>Manage university academic departments, faculty leaders, and enrolled quotas.</p>
                </div>
                <button
                    className="adp-primary-btn"
                    type="button"
                    onClick={openAddModal}
                >
=======
                    <p>Manage university departments and their information.</p>
                </div>

                <button className="adp-primary-btn" onClick={openAddModal}>
>>>>>>> afe8e1ea225358afa79b48ab017aa68fe5c97ce9
                    + Add Department
                </button>
            </div>

<<<<<<< HEAD
            {error && (
                <div style={{ padding: "12px 16px", background: "#fee2e2", color: "#b91c1c", borderRadius: "8px", marginBottom: "20px" }}>
                    {error}
                </div>
            )}

            <div className="adp-stats">
                <div className="adp-stat-card">
                    <div className="adp-stat-icon blue">⌂</div>
=======
            <div className="adp-stats">
                <div className="adp-stat-card">
                    <div className="adp-stat-icon blue">🏢</div>
>>>>>>> afe8e1ea225358afa79b48ab017aa68fe5c97ce9
                    <div>
                        <p>Total Departments</p>
                        <h2>{departments.length}</h2>
                    </div>
                </div>

                <div className="adp-stat-card">
<<<<<<< HEAD
                    <div className="adp-stat-icon green">♙</div>
                    <div>
                        <p>Enrolled Students</p>
                        <h2>{totalStudents}</h2>
=======
                    <div className="adp-stat-icon green">🎓</div>
                    <div>
                        <p>Total Students</p>
                        <h2>{totalStudents.toLocaleString()}</h2>
>>>>>>> afe8e1ea225358afa79b48ab017aa68fe5c97ce9
                    </div>
                </div>

                <div className="adp-stat-card">
<<<<<<< HEAD
                    <div className="adp-stat-icon purple">♟</div>
                    <div>
                        <p>Faculty Lecturers</p>
                        <h2>{totalLecturers}</h2>
=======
                    <div className="adp-stat-icon purple">👨‍🏫</div>
                    <div>
                        <p>Total Lecturers</p>
                        <h2>{totalLecturers.toLocaleString()}</h2>
>>>>>>> afe8e1ea225358afa79b48ab017aa68fe5c97ce9
                    </div>
                </div>

                <div className="adp-stat-card">
<<<<<<< HEAD
                    <div className="adp-stat-icon orange">▣</div>
                    <div>
                        <p>Active Capstone Projects</p>
                        <h2>{totalProjects}</h2>
=======
                    <div className="adp-stat-icon orange">✓</div>
                    <div>
                        <p>Active Departments</p>
                        <h2>
                            {departments.filter(
                                (department) => department.status === "Active"
                            ).length}
                        </h2>
>>>>>>> afe8e1ea225358afa79b48ab017aa68fe5c97ce9
                    </div>
                </div>
            </div>

            <div className="adp-content">
                <div className="adp-toolbar">
                    <div className="adp-search">
<<<<<<< HEAD
                        <span>🔍</span>
                        <input
                            type="text"
                            placeholder="Search departments by name, code or head..."
                            value={search}
                            onChange={(e) => setSearch(e.target.value)}
=======
                        <span>⌕</span>
                        <input
                            type="text"
                            placeholder="Search department, code or head..."
                            value={search}
                            onChange={(event) => setSearch(event.target.value)}
>>>>>>> afe8e1ea225358afa79b48ab017aa68fe5c97ce9
                        />
                    </div>

                    <select
                        value={statusFilter}
<<<<<<< HEAD
                        onChange={(e) => setStatusFilter(e.target.value)}
=======
                        onChange={(event) => setStatusFilter(event.target.value)}
>>>>>>> afe8e1ea225358afa79b48ab017aa68fe5c97ce9
                    >
                        <option value="All">All Status</option>
                        <option value="Active">Active</option>
                        <option value="Inactive">Inactive</option>
                    </select>
                </div>

<<<<<<< HEAD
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
=======
                <div className="adp-table-wrapper">
                    <table className="adp-table">
                        <thead>
                            <tr>
                                <th>Department</th>
                                <th>Head of Department</th>
                                <th>Students</th>
                                <th>Lecturers</th>
                                <th>Projects</th>
                                <th>Status</th>
                                <th>Actions</th>
                            </tr>
                        </thead>

                        <tbody>
                            {filteredDepartments.map((department) => (
                                <tr key={department.id}>
                                    <td>
                                        <div className="adp-department-info">
                                            <div className="adp-department-icon">
                                                {department.code.slice(0, 2)}
                                            </div>
                                            <div>
                                                <strong>{department.name}</strong>
                                                <span>{department.code} · {department.id}</span>
                                            </div>
                                        </div>
                                    </td>

                                    <td>{department.head}</td>
                                    <td>{department.students}</td>
                                    <td>{department.lecturers}</td>
                                    <td>{department.projects}</td>

                                    <td>
                                        <span
                                            className={`adp-status ${
                                                department.status === "Active"
                                                    ? "active"
                                                    : "inactive"
                                            }`}
                                        >
                                            {department.status}
                                        </span>
                                    </td>

                                    <td>
                                        <div className="adp-actions">
                                            <button
                                                className="adp-edit-btn"
                                                onClick={() => openEditModal(department)}
                                            >
                                                Edit
                                            </button>

                                            <button
                                                className="adp-delete-btn"
                                                onClick={() => handleDelete(department)}
                                            >
                                                Delete
                                            </button>
                                        </div>
                                    </td>
                                </tr>
                            ))}

                            {filteredDepartments.length === 0 && (
                                <tr>
                                    <td colSpan="7" className="adp-empty">
                                        No departments found.
                                    </td>
                                </tr>
                            )}
                        </tbody>
                    </table>
                </div>

                <div className="adp-table-footer">
                    Showing {filteredDepartments.length} of {departments.length} departments
                </div>
            </div>

            {showModal && (
                <div className="adp-modal-overlay" onClick={closeModal}>
                    <div
                        className="adp-modal"
                        onClick={(event) => event.stopPropagation()}
                    >
                        <div className="adp-modal-header">
                            <div>
                                <h2>
                                    {editingDepartment
                                        ? "Edit Department"
                                        : "Add New Department"}
                                </h2>
                                <p>Enter the department information below.</p>
                            </div>

                            <button
                                className="adp-close-btn"
                                onClick={closeModal}
                            >
                                ×
                            </button>
                        </div>

                        <form onSubmit={handleSubmit}>
>>>>>>> afe8e1ea225358afa79b48ab017aa68fe5c97ce9
                            <div className="adp-form-group">
                                <label>Department Name *</label>
                                <input
                                    type="text"
                                    name="name"
<<<<<<< HEAD
                                    placeholder="e.g. Computer Science"
                                    value={form.name}
                                    onChange={handleChange}
=======
                                    value={form.name}
                                    onChange={handleChange}
                                    placeholder="e.g. Computer Science"
>>>>>>> afe8e1ea225358afa79b48ab017aa68fe5c97ce9
                                    required
                                />
                            </div>

<<<<<<< HEAD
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
=======
                            <div className="adp-form-group">
                                <label>Department Code *</label>
                                <input
                                    type="text"
                                    name="code"
                                    value={form.code}
                                    onChange={handleChange}
                                    placeholder="e.g. CS"
                                    required
                                />
                            </div>

                            <div className="adp-form-group">
                                <label>Head of Department *</label>
                                <input
                                    type="text"
                                    name="head"
                                    value={form.head}
                                    onChange={handleChange}
                                    placeholder="Enter lecturer name"
                                    required
>>>>>>> afe8e1ea225358afa79b48ab017aa68fe5c97ce9
                                />
                            </div>

                            <div className="adp-form-group">
<<<<<<< HEAD
                                <label>Description</label>
                                <textarea
                                    name="description"
                                    placeholder="Faculty introduction and responsibilities..."
                                    value={form.description}
                                    onChange={handleChange}
                                    rows={3}
                                    style={{ width: "100%", padding: "10px", border: "1px solid #cbd5e1", borderRadius: "6px", boxSizing: "border-box" }}
                                />
=======
                                <label>Status</label>
                                <select
                                    name="status"
                                    value={form.status}
                                    onChange={handleChange}
                                >
                                    <option value="Active">Active</option>
                                    <option value="Inactive">Inactive</option>
                                </select>
>>>>>>> afe8e1ea225358afa79b48ab017aa68fe5c97ce9
                            </div>

                            <div className="adp-modal-actions">
                                <button
                                    type="button"
<<<<<<< HEAD
                                    className="adp-btn-secondary"
=======
                                    className="adp-cancel-btn"
>>>>>>> afe8e1ea225358afa79b48ab017aa68fe5c97ce9
                                    onClick={closeModal}
                                >
                                    Cancel
                                </button>
<<<<<<< HEAD
                                <button
                                    type="submit"
                                    className="adp-btn-primary"
                                    disabled={submitting}
                                >
                                    {submitting ? "Saving..." : editingDepartment ? "Update Department" : "Create Department"}
=======

                                <button
                                    type="submit"
                                    className="adp-primary-btn"
                                >
                                    {editingDepartment
                                        ? "Save Changes"
                                        : "Add Department"}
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
<<<<<<< HEAD
=======

export default Departments;
>>>>>>> afe8e1ea225358afa79b48ab017aa68fe5c97ce9
