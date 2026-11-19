
import { useCallback, useEffect, useRef, useState } from "react";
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
    const [googleLoading, setGoogleLoading] = useState(false);
    const [googleRegistration, setGoogleRegistration] = useState(null);
    const [universities, setUniversities] = useState([]);
    const [universityId, setUniversityId] = useState("");
    const [requestedRole, setRequestedRole] = useState("Student");
    const googleButtonRef = useRef(null);

    const saveAuthAndRedirect = useCallback((userData) => {
        localStorage.setItem("accessToken", userData.accessToken);
        if (userData.refreshToken) localStorage.setItem("refreshToken", userData.refreshToken);
        localStorage.setItem("user", JSON.stringify({
            userId: userData.userId, fullName: userData.fullName,
            email: userData.email, role: userData.role
        }));
        const role = (userData.role || "").toLowerCase();
        navigate(role === "admin" ? "/admin/dashboard" :
            role === "lecturer" ? "/lecturer/dashboard" :
            role === "student" ? "/student/dashboard" : "/");
    }, [navigate]);

    const handleGoogleCredential = useCallback(async (credentialResponse) => {
        setError(""); setGoogleLoading(true);
        try {
            const response = await api.post("/api/v1/Auth/google", { idToken: credentialResponse.credential });
            const data = response.data?.data;
            if (data?.requiresRegistration) {
                const universityResponse = await api.get("/api/v1/Universities");
                setUniversities(universityResponse.data?.data || []);
                setGoogleRegistration({ idToken: credentialResponse.credential, fullName: data.fullName, email: data.email });
                return;
            }
            if (!data?.accessToken) throw new Error("Google sign-in did not return an application token.");
            saveAuthAndRedirect(data);
        } catch (err) { setError(err.response?.data?.message || err.message || "Google sign-in failed."); }
        finally { setGoogleLoading(false); }
    }, [saveAuthAndRedirect]);

    const completeGoogleRegistration = async () => {
        if (!googleRegistration || !universityId) { setError("Select your university."); return; }
        setGoogleLoading(true); setError("");
        try {
            const response = await api.post("/api/v1/Auth/google", { ...googleRegistration, universityId, requestedRole });
            const data = response.data?.data;
            if (!data?.accessToken) throw new Error("Google registration did not return an application token.");
            saveAuthAndRedirect(data);
        } catch (err) { setError(err.response?.data?.message || err.message || "Google registration failed."); }
        finally { setGoogleLoading(false); }
    };

    useEffect(() => {
        const script = document.createElement("script");
        script.src = "https://accounts.google.com/gsi/client";
        script.async = true;
        script.defer = true;
        script.onload = () => {
            const clientId = import.meta.env.VITE_GOOGLE_CLIENT_ID;
            if (!clientId || !window.google?.accounts?.id || !googleButtonRef.current) return;
            window.google.accounts.id.initialize({
                client_id: clientId,
                callback: handleGoogleCredential
            });
            window.google.accounts.id.renderButton(googleButtonRef.current, {
                theme: "outline", size: "large", text: "continue_with",
                shape: "rectangular", width: 320
            });
        };
        document.head.appendChild(script);
        return () => {
            if (script.parentNode) script.parentNode.removeChild(script);
        };
    }, [handleGoogleCredential]);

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

                    <div className="login-social"><div ref={googleButtonRef}></div></div>

                    {googleLoading && <p role="status">Connecting to Google...</p>}
                    {googleRegistration && (
                        <div className="google-registration">
                            <p>Complete registration for {googleRegistration.email}</p>
                            <label htmlFor="google-university">University</label>
                            <select id="google-university" value={universityId} onChange={(e) => setUniversityId(e.target.value)}>
                                <option value="">Select university</option>
                                {universities.map((item) => <option key={item.id} value={item.id}>{item.name}</option>)}
                            </select>
                            <label htmlFor="google-role">Requested role</label>
                            <select id="google-role" value={requestedRole} onChange={(e) => setRequestedRole(e.target.value)}>
                                <option value="Student">Student</option><option value="Lecturer">Lecturer</option>
                            </select>
                            <button type="button" onClick={completeGoogleRegistration} disabled={googleLoading}>Complete registration</button>
                        </div>
                    )}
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
