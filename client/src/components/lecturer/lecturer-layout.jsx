<<<<<<< HEAD
import { Link, NavLink, Outlet, useNavigate } from "react-router-dom";
import { authApi } from "../../services/api";
import "./lecturer-layout.css";

function LecturerLayout() {
    const navigate = useNavigate();
    const user = JSON.parse(localStorage.getItem("user") || "{}");
    const displayName = user.fullName || "Lecturer";
    const initial = displayName.charAt(0).toUpperCase();

    const handleLogout = async () => {
        try {
            await authApi.logout();
        } catch {
            // Ignore API logout error and clear local state
        }
        localStorage.removeItem("accessToken");
        localStorage.removeItem("refreshToken");
        localStorage.removeItem("user");
        navigate("/login");
    };

=======

import { Link, NavLink, Outlet } from "react-router-dom";
import "./lecturer-layout.css";

function LecturerLayout() {
>>>>>>> afe8e1ea225358afa79b48ab017aa68fe5c97ce9
    return (
        <div className="lecturer-layout">
            <aside className="lecturer-sidebar">
                <div className="lecturer-sidebar-brand">
                    <div>
                        <Link to="/" className="lecturer-logo">
<<<<<<< HEAD
                            <span>C.P.M.S</span><br />
=======
                            <span>C.P.M.S</span><br></br>
>>>>>>> afe8e1ea225358afa79b48ab017aa68fe5c97ce9
                            <span>Lecturer Portal</span>
                        </Link>
                    </div>
                </div>

                <div className="lecturer-sidebar-label">
                    MAIN MENU
                </div>

                <nav className="lecturer-sidebar-menu">
                    <NavLink
                        to="/lecturer/dashboard"
                        className={({ isActive }) => isActive ? "active" : ""}
                    >
                        <span>▦</span> Dashboard
                    </NavLink>

                    <NavLink to="/lecturer/topics">
                        <span>▤</span> Manage Topics
                    </NavLink>

<<<<<<< HEAD
=======
                    {/* Applications */}
>>>>>>> afe8e1ea225358afa79b48ab017aa68fe5c97ce9
                    <NavLink to="/lecturer/applications">
                        <span>▣</span> Applications
                    </NavLink>

                    <NavLink to="/lecturer/students">
                        <span>♙</span> Supervise Students
                    </NavLink>

                    <NavLink to="/lecturer/milestones">
                        <span>◷</span> Milestones
                    </NavLink>

                    <NavLink to="/lecturer/submissions">
                        <span>▣</span> Submissions & Feedback
                    </NavLink>

<<<<<<< HEAD
                    <NavLink to="/lecturer/grading">
                        <span>★</span> Grading & Evaluation
                    </NavLink>

                    <NavLink to="/lecturer/defense">
                        <span>📅</span> Defense Schedule
                    </NavLink>

=======
>>>>>>> afe8e1ea225358afa79b48ab017aa68fe5c97ce9
                    <NavLink to="/lecturer/profile">
                        <span>⚙</span> My Profile
                    </NavLink>
                </nav>

                <div className="lecturer-sidebar-bottom">
                    <NavLink to="/">
                        <span>←</span> Back to Homepage
                    </NavLink>
<<<<<<< HEAD
                    <button
                        onClick={handleLogout}
                        style={{
                            background: "transparent",
                            border: "none",
                            color: "#ef4444",
                            cursor: "pointer",
                            fontSize: "13px",
                            padding: "8px 12px",
                            display: "flex",
                            alignItems: "center",
                            gap: "8px",
                            marginTop: "8px"
                        }}
                    >
                        <span>🚪</span> Log out
                    </button>
=======
>>>>>>> afe8e1ea225358afa79b48ab017aa68fe5c97ce9
                </div>
            </aside>

            <main className="lecturer-main">
                <header className="lecturer-topbar">
                    <div>
                        <h3>Lecturer Workspace</h3>
                        <p>Capstone Project Management System</p>
                    </div>

<<<<<<< HEAD
                    <div style={{ display: "flex", alignItems: "center", gap: "15px" }}>
                        <div className="lecturer-topbar-user">
                            <div className="lecturer-topbar-avatar">{initial}</div>
                            <div>
                                <strong>{displayName}</strong>
                                <span>{user.role || "Lecturer"}</span>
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
                    <div className="lecturer-topbar-user">
                        <div className="lecturer-topbar-avatar">N</div>
                        <div>
                            <strong>Dr. Nguyen</strong>
                            <span>Lecturer</span>
                        </div>
>>>>>>> afe8e1ea225358afa79b48ab017aa68fe5c97ce9
                    </div>
                </header>

                <div className="lecturer-page-content">
                    <Outlet />
                </div>
            </main>
        </div>
    );
}

export default LecturerLayout;
