<<<<<<< HEAD
import { useMemo, useState, useEffect } from "react";
import { adminApi } from "../../../services/api";
import "./users.css";

const fallbackUsers = [
=======

import { useMemo, useState } from "react";
import "./users.css";

const initialUsers = [
>>>>>>> afe8e1ea225358afa79b48ab017aa68fe5c97ce9
    {
        id: "STU001",
        name: "Nguyen Van A",
        email: "nguyenvana@student.eiu.edu.vn",
        role: "Student",
        department: "Computer Science",
        status: "Active",
    },
    {
<<<<<<< HEAD
=======
        id: "STU002",
        name: "Pham Thi D",
        email: "phamthid@student.eiu.edu.vn",
        role: "Student",
        department: "Computer Science",
        status: "Active",
    },
    {
        id: "STU003",
        name: "Hoang Van G",
        email: "hoangvang@student.eiu.edu.vn",
        role: "Student",
        department: "Electrical Engineering",
        status: "Inactive",
    },
    {
>>>>>>> afe8e1ea225358afa79b48ab017aa68fe5c97ce9
        id: "LEC001",
        name: "Nguyen Van B",
        email: "nguyenvanb@eiu.edu.vn",
        role: "Lecturer",
        department: "Computer Science",
        status: "Active",
    },
    {
<<<<<<< HEAD
=======
        id: "LEC002",
        name: "Tran Thi C",
        email: "tranthic@eiu.edu.vn",
        role: "Lecturer",
        department: "Electrical Engineering",
        status: "Active",
    },
    {
>>>>>>> afe8e1ea225358afa79b48ab017aa68fe5c97ce9
        id: "ADM001",
        name: "Administrator",
        email: "admin@eiu.edu.vn",
        role: "Admin",
        department: "Administration",
        status: "Active",
    },
];

const emptyForm = {
    name: "",
    email: "",
    role: "Student",
    department: "Computer Science",
    status: "Active",
};

function AdminUsers() {
<<<<<<< HEAD
    const [users, setUsers] = useState([]);
    const [loading, setLoading] = useState(true);
=======
    const [users, setUsers] = useState(initialUsers);
>>>>>>> afe8e1ea225358afa79b48ab017aa68fe5c97ce9
    const [search, setSearch] = useState("");
    const [roleFilter, setRoleFilter] = useState("All");
    const [statusFilter, setStatusFilter] = useState("All");
    const [showModal, setShowModal] = useState(false);
    const [editingUser, setEditingUser] = useState(null);
    const [formData, setFormData] = useState(emptyForm);
    const [formError, setFormError] = useState("");

<<<<<<< HEAD
    const loadUsers = async () => {
        setLoading(true);
        try {
            const params = {};
            if (roleFilter !== "All") params.role = roleFilter;
            if (search.trim()) params.search = search.trim();

            const res = await adminApi.getUsers(params);
            const data = res.data?.data || res.data || [];
            if (Array.isArray(data) && data.length > 0) {
                setUsers(
                    data.map((u) => ({
                        id: u.id,
                        name: u.fullName,
                        email: u.email,
                        role: u.role,
                        department: u.department || "Computer Science",
                        status: u.isActive ? "Active" : "Inactive",
                    }))
                );
            } else {
                setUsers(fallbackUsers);
            }
        } catch (err) {
            console.warn("Could not fetch users from backend, fallback:", err.message);
            setUsers(fallbackUsers);
        } finally {
            setLoading(false);
        }
    };

    useEffect(() => {
        loadUsers();
        // eslint-disable-next-line react-hooks/exhaustive-deps
    }, [roleFilter]);

=======
>>>>>>> afe8e1ea225358afa79b48ab017aa68fe5c97ce9
    const filteredUsers = useMemo(() => {
        return users.filter((user) => {
            const keyword = search.toLowerCase();

            const matchesSearch =
                user.name.toLowerCase().includes(keyword) ||
                user.email.toLowerCase().includes(keyword) ||
<<<<<<< HEAD
                String(user.id).toLowerCase().includes(keyword);
=======
                user.id.toLowerCase().includes(keyword);
>>>>>>> afe8e1ea225358afa79b48ab017aa68fe5c97ce9

            const matchesRole =
                roleFilter === "All" || user.role === roleFilter;

            const matchesStatus =
                statusFilter === "All" || user.status === statusFilter;

            return matchesSearch && matchesRole && matchesStatus;
        });
    }, [users, search, roleFilter, statusFilter]);

    const totalStudents = users.filter(
        (user) => user.role === "Student"
    ).length;

    const totalLecturers = users.filter(
        (user) => user.role === "Lecturer"
    ).length;

    const totalAdmins = users.filter(
        (user) => user.role === "Admin"
    ).length;

    const activeUsers = users.filter(
        (user) => user.status === "Active"
    ).length;

    const openAddModal = () => {
        setEditingUser(null);
        setFormData(emptyForm);
        setFormError("");
        setShowModal(true);
    };

    const openEditModal = (user) => {
        setEditingUser(user);
        setFormData({
            name: user.name,
            email: user.email,
            role: user.role,
            department: user.department,
            status: user.status,
        });
        setFormError("");
        setShowModal(true);
    };

    const closeModal = () => {
        setShowModal(false);
        setEditingUser(null);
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

<<<<<<< HEAD
    const handleSubmit = async (event) => {
=======
    const handleSubmit = (event) => {
>>>>>>> afe8e1ea225358afa79b48ab017aa68fe5c97ce9
        event.preventDefault();

        const name = formData.name.trim();
        const email = formData.email.trim().toLowerCase();

        if (!name || !email) {
            setFormError("Please fill in all required fields.");
            return;
        }

<<<<<<< HEAD
        try {
            if (editingUser) {
                await adminApi.updateUser(editingUser.id, {
                    fullName: name,
                    email: email,
                    role: formData.role,
                    department: formData.department,
                    isActive: formData.status === "Active",
                });
            } else {
                await adminApi.createUser({
                    fullName: name,
                    email: email,
                    role: formData.role,
                    department: formData.department,
                    isActive: formData.status === "Active",
                    password: "User@12345",
                });
            }
            await loadUsers();
            closeModal();
        } catch (err) {
            const msg = err.response?.data?.message || err.message || "Failed to save user.";
            setFormError(msg);
        }
    };

    const toggleUserStatus = async (userId) => {
        try {
            await adminApi.toggleUserStatus(userId);
            setUsers((prev) =>
                prev.map((u) =>
                    u.id === userId
                        ? { ...u, status: u.status === "Active" ? "Inactive" : "Active" }
                        : u
                )
            );
        } catch {
            // Local fallback toggle
            setUsers((previous) =>
                previous.map((user) =>
                    user.id === userId
                        ? {
                              ...user,
                              status:
                                  user.status === "Active" ? "Inactive" : "Active",
                          }
                        : user
                )
            );
        }
    };

    const deleteUser = async (userId) => {
=======
        const emailExists = users.some(
            (user) =>
                user.email.toLowerCase() === email &&
                user.id !== editingUser?.id
        );

        if (emailExists) {
            setFormError("This email is already registered.");
            return;
        }

        if (editingUser) {
            setUsers((previous) =>
                previous.map((user) =>
                    user.id === editingUser.id
                        ? { ...user, ...formData, name, email }
                        : user
                )
            );
        } else {
            const prefix =
                formData.role === "Student"
                    ? "STU"
                    : formData.role === "Lecturer"
                      ? "LEC"
                      : "ADM";

            const nextNumber =
                users.filter((user) => user.role === formData.role).length + 1;

            const newUser = {
                id: `${prefix}${String(nextNumber).padStart(3, "0")}`,
                ...formData,
                name,
                email,
            };

            setUsers((previous) => [newUser, ...previous]);
        }

        closeModal();
    };

    const toggleUserStatus = (userId) => {
        setUsers((previous) =>
            previous.map((user) =>
                user.id === userId
                    ? {
                          ...user,
                          status:
                              user.status === "Active" ? "Inactive" : "Active",
                      }
                    : user
            )
        );
    };

    const deleteUser = (userId) => {
>>>>>>> afe8e1ea225358afa79b48ab017aa68fe5c97ce9
        const confirmed = window.confirm(
            "Are you sure you want to delete this user?"
        );

        if (!confirmed) return;

<<<<<<< HEAD
        try {
            await adminApi.deleteUser(userId);
            setUsers((previous) => previous.filter((user) => user.id !== userId));
        } catch {
            setUsers((previous) => previous.filter((user) => user.id !== userId));
        }
=======
        setUsers((previous) =>
            previous.filter((user) => user.id !== userId)
        );
>>>>>>> afe8e1ea225358afa79b48ab017aa68fe5c97ce9
    };

    return (
        <div className="admin-users">
            <div className="au-page-header">
                <div>
                    <h1>User Management</h1>
                    <p>Manage student, lecturer and administrator accounts.</p>
                </div>

                <button className="au-add-button" onClick={openAddModal}>
                    + Add New User
                </button>
            </div>

            <div className="au-stat-grid">
                <div className="au-stat-card">
                    <span className="au-stat-icon blue">♙</span>
                    <div>
                        <p>Total Students</p>
                        <h2>{totalStudents}</h2>
                    </div>
                </div>

                <div className="au-stat-card">
                    <span className="au-stat-icon purple">♟</span>
                    <div>
                        <p>Total Lecturers</p>
                        <h2>{totalLecturers}</h2>
                    </div>
                </div>

                <div className="au-stat-card">
                    <span className="au-stat-icon orange">⚙</span>
                    <div>
                        <p>Total Admins</p>
                        <h2>{totalAdmins}</h2>
                    </div>
                </div>

                <div className="au-stat-card">
                    <span className="au-stat-icon green">✓</span>
                    <div>
                        <p>Active Users</p>
                        <h2>{activeUsers}</h2>
                    </div>
                </div>
            </div>

            <div className="au-table-card">
                <div className="au-toolbar">
                    <div className="au-search">
                        <span>⌕</span>
                        <input
                            type="text"
                            placeholder="Search by name, email or ID..."
                            value={search}
                            onChange={(event) => setSearch(event.target.value)}
                        />
                    </div>

                    <div className="au-filters">
                        <select
                            value={roleFilter}
                            onChange={(event) => setRoleFilter(event.target.value)}
                        >
                            <option value="All">All Roles</option>
                            <option value="Student">Student</option>
                            <option value="Lecturer">Lecturer</option>
                            <option value="Admin">Admin</option>
                        </select>

                        <select
                            value={statusFilter}
                            onChange={(event) =>
                                setStatusFilter(event.target.value)
                            }
                        >
                            <option value="All">All Status</option>
                            <option value="Active">Active</option>
                            <option value="Inactive">Inactive</option>
                        </select>
                    </div>
                </div>

                <div className="au-table-heading">
                    <div>
                        <h2>All Users</h2>
<<<<<<< HEAD
                        <p>{loading ? "Loading..." : `${filteredUsers.length} users found`}</p>
=======
                        <p>{filteredUsers.length} users found</p>
>>>>>>> afe8e1ea225358afa79b48ab017aa68fe5c97ce9
                    </div>
                </div>

                <div className="au-table-wrapper">
                    <table className="au-table">
                        <thead>
                            <tr>
                                <th>User</th>
                                <th>User ID</th>
                                <th>Role</th>
                                <th>Department</th>
                                <th>Status</th>
                                <th>Actions</th>
                            </tr>
                        </thead>

                        <tbody>
                            {filteredUsers.map((user) => (
                                <tr key={user.id}>
                                    <td>
                                        <div className="au-user-cell">
                                            <div className="au-avatar">
                                                {user.name
                                                    .split(" ")
                                                    .map((part) => part[0])
                                                    .slice(-2)
                                                    .join("")
                                                    .toUpperCase()}
                                            </div>
                                            <div>
                                                <strong>{user.name}</strong>
                                                <span>{user.email}</span>
                                            </div>
                                        </div>
                                    </td>

<<<<<<< HEAD
                                    <td>{String(user.id).slice(0, 8)}</td>
=======
                                    <td>{user.id}</td>
>>>>>>> afe8e1ea225358afa79b48ab017aa68fe5c97ce9

                                    <td>
                                        <span
                                            className={`au-role ${user.role.toLowerCase()}`}
                                        >
                                            {user.role}
                                        </span>
                                    </td>

                                    <td>{user.department}</td>

                                    <td>
                                        <span
                                            className={`au-status ${user.status.toLowerCase()}`}
                                        >
                                            <i />
                                            {user.status}
                                        </span>
                                    </td>

                                    <td>
                                        <div className="au-actions">
                                            <button
                                                className="edit"
                                                title="Edit user"
                                                onClick={() => openEditModal(user)}
                                            >
                                                ✎
                                            </button>

                                            <button
                                                className="toggle"
                                                title={
                                                    user.status === "Active"
                                                        ? "Deactivate user"
                                                        : "Activate user"
                                                }
                                                onClick={() =>
                                                    toggleUserStatus(user.id)
                                                }
                                            >
                                                {user.status === "Active"
                                                    ? "⊘"
                                                    : "✓"}
                                            </button>

                                            <button
                                                className="delete"
                                                title="Delete user"
                                                onClick={() => deleteUser(user.id)}
                                            >
                                                ×
                                            </button>
                                        </div>
                                    </td>
                                </tr>
                            ))}

                            {filteredUsers.length === 0 && (
                                <tr>
                                    <td colSpan="6" className="au-empty">
                                        No users found.
                                    </td>
                                </tr>
                            )}
                        </tbody>
                    </table>
                </div>
            </div>

            {showModal && (
                <div className="au-modal-overlay" onMouseDown={closeModal}>
                    <div
                        className="au-modal"
                        onMouseDown={(event) => event.stopPropagation()}
                    >
                        <div className="au-modal-header">
                            <div>
                                <h2>
                                    {editingUser ? "Edit User" : "Add New User"}
                                </h2>
                                <p>
                                    {editingUser
                                        ? "Update the account information."
                                        : "Enter information to create a new account."}
                                </p>
                            </div>

                            <button
                                className="au-close-button"
                                onClick={closeModal}
                                type="button"
                            >
                                ×
                            </button>
                        </div>

                        <form onSubmit={handleSubmit}>
                            <div className="au-form-group">
                                <label>Full Name *</label>
                                <input
                                    type="text"
                                    name="name"
                                    value={formData.name}
                                    onChange={handleInputChange}
                                    placeholder="Enter full name"
<<<<<<< HEAD
                                    required
=======
>>>>>>> afe8e1ea225358afa79b48ab017aa68fe5c97ce9
                                />
                            </div>

                            <div className="au-form-group">
                                <label>Email Address *</label>
                                <input
                                    type="email"
                                    name="email"
                                    value={formData.email}
                                    onChange={handleInputChange}
                                    placeholder="Enter email address"
<<<<<<< HEAD
                                    required
=======
>>>>>>> afe8e1ea225358afa79b48ab017aa68fe5c97ce9
                                />
                            </div>

                            <div className="au-form-row">
                                <div className="au-form-group">
                                    <label>Role</label>
                                    <select
                                        name="role"
                                        value={formData.role}
                                        onChange={handleInputChange}
                                    >
                                        <option value="Student">Student</option>
                                        <option value="Lecturer">Lecturer</option>
                                        <option value="Admin">Admin</option>
                                    </select>
                                </div>

                                <div className="au-form-group">
                                    <label>Status</label>
                                    <select
                                        name="status"
                                        value={formData.status}
                                        onChange={handleInputChange}
                                    >
                                        <option value="Active">Active</option>
                                        <option value="Inactive">Inactive</option>
                                    </select>
                                </div>
                            </div>

                            <div className="au-form-group">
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
                                    <option value="Administration">
                                        Administration
                                    </option>
                                </select>
                            </div>

                            {formError && (
                                <p className="au-form-error">{formError}</p>
                            )}

                            <div className="au-modal-actions">
                                <button
                                    type="button"
                                    className="au-cancel-button"
                                    onClick={closeModal}
                                >
                                    Cancel
                                </button>

                                <button type="submit" className="au-save-button">
                                    {editingUser ? "Save Changes" : "Create User"}
                                </button>
                            </div>
                        </form>
                    </div>
                </div>
            )}
        </div>
    );
}

export default AdminUsers;
