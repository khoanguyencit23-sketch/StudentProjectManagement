import { useEffect, useState } from "react";
import { Link } from "react-router-dom";
import { authApi, universityApi } from "../../../services/api";
import "./register.css";

function Register() {
    const [universities, setUniversities] = useState([]);
    const [form, setForm] = useState({
        fullName: "",
        email: "",
        universityId: "",
        requestedRole: "Student",
        password: "",
        confirmPassword: "",
    });
    const [otp, setOtp] = useState("");
    const [step, setStep] = useState("details");
    const [expiresAt, setExpiresAt] = useState(null);
    const [resendAvailableAt, setResendAvailableAt] = useState(null);
    const [now, setNow] = useState(0);
    const [error, setError] = useState("");
    const [success, setSuccess] = useState("");
    const [loading, setLoading] = useState(false);

    useEffect(() => {
        let active = true;
        universityApi.getActive().then((response) => {
            if (!active) return;
            const result = response.data?.data ?? [];
            setUniversities(result);
            if (result.length === 1) {
                setForm((current) => ({ ...current, universityId: result[0].id }));
            }
        }).catch(() => {
            if (active) setError("Unable to load universities. Please try again later.");
        });
        return () => { active = false; };
    }, []);

    useEffect(() => {
        const updateNow = () => setNow(Date.now());
        updateNow();
        const timer = window.setInterval(updateNow, 1000);
        return () => window.clearInterval(timer);
    }, []);

    const update = (field, value) => setForm((current) => ({ ...current, [field]: value }));

    const registrationPayload = () => ({
        fullName: form.fullName.trim(),
        email: form.email.trim(),
        universityId: form.universityId,
        requestedRole: form.requestedRole,
        password: form.password,
    });

    const handleSendOtp = async (event) => {
        event.preventDefault();
        setError("");
        setSuccess("");
        if (form.password !== form.confirmPassword) {
            setError("Passwords do not match.");
            return;
        }

        setLoading(true);
        try {
            const response = await authApi.sendRegistrationOtp(registrationPayload());
            const data = response.data?.data;
            setExpiresAt(data?.expiresAt ?? null);
            setResendAvailableAt(data?.resendAvailableAt ?? null);
            setStep("otp");
            setSuccess("A verification code has been sent to your university email.");
        } catch (err) {
            setError(err.response?.data?.message || "Could not send the verification code.");
        } finally {
            setLoading(false);
        }
    };

    const handleVerify = async (event) => {
        event.preventDefault();
        setError("");
        setSuccess("");
        setLoading(true);
        try {
            const response = await authApi.verifyRegistrationOtp({
                ...registrationPayload(),
                otp,
            });
            const account = response.data?.data;
            setStep("completed");
            setSuccess(
                `Email verified. Your ${account?.requestedRole ?? form.requestedRole} account is pending administrator approval.`
            );
        } catch (err) {
            setError(err.response?.data?.message || "The verification code could not be confirmed.");
        } finally {
            setLoading(false);
        }
    };

    const handleResend = async () => {
        setError("");
        setSuccess("");
        setLoading(true);
        try {
            const response = await authApi.sendRegistrationOtp(registrationPayload());
            const data = response.data?.data;
            setExpiresAt(data?.expiresAt ?? null);
            setResendAvailableAt(data?.resendAvailableAt ?? null);
            setOtp("");
            setSuccess("A new verification code has been sent. The previous code is no longer valid.");
        } catch (err) {
            setError(err.response?.data?.message || "Could not resend the verification code.");
        } finally {
            setLoading(false);
        }
    };

    const canResend = !resendAvailableAt || new Date(resendAvailableAt).getTime() <= now;

    return (
        <div className="register-page">
            <div className="register-visual">
                <div className="register-visual-overlay">
                    <h2>Welcome to CPMS</h2>
                    <p>Verify your university email to request an account</p>
                </div>
            </div>

            <div className="register-form-section">
                <div className="register-form-container">
                    <img src="/images/logo/eiu-logo.png" alt="EIU Logo" className="register-logo" />
                    <h1>{step === "otp" ? "Verify your email" : step === "completed" ? "Registration submitted" : "Register"}</h1>
                    <p className="register-subtitle">
                        {step === "details" && "Use your university email address to get started."}
                        {step === "otp" && `Enter the 6-digit code sent to ${form.email}.`}
                        {step === "completed" && "Your email is verified. An administrator must approve your requested role."}
                    </p>

                    {step === "details" && (
                        <form className="register-form" onSubmit={handleSendOtp}>
                            <label htmlFor="fullName">Full Name</label>
                            <input id="fullName" value={form.fullName} onChange={(e) => update("fullName", e.target.value)} minLength={2} maxLength={150} required />

                            <label htmlFor="university">University</label>
                            <select id="university" value={form.universityId} onChange={(e) => update("universityId", e.target.value)} required>
                                <option value="">Select your university</option>
                                {universities.map((university) => (
                                    <option key={university.id} value={university.id}>{university.name}</option>
                                ))}
                            </select>

                            <label htmlFor="email">University Email</label>
                            <input id="email" type="email" value={form.email} onChange={(e) => update("email", e.target.value)} placeholder="you@eiu.edu.vn" maxLength={256} required />

                            <label>Requested Role</label>
                            <div className="register-role">
                                <label><input type="radio" name="requestedRole" checked={form.requestedRole === "Student"} onChange={() => update("requestedRole", "Student")} /> Student</label>
                                <label><input type="radio" name="requestedRole" checked={form.requestedRole === "Lecturer"} onChange={() => update("requestedRole", "Lecturer")} /> Lecturer</label>
                            </div>

                            <label htmlFor="password">Password</label>
                            <input id="password" type="password" value={form.password} onChange={(e) => update("password", e.target.value)} minLength={8} maxLength={128} autoComplete="new-password" required />

                            <label htmlFor="confirmPassword">Confirm Password</label>
                            <input id="confirmPassword" type="password" value={form.confirmPassword} onChange={(e) => update("confirmPassword", e.target.value)} minLength={8} maxLength={128} autoComplete="new-password" required />

                            <button type="submit" disabled={loading || universities.length === 0}>
                                {loading ? "Sending code..." : "Send verification code"}
                            </button>
                        </form>
                    )}

                    {step === "otp" && (
                        <form className="register-form" onSubmit={handleVerify}>
                            <label htmlFor="otp">6-digit verification code</label>
                            <input id="otp" className="otp-input" inputMode="numeric" autoComplete="one-time-code" pattern="[0-9]{6}" maxLength={6} value={otp} onChange={(e) => setOtp(e.target.value.replace(/\D/g, "").slice(0, 6))} required />
                            {expiresAt && <p className="register-hint">Code expires: {new Date(expiresAt).toLocaleTimeString()}</p>}
                            <button type="submit" disabled={loading || otp.length !== 6}>
                                {loading ? "Verifying..." : "Verify and create account"}
                            </button>
                            <button type="button" className="register-secondary-button" onClick={handleResend} disabled={loading || !canResend}>
                                {loading ? "Please wait..." : canResend ? "Resend code" : `Resend available at ${new Date(resendAvailableAt).toLocaleTimeString()}`}
                            </button>
                            <button type="button" className="register-text-button" onClick={() => { setStep("details"); setOtp(""); setError(""); }}>
                                Edit registration details
                            </button>
                        </form>
                    )}

                    {step === "completed" && (
                        <div className="register-completed">
                            <p><strong>Email:</strong> {form.email}</p>
                            <p><strong>Requested role:</strong> {form.requestedRole}</p>
                            <p><strong>Approval status:</strong> Pending</p>
                            <Link to="/login">Go to Login</Link>
                        </div>
                    )}

                    {error && <p role="alert" className="register-message register-error">{error}</p>}
                    {success && <p role="status" className="register-message register-success">{success}</p>}
                    {step !== "completed" && <p className="register-login">Already have an account? <Link to="/login">Login</Link></p>}
                </div>
            </div>
        </div>
    );
}

export default Register;
