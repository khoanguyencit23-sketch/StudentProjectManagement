
import { Menu, Search, X } from "lucide-react";
import { useState } from "react";
import { Link } from "react-router-dom";
import "./navbar.css";

function Navbar() {
    const [isMenuOpen, setIsMenuOpen] = useState(false);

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

                    <Link to="/login" className="login-button">
                        Login
                    </Link>

                    <Link to="/register" className="signup-button">
                        Sign Up
                    </Link>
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
