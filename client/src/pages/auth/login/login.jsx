
<<<<<<< HEAD
import { useState } from "react";
import { Link, useNavigate } from "react-router-dom";
import api from "../../../services/api";
import "./login.css";

function Login() {
    const navigate = useNavigate();
    const [email, setEmail] = useState("");
    const [password, setPassword] = useState("");
    const [error, setError] = useState("");
    const [success, setSuccess] = useState("");
    const [loading, setLoading] = useState(false);

    const handleSubmit = async (event) => {
        event.preventDefault();

        setError("");
        setSuccess("");
        setLoading(true);

        try {
            // Gửi email và password đến Backend
            const response = await api.post("/api/v1/Auth/login", {
                email,
                password,
            });

            const result = response.data;

            // Kiểm tra kết quả đăng nhập
            if (!result.success || !result.data?.accessToken) {
                throw new Error(
                    result.message || "Login failed."
                );
            }

            const userData = result.data;

            // Lưu access token & refresh token
            localStorage.setItem(
                "accessToken",
                userData.accessToken
            );

            if (userData.refreshToken) {
                localStorage.setItem(
                    "refreshToken",
                    userData.refreshToken
                );
            }

            // Lưu thông tin người dùng (không lưu password)
            localStorage.setItem(
                "user",
                JSON.stringify({
                    userId: userData.userId,
                    fullName: userData.fullName,
                    email: userData.email,
                    role: userData.role,
                })
            );

            setSuccess("Login successful! Redirecting...");

            setTimeout(() => {
                const role = (userData.role || "").toLowerCase();
                if (role === "admin") {
                    navigate("/admin/dashboard");
                } else if (role === "lecturer") {
                    navigate("/lecturer/dashboard");
                } else if (role === "student") {
                    navigate("/student/dashboard");
                } else {
                    navigate("/");
                }
            }, 500);

        } catch (err) {
            const errorMessage =
                err.response?.data?.message ||
                err.message ||
                "Unable to connect to the server.";

            setError(errorMessage);
        } finally {
            setLoading(false);
        }
    };

    return (
        <div className="login-page">

            <div className="login-visual">
                <div className="login-visual-overlay">
                    <h2>Welcome Back!</h2>
                    <p>Sign in to continue to CPMS</p>
                </div>
            </div>

            <div className="login-form-section">
                <div className="login-form-container">

                    <img
                        src="/images/logo/eiu-logo.png"
                        alt="EIU Logo"
                        className="login-logo"
                    />

                    <h1>Login</h1>

                    <p className="login-subtitle">
                        Enter your email and password
                    </p>

                    <form
                        className="login-form"
                        onSubmit={handleSubmit}
                    >

                        <label htmlFor="email">
                            Email Address
                        </label>

                        <input
                            id="email"
                            type="email"
                            placeholder="you@eiu.edu.vn"
                            value={email}
                            onChange={(e) => setEmail(e.target.value)}
                            autoComplete="email"
                            required
                        />

                        <label htmlFor="password">
                            Password
                        </label>

                        <input
                            id="password"
                            type="password"
                            placeholder="Enter your password"
                            value={password}
                            onChange={(e) => setPassword(e.target.value)}
                            autoComplete="current-password"
                            required
                        />

                        {error && (
                            <p role="alert" style={{ color: "red" }}>
                                {error}
                            </p>
                        )}

                        {success && (
                            <p role="status" style={{ color: "green" }}>
                                {success}
                            </p>
                        )}

                        <div className="login-forgot">
                            <a href="#forgot-password">
                                Forgot password?
                            </a>
                        </div>

                        <button type="submit" disabled={loading}>
                            {loading ? "Logging in..." : "Login"}
                        </button>

                    </form>

                    <div className="login-divider">
                        <span>or continue with</span>
                    </div>

                    <div className="login-social">
                        <button type="button">Google</button>
                        <button type="button">Microsoft</button>
                    </div>

                    <p className="login-register">
                        Don't have an account?
                        <Link to="/register"> Sign Up</Link>
                    </p>

                </div>
            </div>

        </div>
    );
}

export default Login;
=======
    import { Link } from "react-router-dom";
import "./login.css";

    function Login() {
    return (
        <div className="login-page">

        <div className="login-visual">
            <div className="login-visual-overlay">
            <h2>Welcome Back!</h2>
            <p>Sign in to continue to CPMS</p>
            </div>
        </div>

        <div className="login-form-section">

            <div className="login-form-container">

            <img
                src="/images/logo/eiu-logo.png"
                alt="EIU Logo"
                className="login-logo"
            />

            <h1>Login</h1>
            <p className="login-subtitle">
                Enter your email and password
            </p>

            <form className="login-form">

                <label>Email Address</label>
                <input
                type="email"
                placeholder="you@eiu.edu.vn"
                required
                />

                <label>Password</label>
                <input
                type="password"
                placeholder="Enter your password"
                required
                />

                <div className="login-forgot">
                <a href="#forgot-password">
                    Forgot password?
                </a>
                </div>

                <button type="submit">
                Login
                </button>

            </form>

            <div className="login-divider">
                <span>or continue with</span>
            </div>

            <div className="login-social">
                <button type="button">Google</button>
                <button type="button">Microsoft</button>
            </div>

            <p className="login-register">
                Don't have an account?
                <Link to="/register"> Sign Up</Link>
            </p>

            </div>
        </div>

        </div>
    );
    }

    export default Login;
>>>>>>> afe8e1ea225358afa79b48ab017aa68fe5c97ce9
