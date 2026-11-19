import { Link } from "react-router-dom";
import { authApi } from "../../services/api";
import "./account-status.css";

export default function AccountStatus() {
    let user = null;
    try {
        user = JSON.parse(localStorage.getItem("user") || "null");
    } catch {
        user = null;
    }

    const role = (user?.role || "").toLowerCase();
    const isRejected = role === "rejected" || (user?.approvalStatus || "").toLowerCase() === "rejected";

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
                        ? "Your registration request was not approved. Please contact the administrator for the decision details and next steps."
                        : "Your university email has been verified. An administrator must approve your requested role before you can access project-management features."}
                </p>
                <div className="account-status-details">
                    <div><span>Name</span><strong>{user.fullName || "—"}</strong></div>
                    <div><span>Email</span><strong>{user.email || "—"}</strong></div>
                    <div><span>Requested role</span><strong>{user.requestedRole || "—"}</strong></div>
                    <div><span>Email verification</span><strong>{user.emailVerificationStatus || "Verified"}</strong></div>
                    <div><span>Approval status</span><strong className={isRejected ? "status-rejected" : "status-pending"}>{isRejected ? "Rejected" : "Pending"}</strong></div>
                </div>
                <p className="account-status-note">You are still signed in. Your access is limited while the request is reviewed.</p>
                <div className="account-status-actions">
                    <Link to="/" className="account-status-secondary">Back to home</Link>
                    <button type="button" onClick={handleLogout}>Sign out</button>
                </div>
            </section>
        </main>
    );
}
