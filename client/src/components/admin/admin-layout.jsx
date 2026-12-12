import { Link, NavLink, Outlet, useNavigate } from "react-router-dom";
import { authApi } from "../../services/api";
import "./admin-layout.css";

function AdminLayout() {
    const navigate = useNavigate();
    const user = JSON.parse(localStorage.getItem("user") || "{}");
    const displayName = user.fullName || "Academic Staff Affair";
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

    const menuItems = [
        { path: "/admin/dashboard", icon: "▦", label: "Dashboard" },
        { path: "/admin/reports", icon: "📊", label: "Statistics & Reports" },
        { path: "/admin/users", icon: "♙", label: "User Management" },
        { path: "/admin/accounts/pending", icon: "✓", label: "Pending Approvals" },
        { path: "/admin/topics", icon: "▤", label: "Topic Management" },
        { path: "/admin/proposals", icon: "✓", label: "Proposals & Categories" },
        { path: "/admin/registrations", icon: "⇢", label: "Topic Registrations" },
        { path: "/admin/defense", icon: "📅", label: "Defense Schedule & Results" },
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
                            <span>C.P.M.S</span><br />
                            <span>Academic Staff Affair Portal</span>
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

                    <div className="admin-account" style={{ display: "flex", justifyContent: "space-between", alignItems: "center" }}>
                        <div style={{ display: "flex", alignItems: "center", gap: "10px" }}>
                            <div className="admin-account-avatar">{initial}</div>
                            <div>
                                <strong>{displayName}</strong>
                                <span>{user.role || "Academic Staff Affair"}</span>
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
                </div>
            </aside>

            <main className="admin-main">
                <header className="admin-topbar">
                    <div>
                        <h3>Academic Staff Affair Workspace</h3>
                        <p>Manage your CPMS platform</p>
                    </div>

                    <div className="admin-topbar-right" style={{ display: "flex", alignItems: "center", gap: "15px" }}>
                        <div className="admin-topbar-user">
                            <div className="admin-account-avatar">{initial}</div>
                            <div>
                                <strong>{displayName}</strong>
                                <span>{user.role || "Academic Staff Affair"}</span>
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
