
import { Link, NavLink, Outlet } from "react-router-dom";
import "./lecturer-layout.css";

function LecturerLayout() {
    return (
        <div className="lecturer-layout">
            <aside className="lecturer-sidebar">
                <div className="lecturer-sidebar-brand">
                    <div>
                        <Link to="/" className="lecturer-logo">
                            <span>C.P.M.S</span><br></br>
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

                    {/* Applications */}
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

                    <NavLink to="/lecturer/profile">
                        <span>⚙</span> My Profile
                    </NavLink>
                </nav>

                <div className="lecturer-sidebar-bottom">
                    <NavLink to="/">
                        <span>←</span> Back to Homepage
                    </NavLink>
                </div>
            </aside>

            <main className="lecturer-main">
                <header className="lecturer-topbar">
                    <div>
                        <h3>Lecturer Workspace</h3>
                        <p>Capstone Project Management System</p>
                    </div>

                    <div className="lecturer-topbar-user">
                        <div className="lecturer-topbar-avatar">N</div>
                        <div>
                            <strong>Dr. Nguyen</strong>
                            <span>Lecturer</span>
                        </div>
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
