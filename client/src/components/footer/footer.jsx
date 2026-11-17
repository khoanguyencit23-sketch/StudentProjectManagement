
import "./footer.css";

function Footer() {
    return (
        <footer className="footer">
        <div className="footer-container">

            <div className="footer-brand">
            <div className="footer-brand-header">
                <h2>CPMS</h2>
                <span className="footer-brand-divider">|</span>
                <img
                src="/images/logo/eiu-logo2.png"
                alt="Eastern International University Logo"
                className="footer-brand-logo"
                />
            </div>

            <p className="footer-brand-name">
                Capstone Project Management System
            </p>

            <p>
                A platform that supports students and lecturers
                in managing and tracking capstone projects
                effectively.
            </p>
            </div>

            <div className="footer-links">
            <h3>Quick Links</h3>
            <a href="#home">Home</a>
            <a href="#projects">Projects</a>
            <a href="#lecturers">Lecturers</a>
            <a href="#news">News</a>
            <a href="#about">About Us</a>
            </div>

            <div className="footer-links">
            <h3>For Users</h3>
            <a href="#login">Login</a>
            <a href="#register">Sign Up</a>
            <a href="#projects">Explore Projects</a>
            </div>

            <div className="footer-contact">
                <h3>Contact</h3>
                <a
                    href="https://eiu.edu.vn/"
                    target="_blank"
                    rel="noopener noreferrer"
                    className="footer-school-link"
                >
                    Eastern International University
                </a>

                <p>Capstone Project Management System</p>
                <p>Supporting academic project management</p>
            </div>

        </div>

        <div className="footer-bottom">
            <p>
            © 2026 CPMS - Capstone Project Management System.
            All rights reserved.
            </p>
            <p>Eastern International University</p>
        </div>
        </footer>
    );
    }

export default Footer;
