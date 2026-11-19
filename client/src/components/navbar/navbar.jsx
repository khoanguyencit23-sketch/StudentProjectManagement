
import { Menu, Search, X } from "lucide-react";
import { useState } from "react";
import { Link, useNavigate } from "react-router-dom";
import { authApi } from "../../services/api";
import "./navbar.css";

function Navbar() {
    const navigate = useNavigate();
    const [isMenuOpen, setIsMenuOpen] = useState(false);
    const [currentUser, setCurrentUser] = useState(() => {
        try {
            return JSON.parse(localStorage.getItem("user") || "null");
        } catch {
            return null;
        }
    });

    const accountPath = (() => {
        const role = (currentUser?.role || "").toLowerCase();
        if (role === "admin") return "/admin/dashboard";
        if (role === "lecturer") return "/lecturer/dashboard";
        if (role === "student") return "/student/dashboard";
        if (role === "pending" || role === "rejected") return "/account/status";
        return "/";
    })();

    const handleLogout = async () => {
        try {
            if (localStorage.getItem("accessToken")) await authApi.logout();
        } catch (error) {
            console.warn("Server logout failed; clearing local session.", error);
        } finally {
            localStorage.removeItem("accessToken");
            localStorage.removeItem("refreshToken");
            localStorage.removeItem("user");
            setCurrentUser(null);
            navigate("/", { replace: true });
        }
    };

    const navLinks = [
        { name: "Home", path: "/" },
        { name: "Projects", path: "/projects" },
        { name: "Lecturers", path: "/lecturers" },
        { name: "News", path: "/news" },
        { name: "About", path: "/about" }
    ];

    return (
        <header className="navbar">
            <div className="navbar-container">

                <Link to="/" className="navbar-logo">
                    <img
                        src="/images/logo/eiu-logo.png"
                        alt="Eastern International University"
                        className="navbar-logo-image"
                    />
                </Link>

                <nav className={`navbar-menu ${isMenuOpen ? "active" : ""}`}>
                    {navLinks.map((link) => (
                        <Link
                            key={link.name}
                            to={link.path}
                            className="navbar-link"
                            onClick={() => setIsMenuOpen(false)}
                        >
                            {link.name}
                        </Link>
                    ))}
                </nav>

                <div className="navbar-actions">
                    <button className="search-button" aria-label="Search">
                        <Search size={19} />
                    </button>

                    {currentUser ? (
                        <>
                            <Link to="/account/password" className="login-button">Password</Link>
                            <Link to={accountPath} className="login-button">
                                {["pending", "rejected"].includes((currentUser.role || "").toLowerCase())
                                    ? "Account status" : "My Account"}
                            </Link>
                            <button type="button" className="logout-button" onClick={handleLogout}>
                                Logout
                            </button>
                        </>
                    ) : (
                        <>
                            <Link to="/login" className="login-button">Login</Link>
                            <Link to="/register" className="signup-button">Sign Up</Link>
                        </>
                    )}
                </div>

                <button
                    className="mobile-menu-button"
                    onClick={() => setIsMenuOpen(!isMenuOpen)}
                    aria-label="Toggle menu"
                >
                    {isMenuOpen ? <X size={24} /> : <Menu size={24} />}
                </button>

            </div>
        </header>
    );
}

export default Navbar;
