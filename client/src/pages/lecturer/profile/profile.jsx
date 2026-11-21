import { useEffect, useState } from "react";
import { accountApi } from "../../../services/api";
import "./profile.css";

function LecturerProfile() {
    const [profile, setProfile] = useState(null);
    const [formData, setFormData] = useState({ fullName: "", department: "" });
    const [isEditing, setIsEditing] = useState(false);
    const [loading, setLoading] = useState(true);
    const [saving, setSaving] = useState(false);
    const [error, setError] = useState("");
    const [success, setSuccess] = useState("");

    const loadProfile = async () => {
        setLoading(true);
        setError("");
        try {
            const response = await accountApi.getMe();
            const data = response.data?.data ?? response.data;
            setProfile(data);
            setFormData({ fullName: data.fullName ?? "", department: data.department ?? "" });
        } catch (err) {
            setError(err.response?.data?.message || "Unable to load your profile.");
        } finally {
            setLoading(false);
        }
    };

    useEffect(() => { loadProfile(); }, []);

    const handleChange = (event) => {
        const { name, value } = event.target;
        setFormData((current) => ({ ...current, [name]: value }));
    };

    const handleEdit = () => {
        setFormData({ fullName: profile.fullName ?? "", department: profile.department ?? "" });
        setError("");
        setSuccess("");
        setIsEditing(true);
    };

    const handleCancel = () => {
        setFormData({ fullName: profile.fullName ?? "", department: profile.department ?? "" });
        setIsEditing(false);
        setError("");
    };

    const handleSave = async (event) => {
        event.preventDefault();
        setSaving(true);
        setError("");
        setSuccess("");
        try {
            const response = await accountApi.updateMe({
                fullName: formData.fullName.trim(),
                department: formData.department.trim() || null,
            });
            const data = response.data?.data ?? response.data;
            setProfile(data);
            setFormData({ fullName: data.fullName ?? "", department: data.department ?? "" });
            setIsEditing(false);
            setSuccess("Profile updated successfully.");
        } catch (err) {
            setError(err.response?.data?.message || "Unable to save your profile.");
        } finally {
            setSaving(false);
        }
    };

    if (loading) return <div className="lecturer-profile"><p>Loading profile...</p></div>;
    if (!profile) return <div className="lecturer-profile"><p role="alert">{error}</p><button onClick={loadProfile}>Retry</button></div>;

    return (
        <div className="lecturer-profile">
            <div className="lp-page-header">
                <div><h1>My Profile</h1><p>View and update your account information.</p></div>
                {!isEditing && <button className="lp-edit-btn" onClick={handleEdit}>Edit Profile</button>}
            </div>
            {error && <div role="alert" className="lp-avatar-error">{error}</div>}
            {success && <div role="status" className="lp-success-message">{success}</div>}
            <div className="lp-profile-card">
                <div className="lp-cover" />
                <div className="lp-profile-summary">
                    <div className="lp-avatar-wrapper"><div className="lp-avatar">{(profile.fullName || "L").split(" ").slice(-2).map((part) => part[0]).join("").toUpperCase()}</div></div>
                    <div className="lp-summary-info"><h2>{profile.fullName}</h2><p>{profile.requestedRole || "Lecturer"}</p><span>{profile.department || "Department not provided"}</span></div>
                    <div className="lp-member-badge">Lecturer Account</div>
                </div>
            </div>
            <form onSubmit={handleSave}>
                <div className="lp-section-card">
                    <div className="lp-section-heading"><div><h2>Personal Information</h2><p>Account details from the server.</p></div></div>
                    <div className="lp-form-grid">
                        <div className="lp-form-group"><label>Full Name</label><input name="fullName" value={formData.fullName} onChange={handleChange} disabled={!isEditing} minLength={2} maxLength={150} required /></div>
                        <div className="lp-form-group"><label>Email Address</label><input type="email" value={profile.email || ""} disabled /></div>
                        <div className="lp-form-group"><label>Department</label><input name="department" value={formData.department} onChange={handleChange} disabled={!isEditing} maxLength={100} /></div>
                        <div className="lp-form-group"><label>University</label><input value={profile.universityName || "Not provided"} disabled /></div>
                        <div className="lp-form-group"><label>Approval Status</label><input value={String(profile.approvalStatus)} disabled /></div>
                        <div className="lp-form-group"><label>Account Status</label><input value={String(profile.accountStatus)} disabled /></div>
                        <div className="lp-form-group"><label>Created At</label><input value={profile.createdAt ? new Date(profile.createdAt).toLocaleDateString() : "Not provided"} disabled /></div>
                    </div>
                </div>
                {isEditing && <div className="lp-form-actions">
                    <button type="button" className="lp-cancel-btn" onClick={handleCancel} disabled={saving}>Cancel</button>
                    <button type="submit" className="lp-save-btn" disabled={saving}>{saving ? "Saving..." : "Save Changes"}</button>
                </div>}
            </form>
        </div>
    );
}
export default LecturerProfile;
