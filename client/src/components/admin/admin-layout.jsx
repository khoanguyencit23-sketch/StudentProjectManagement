import { Link, NavLink, Outlet, useNavigate } from "react-router-dom";
<<<<<<< HEAD
import { authApi } from "../../services/api";
=======
>>>>>>> afe8e1ea225358afa79b48ab017aa68fe5c97ce9
import "./admin-layout.css";

function AdminLayout() {
    const navigate = useNavigate();
<<<<<<< HEAD
    const user = JSON.parse(localStorage.getItem("user") || "{}");
    const displayName = user.fullName || "Administrator";
    const initial = displayName.charAt(0).toUpperCase();

    const handleLogout = async () => {
        try {
            await authApi.logout();
        } catch {
            // Ignore API logout error
        }
        localStorage.removeItem("accessToken");
        localStorage.removeItem("refreshToken");
        localStorage.removeItem("user");
        navigate("/login");
    };
=======
>>>>>>> afe8e1ea225358afa79b48ab017aa68fe5c97ce9

    const menuItems = [
        { path: "/admin/dashboard", icon: "▦", label: "Dashboard" },
        { path: "/admin/users", icon: "♙", label: "User Management" },
        { path: "/admin/topics", icon: "▤", label: "Topic Management" },
        { path: "/admin/projects", icon: "▣", label: "Project Management" },
        { path: "/admin/departments", icon: "⌂", label: "Departments" },
        { path: "/admin/settings", icon: "⚙", label: "System Settings" },
    ];

    return (
        <div className="admin-layout">
            <aside className="admin-sidebar">
                <div className="admin-brand">
                    <div>
                        <Link to="/" className="admin-logo">
<<<<<<< HEAD
                            <span>C.P.M.S</span><br />
                            <span>Admin Portal</span>
=======
                            <span>C.P.M.S</span><br></br>
                        <span>Admin Portal</span>
>>>>>>> afe8e1ea225358afa79b48ab017aa68fe5c97ce9
                        </Link>
                    </div>
                </div>

                <div className="admin-sidebar-label">MAIN MENU</div>

                <nav className="admin-nav">
                    {menuItems.map((item) => (
                        <NavLink
                            key={item.path}
                            to={item.path}
                            className={({ isActive }) =>
                                isActive ? "admin-nav-link active" : "admin-nav-link"
                            }
                        >
                            <span className="admin-nav-icon">{item.icon}</span>
                            <span>{item.label}</span>
                        </NavLink>
                    ))}
                </nav>

                <div className="admin-sidebar-bottom">
                    <button
                        className="admin-home-link"
                        onClick={() => navigate("/")}
                    >
                        <span>←</span>
                        Back to Homepage
                    </button>

<<<<<<< HEAD
                    <div className="admin-account" style={{ display: "flex", justifyContent: "space-between", alignItems: "center" }}>
                        <div style={{ display: "flex", alignItems: "center", gap: "10px" }}>
                            <div className="admin-account-avatar">{initial}</div>
                            <div>
                                <strong>{displayName}</strong>
                                <span>{user.role || "Admin"}</span>
                            </div>
                        </div>
                    </div>

                    <button
                        onClick={handleLogout}
                        style={{
                            background: "transparent",
                            border: "none",
                            color: "#ef4444",
                            cursor: "pointer",
                            fontSize: "13px",
                            padding: "8px 0",
                            display: "flex",
                            alignItems: "center",
                            gap: "8px",
                            marginTop: "8px"
                        }}
                    >
                        <span>🚪</span> Log out
                    </button>
=======
                    <div className="admin-account">
                        <div className="admin-account-avatar">AD</div>
                        <div>
                            <strong>Administrator</strong>
                            <span>System Admin</span>
                        </div>
                    </div>
>>>>>>> afe8e1ea225358afa79b48ab017aa68fe5c97ce9
                </div>
            </aside>

            <main className="admin-main">
                <header className="admin-topbar">
                    <div>
                        <h3>Admin Workspace</h3>
                        <p>Manage your CPMS platform</p>
                    </div>

<<<<<<< HEAD
                    <div className="admin-topbar-right" style={{ display: "flex", alignItems: "center", gap: "15px" }}>
                        <div className="admin-topbar-user">
                            <div className="admin-account-avatar">{initial}</div>
                            <div>
                                <strong>{displayName}</strong>
                                <span>{user.role || "Admin"}</span>
                            </div>
                        </div>

                        <button
                            onClick={handleLogout}
                            title="Log out"
                            style={{
                                background: "#fee2e2",
                                color: "#b91c1c",
                                border: "1px solid #fecaca",
                                borderRadius: "6px",
                                padding: "6px 12px",
                                cursor: "pointer",
                                fontSize: "12px",
                                fontWeight: "600"
                            }}
                        >
                            Log out
                        </button>
=======
                    <div className="admin-topbar-right">
                        <button
                            className="admin-notification"
                            aria-label="Notifications"
                        >
                            ♧
                            <span />
                        </button>

                        <div className="admin-topbar-user">
                            <div className="admin-account-avatar">AD</div>
                            <div>
                                <strong>Administrator</strong>
                                <span>Admin</span>
                            </div>
                        </div>
>>>>>>> afe8e1ea225358afa79b48ab017aa68fe5c97ce9
                    </div>
                </header>

                <section className="admin-content">
                    <Outlet />
                </section>
            </main>
        </div>
    );
}

export default AdminLayout;
