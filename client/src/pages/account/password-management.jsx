import { useState } from "react";
import { Link, useNavigate } from "react-router-dom";
import { authApi } from "../../services/api";
import "./password-management.css";

export default function PasswordManagement() {
    const navigate = useNavigate();
    const [user] = useState(() => {
        try { return JSON.parse(localStorage.getItem("user") || "null"); }
        catch { return null; }
    });
    const [email, setEmail] = useState(user?.email || "");
    const [otp, setOtp] = useState("");
    const [newPassword, setNewPassword] = useState("");
    const [confirmPassword, setConfirmPassword] = useState("");
    const [sent, setSent] = useState(false);
    const [busy, setBusy] = useState(false);
    const [message, setMessage] = useState("");
    const [error, setError] = useState("");

    const sendCode = async (event) => {
        event.preventDefault(); setBusy(true); setError(""); setMessage("");
        try {
            const response = await authApi.sendPasswordOtp({ email: email.trim() });
            setSent(true);
            setMessage(response.data?.data?.message || response.data?.message ||
                "If the account exists and is eligible, a verification code will be sent.");
        } catch (err) {
            setError(err.response?.data?.message || "Unable to send the verification code.");
        } finally { setBusy(false); }
    };

    const reset = async (event) => {
        event.preventDefault(); setBusy(true); setError(""); setMessage("");
        if (newPassword !== confirmPassword) {
            setError("The password confirmation does not match."); setBusy(false); return;
        }
        try {
            const response = await authApi.resetPassword({
                email: email.trim(), otp, newPassword
            });
            setMessage(response.data?.message || "Password has been set or reset successfully.");
            setSent(false); setOtp(""); setNewPassword(""); setConfirmPassword("");
            if (user) {
                localStorage.removeItem("accessToken");
                localStorage.removeItem("refreshToken");
                localStorage.removeItem("user");
                setTimeout(() => navigate("/login", { replace: true }), 1200);
            }
        } catch (err) {
            setError(err.response?.data?.message || "Unable to set or reset the password.");
        } finally { setBusy(false); }
    };

    return (
        <main className="password-page">
            <section className="password-card">
                <p className="password-eyebrow">Account security</p>
                <h1>{user ? "Set up or reset your password" : "Forgot your password?"}</h1>
                <p className="password-intro">
                    {user
                        ? "A verification code will be sent to your signed-in university email. Google sign-in remains available."
                        : "Enter the university email associated with your account. We will send a one-time verification code if the account is eligible."}
                </p>
                {!sent ? (
                    <form onSubmit={sendCode}>
                        <label htmlFor="password-email">University email</label>
                        <input id="password-email" type="email" value={email}
                            onChange={(e) => setEmail(e.target.value)} required disabled={!!user} />
                        <button type="submit" disabled={busy}>{busy ? "Sending..." : "Send verification code"}</button>
                    </form>
                ) : (
                    <form onSubmit={reset}>
                        <label htmlFor="password-email">University email</label>
                        <input id="password-email" type="email" value={email} readOnly />
                        <label htmlFor="password-otp">6-digit verification code</label>
                        <input id="password-otp" inputMode="numeric" pattern="[0-9]{6}" maxLength={6}
                            value={otp} onChange={(e) => setOtp(e.target.value.replace(/\D/g, "").slice(0, 6))} required />
                        <label htmlFor="new-password">New password</label>
                        <input id="new-password" type="password" autoComplete="new-password"
                            value={newPassword} onChange={(e) => setNewPassword(e.target.value)} minLength={8} maxLength={128} required />
                        <label htmlFor="confirm-password">Confirm new password</label>
                        <input id="confirm-password" type="password" autoComplete="new-password"
                            value={confirmPassword} onChange={(e) => setConfirmPassword(e.target.value)} minLength={8} maxLength={128} required />
                        <p className="password-hint">Use 8–128 characters, including uppercase, lowercase, and a number.</p>
                        <button type="submit" disabled={busy || otp.length !== 6}>{busy ? "Saving..." : "Save new password"}</button>
                    </form>
                )}
                {error && <p className="password-error" role="alert">{error}</p>}
                {message && <p className="password-success" role="status">{message}</p>}
                <div className="password-footer">
                    <Link to={user ? "/" : "/login"}>{user ? "Back to home" : "Back to login"}</Link>
                    {sent && <button type="button" onClick={() => { setSent(false); setOtp(""); setMessage(""); }}>Request another code</button>}
                </div>
            </section>
        </main>
    );
}