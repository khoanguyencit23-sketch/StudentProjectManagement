import { Link } from "react-router-dom";
import { authApi, accountApi } from "../../services/api";
import { useEffect, useState } from "react";
import "./account-status.css";

export default function AccountStatus() {
    const [user] = useState(() => {
        try {
            return JSON.parse(localStorage.getItem("user") || "null");
        } catch {
            return null;
        }
    });

    const [account, setAccount] = useState(null);
    const [fullName, setFullName] = useState(user?.fullName || "");
    const [department, setDepartment] = useState(user?.department || "");
    const [saving, setSaving] = useState(false);
    const [error, setError] = useState("");
    const [notice, setNotice] = useState("");
    useEffect(() => { accountApi.getMe().then(r => setAccount(r.data?.data ?? r.data)).catch(() => {}); }, []);
    const role = (user?.role || "").toLowerCase();
    const isRejected = (account?.approvalStatus || user?.approvalStatus || role).toString().toLowerCase() === "rejected";
    const submitAgain = async (event) => {
        event.preventDefault();
        setSaving(true);
        setError("");
        setNotice("");
        try {
            const response = await accountApi.updateMe({ fullName, department: department.trim() || null });
            const data = response.data?.data ?? response.data;
            setAccount(data);
            const stored = JSON.parse(localStorage.getItem("user") || "{}");
            localStorage.setItem("user", JSON.stringify({
                ...stored,
                fullName: data.fullName,
                department: data.department,
                approvalStatus: data.approvalStatus,
                role: data.approvalStatus,
            }));
            setNotice(isRejected
                ? "Your updated request has been resubmitted for Academic Staff Affair review."
                : "Your personal information has been updated.");
            if (isRejected) {
                const refreshToken = localStorage.getItem("refreshToken");
                if (refreshToken) {
                    try {
                        const refreshed = await authApi.refreshToken({ refreshToken });
                        const tokens = refreshed.data?.data;
                        if (tokens?.accessToken) {
                            localStorage.setItem("accessToken", tokens.accessToken);
                            if (tokens.refreshToken) localStorage.setItem("refreshToken", tokens.refreshToken);
                        }
                    } catch {
                        // The resubmission has already succeeded. A refresh failure
                        // must not present the saved request as a failed update.
                        setNotice("Your request has been resubmitted. Please sign in again to continue.");
                    }
                }
            }
        } catch (e) {
            setError(e.response?.data?.message || "Unable to update your account information.");
        } finally {
            setSaving(false);
        }
    };

    const handleLogout = async () => {
        try {
            await authApi.logout();
        } catch (error) {
            console.warn("Server logout failed; clearing local session.", error);
        } finally {
            localStorage.removeItem("accessToken");
            localStorage.removeItem("refreshToken");
            localStorage.removeItem("user");
            window.location.assign("/login");
        }
    };

    if (!user) {
        return <main className="account-status-page"><section className="account-status-card">
            <h1>No active session</h1><Link to="/login">Return to login</Link>
        </section></main>;
    }

    return (
        <main className="account-status-page">
            <section className="account-status-card">
                <div className={`account-status-icon ${isRejected ? "rejected" : "pending"}`}>
                    {isRejected ? "!" : "✓"}
                </div>
                <p className="account-status-eyebrow">Student Project Management</p>
                <h1>{isRejected ? "Registration requires attention" : "Your account is awaiting approval"}</h1>
                <p className="account-status-description">
                    {isRejected
                        ? "Your registration request was not approved. Review the Academic Staff Affair’s reason, update your details if needed, and submit again."
                        : "Your university email has been verified. An administrator must approve your requested role before you can access project-management features."}
                </p>
                <div className="account-status-details">
                    <div><span>Name</span><strong>{account?.fullName || user.fullName || "—"}</strong></div>
                    <div><span>Email</span><strong>{user.email || "—"}</strong></div>
                    <div><span>Requested role</span><strong>{user.requestedRole || "—"}</strong></div>
                    <div><span>Email verification</span><strong>{user.emailVerificationStatus || "Verified"}</strong></div>
                    <div><span>Approval status</span><strong className={isRejected ? "status-rejected" : "status-pending"}>{account?.approvalStatus || (isRejected ? "Rejected" : "Pending")}</strong></div>
                </div>
                {isRejected && <div className="account-status-rejection"><strong>Academic Staff Affair reason</strong><p>{account?.rejectionReason || "No reason was provided."}</p></div>}
                <form className="account-status-resubmit" onSubmit={submitAgain}>
                    <label htmlFor="resubmit-name">Full name</label>
                    <input id="resubmit-name" value={fullName} onChange={e => setFullName(e.target.value)} minLength={2} maxLength={150} required />
                    <label htmlFor="resubmit-department">Department</label>
                    <input id="resubmit-department" value={department} onChange={e => setDepartment(e.target.value)} maxLength={100} />
                    <button type="submit" disabled={saving}>{saving ? "Saving…" : isRejected ? "Update and resubmit request" : "Update personal information"}</button>
                </form>
                {error && <p className="status-rejected">{error}</p>}{notice && <p className="status-pending">{notice}</p>}<p className="account-status-note">You are still signed in. Your access is limited while the request is reviewed.</p>
                <div className="account-status-actions">
                    <Link to="/" className="account-status-secondary">Back to home</Link>
                    <button type="button" onClick={handleLogout}>Sign out</button>
                </div>
            </section>
        </main>
    );
}
