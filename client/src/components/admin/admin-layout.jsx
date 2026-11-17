import { Link, NavLink, Outlet, useNavigate } from "react-router-dom";
import "./admin-layout.css";

function AdminLayout() {
    const navigate = useNavigate();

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
                            <span>C.P.M.S</span><br></br>
                        <span>Admin Portal</span>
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

                    <div className="admin-account">
                        <div className="admin-account-avatar">AD</div>
                        <div>
                            <strong>Administrator</strong>
                            <span>System Admin</span>
                        </div>
                    </div>
                </div>
            </aside>

            <main className="admin-main">
                <header className="admin-topbar">
                    <div>
                        <h3>Admin Workspace</h3>
                        <p>Manage your CPMS platform</p>
                    </div>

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
