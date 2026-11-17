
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

const emptyForm = {
    name: "",
    code: "",
    head: "",
    status: "Active",
};

function Departments() {
    const [departments, setDepartments] = useState(initialDepartments);
    const [search, setSearch] = useState("");
    const [statusFilter, setStatusFilter] = useState("All");
    const [showModal, setShowModal] = useState(false);
    const [editingDepartment, setEditingDepartment] = useState(null);
    const [form, setForm] = useState(emptyForm);

    const filteredDepartments = useMemo(() => {
        return departments.filter((department) => {
            const keyword = search.toLowerCase();

            const matchesSearch =
                department.name.toLowerCase().includes(keyword) ||
                department.code.toLowerCase().includes(keyword) ||
                department.head.toLowerCase().includes(keyword);

            const matchesStatus =
                statusFilter === "All" ||
                department.status === statusFilter;

            return matchesSearch && matchesStatus;
        });
    }, [departments, search, statusFilter]);

    const totalStudents = departments.reduce(
        (total, department) => total + department.students,
        0
    );

    const totalLecturers = departments.reduce(
        (total, department) => total + department.lecturers,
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
        const confirmed = window.confirm(
            `Are you sure you want to delete ${department.name}?`
        );

        if (confirmed) {
            setDepartments((previous) =>
                previous.filter((item) => item.id !== department.id)
            );
        }
    };

    return (
        <div className="adp-page">
            <div className="adp-header">
                <div>
                    <h1>Department Management</h1>
                    <p>Manage university departments and their information.</p>
                </div>

                <button className="adp-primary-btn" onClick={openAddModal}>
                    + Add Department
                </button>
            </div>

            <div className="adp-stats">
                <div className="adp-stat-card">
                    <div className="adp-stat-icon blue">🏢</div>
                    <div>
                        <p>Total Departments</p>
                        <h2>{departments.length}</h2>
                    </div>
                </div>

                <div className="adp-stat-card">
                    <div className="adp-stat-icon green">🎓</div>
                    <div>
                        <p>Total Students</p>
                        <h2>{totalStudents.toLocaleString()}</h2>
                    </div>
                </div>

                <div className="adp-stat-card">
                    <div className="adp-stat-icon purple">👨‍🏫</div>
                    <div>
                        <p>Total Lecturers</p>
                        <h2>{totalLecturers.toLocaleString()}</h2>
                    </div>
                </div>

                <div className="adp-stat-card">
                    <div className="adp-stat-icon orange">✓</div>
                    <div>
                        <p>Active Departments</p>
                        <h2>
                            {departments.filter(
                                (department) => department.status === "Active"
                            ).length}
                        </h2>
                    </div>
                </div>
            </div>

            <div className="adp-content">
                <div className="adp-toolbar">
                    <div className="adp-search">
                        <span>⌕</span>
                        <input
                            type="text"
                            placeholder="Search department, code or head..."
                            value={search}
                            onChange={(event) => setSearch(event.target.value)}
                        />
                    </div>

                    <select
                        value={statusFilter}
                        onChange={(event) => setStatusFilter(event.target.value)}
                    >
                        <option value="All">All Status</option>
                        <option value="Active">Active</option>
                        <option value="Inactive">Inactive</option>
                    </select>
                </div>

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
                            <div className="adp-form-group">
                                <label>Department Name *</label>
                                <input
                                    type="text"
                                    name="name"
                                    value={form.name}
                                    onChange={handleChange}
                                    placeholder="e.g. Computer Science"
                                    required
                                />
                            </div>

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

                            <div className="adp-modal-actions">
                                <button
                                    type="button"
                                    className="adp-cancel-btn"
                                    onClick={closeModal}
                                >
                                    Cancel
                                </button>

                                <button
                                    type="submit"
                                    className="adp-primary-btn"
                                >
                                    {editingDepartment
                                        ? "Save Changes"
                                        : "Add Department"}
                                </button>
                            </div>
                        </form>
                    </div>
                </div>
            )}
        </div>
    );
}

export default Departments;
