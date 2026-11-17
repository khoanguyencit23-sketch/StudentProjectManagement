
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
