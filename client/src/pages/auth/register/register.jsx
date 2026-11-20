<<<<<<< HEAD
import { useState } from "react";
import { Link, useNavigate } from "react-router-dom";
import { authApi } from "../../../services/api";
import "./register.css";

function Register() {
    const navigate = useNavigate();
    const [fullName, setFullName] = useState("");
    const [email, setEmail] = useState("");
    const [password, setPassword] = useState("");
    const [confirmPassword, setConfirmPassword] = useState("");
    const [error, setError] = useState("");
    const [success, setSuccess] = useState("");
    const [loading, setLoading] = useState(false);

    const handleSubmit = async (e) => {
        e.preventDefault();
        setError("");
        setSuccess("");

        if (password !== confirmPassword) {
            setError("Passwords do not match.");
            return;
        }

        if (password.length < 8) {
            setError("Password must contain at least 8 characters.");
            return;
        }

        setLoading(true);

        try {
            const response = await authApi.register({
                fullName: fullName.trim(),
                email: email.trim(),
                password: password,
            });

            const result = response.data;
            if (result.success || result.data) {
                setSuccess("Account created successfully! Redirecting to login...");
                setTimeout(() => {
                    navigate("/login");
                }, 1500);
            } else {
                setError(result.message || "Registration failed.");
            }
        } catch (err) {
            const errMsg =
                err.response?.data?.message ||
                err.response?.data?.errors?.Password?.[0] ||
                err.message ||
                "Failed to register. Please check your details.";
            setError(errMsg);
        } finally {
            setLoading(false);
        }
    };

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

                    <form className="register-form" onSubmit={handleSubmit}>
                        <label>Full Name</label>
                        <input
                            type="text"
                            placeholder="Enter your full name"
                            value={fullName}
                            onChange={(e) => setFullName(e.target.value)}
                            required
                        />

                        <label>Email Address</label>
                        <input
                            type="email"
                            placeholder="you@eiu.edu.vn"
                            value={email}
                            onChange={(e) => setEmail(e.target.value)}
                            required
                        />

                        <label>Password</label>
                        <input
                            type="password"
                            placeholder="Create a password (min 8 chars, A-Z, 0-9)"
                            value={password}
                            onChange={(e) => setPassword(e.target.value)}
                            required
                        />

                        <label>Confirm Password</label>
                        <input
                            type="password"
                            placeholder="Confirm your password"
                            value={confirmPassword}
                            onChange={(e) => setConfirmPassword(e.target.value)}
                            required
                        />

                        {error && (
                            <p role="alert" style={{ color: "red", fontSize: "0.9rem", margin: "8px 0" }}>
                                {error}
                            </p>
                        )}

                        {success && (
                            <p role="status" style={{ color: "green", fontSize: "0.9rem", margin: "8px 0" }}>
                                {success}
                            </p>
                        )}

                        <button type="submit" disabled={loading}>
                            {loading ? "Creating Account..." : "Sign Up"}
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
=======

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
>>>>>>> afe8e1ea225358afa79b48ab017aa68fe5c97ce9
