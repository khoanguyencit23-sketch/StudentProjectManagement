<<<<<<< HEAD
import { Link, NavLink, Outlet, useNavigate } from "react-router-dom";
import { authApi } from "../../services/api";
import "./dashboard-layout.css";

function DashboardLayout() {
    const navigate = useNavigate();
    const user = JSON.parse(localStorage.getItem("user") || "{}");
    const displayName = user.fullName || "Student";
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

    return (
        <div className="dashboard-layout">
            {/* Sidebar */}
            <aside className="dashboard-sidebar">
                <div className="dashboard-logo">
                    <Link to="/" className="dashboard-logo">
                        <span>C.P.M.S</span>
                        <br />
                    </Link>
                </div>

                <nav className="dashboard-menu">
                    <p className="sidebar-label">MAIN MENU</p>

                    <NavLink to="/student/dashboard" className="sidebar-link">
                        <span>▦</span>
                        Dashboard
                    </NavLink>

                    <NavLink to="/student/topics" className="sidebar-link">
                        <span>◈</span>
                        Browse Topics
                    </NavLink>

                    <NavLink to="/student/applications" className="sidebar-link">
                        <span>▤</span>
                        Applications
                    </NavLink>

                    <p className="sidebar-label">MY WORK</p>

                    <NavLink to="/student/my-project" className="sidebar-link">
                        <span>▣</span>
                        My Project
                    </NavLink>

                    <NavLink to="/student/milestones" className="sidebar-link">
                        <span>◷</span>
                        Milestones
                    </NavLink>

                    <NavLink to="/student/submissions" className="sidebar-link">
                        <span>▧</span>
                        Submissions
                    </NavLink>

                    <NavLink to="/student/defense" className="sidebar-link">
                        <span>📅</span>
                        Defense Schedule
                    </NavLink>

                    <p className="sidebar-label">OTHERS</p>

                    <NavLink to="/student/notifications" className="sidebar-link">
                        <span>♧</span>
                        Notifications
                    </NavLink>

                    <NavLink to="/student/profile" className="sidebar-link">
                        <span>♙</span>
                        Profile
                    </NavLink>
                </nav>

                <div className="sidebar-bottom">
                    <p>CPMS - EIU</p>
                    <span>Capstone Project Management System</span>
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

            {/* Main Content */}
            <div className="dashboard-main">
                <header className="dashboard-topbar">
                    <div className="dashboard-search">
                        <span>⌕</span>
                        <input
                            type="text"
                            placeholder="Search..."
                        />
                    </div>

                    <div className="dashboard-user" style={{ display: "flex", alignItems: "center", gap: "12px" }}>
                        <div className="dashboard-user-info">
                            <div className="user-avatar">{initial}</div>
                            <div>
                                <strong>{displayName}</strong>
                                <span>{user.role || "Student"}</span>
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

                <div className="dashboard-content">
                    <Outlet />
                </div>
            </div>
        </div>
    );
}

export default DashboardLayout;
=======
import { Link, NavLink, Outlet } from "react-router-dom";
import "./dashboard-layout.css";

    function DashboardLayout() {
    return (
        <div className="dashboard-layout">

        {/* Sidebar */}
        <aside className="dashboard-sidebar">

            <div className="dashboard-logo">
            <Link to="/" className="dashboard-logo">
                            <span>C.P.M.S</span>
                            <br></br>
                            
                        </Link>
            </div>

            <nav className="dashboard-menu">

            <p className="sidebar-label">MAIN MENU</p>

            <NavLink to="/student/dashboard" className="sidebar-link">
                <span>▦</span>
                Dashboard
            </NavLink>

            <NavLink to="/student/topics" className="sidebar-link">
                <span>◈</span>
                Browse Topics
            </NavLink>

            <NavLink to="/student/applications" className="sidebar-link">
                <span>▤</span>
                Applications
            </NavLink>

            <p className="sidebar-label">MY WORK</p>

            <NavLink to="/student/my-project" className="sidebar-link">
                <span>▣</span>
                My Project
            </NavLink>

            <NavLink to="/student/milestones" className="sidebar-link">
                <span>◷</span>
                Milestones
            </NavLink>

            <NavLink to="/student/submissions" className="sidebar-link">
                <span>▧</span>
                Submissions
            </NavLink>

            <p className="sidebar-label">OTHERS</p>

            <NavLink to="/student/notifications" className="sidebar-link">
                <span>♧</span>
                Notifications
            </NavLink>

            <NavLink to="/student/profile" className="sidebar-link">
                <span>♙</span>
                Profile
            </NavLink>

            </nav>

            <div className="sidebar-bottom">
            <p>CPMS - EIU</p>
            <span>Capstone Project Management System</span>
            </div>

        </aside>

        {/* Main Content */}
        <div className="dashboard-main">

            <header className="dashboard-topbar">

            <div className="dashboard-search">
                <span>⌕</span>
                <input
                type="text"
                placeholder="Search..."
                />
            </div>

            <div className="dashboard-user">

                <button className="notification-button" type="button">
                ♧
                <span className="notification-dot"></span>
                </button>

                <div className="dashboard-user-info">
                <div className="user-avatar">N</div>

                <div>
                    <strong>Nguyen Van A</strong>
                    <span>Student</span>
                </div>
                </div>

                <button className="user-menu-button" type="button">
                ▾
                </button>

            </div>

            </header>

            <div className="dashboard-content">
            <Outlet />
            </div>

        </div>

        </div>
    );
    }

    export default DashboardLayout;
>>>>>>> afe8e1ea225358afa79b48ab017aa68fe5c97ce9
