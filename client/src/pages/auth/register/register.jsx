
    import { Link } from "react-router-dom";
import "./register.css";

    function Register() {
    return (
        <div className="register-page">

        <div className="register-visual">
            <div className="register-visual-overlay">
            <h2>Welcome to CPMS</h2>
            <p>Create your account and change your idea into product</p>
            </div>
        </div>

        <div className="register-form-section">

            <div className="register-form-container">

            <img
                src="/images/logo/eiu-logo.png"
                alt="EIU Logo"
                className="register-logo"
            />

            <h1>Register</h1>

            <p className="register-subtitle">
                Fill in your information to get started
            </p>

            <form className="register-form">
                <label>Full Name</label>
                <input
                type="text"
                placeholder="Enter your full name"
                required
                />

                <label>Email Address</label>
                <input
                type="email"
                placeholder="you@eiu.edu.vn"
                required
                />

                <label>Password</label>
                <input
                type="password"
                placeholder="Create a password"
                required
                />

                <label>Confirm Password</label>
                <input
                type="password"
                placeholder="Confirm your password"
                required
                />

                <button type="submit">
                Sign Up
                </button>

            </form>

            <p className="register-login">
                Already have an account?
                <Link to="/login"> Login</Link>
            </p>

            </div>
        </div>

        </div>
    );
    }

    export default Register;
