import { useEffect, useState } from "react";
import { accountApi } from "../../../services/api";
import "./profile.css";

function Profile() {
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
            setFormData({
                fullName: data.fullName ?? "",
                department: data.department ?? "",
            });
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

    if (loading) return <div className="profile-page"><p>Loading profile...</p></div>;
    if (!profile) return <div className="profile-page"><p role="alert">{error}</p><button onClick={loadProfile}>Retry</button></div>;

    return (
        <div className="profile-page">
            <div className="profile-header">
                <div><h1>My Profile</h1><p>View and update your account information.</p></div>
                {!isEditing && <button className="profile-edit-btn" onClick={handleEdit}>Edit Profile</button>}
            </div>
            {error && <p role="alert" className="profile-avatar-error">{error}</p>}
            {success && <p role="status">{success}</p>}
            <div className="profile-content">
                <div className="profile-card">
                    <div className="profile-avatar-wrapper">
                        <div className="profile-avatar">{(profile.fullName || "S").charAt(0).toUpperCase()}</div>
                    </div>
                    <h2>{profile.fullName}</h2>
                    <p>{profile.email}</p>
                    <span className="profile-role">{profile.requestedRole || "Student"}</span>
                    <div className="profile-card-divider"></div>
                    <div className="profile-card-info"><span>University</span><strong>{profile.universityName || "Not provided"}</strong></div>
                    <div className="profile-card-info"><span>Department</span><strong>{profile.department || "Not provided"}</strong></div>
                </div>
                <div className="profile-details">
                    <div className="profile-section-header"><div><h2>Personal Information</h2><p>Only fields supported by your account service can be edited.</p></div></div>
                    <form onSubmit={handleSave}>
                        <div className="profile-form-grid">
                            <div className="profile-field"><label>Full Name</label><input name="fullName" value={formData.fullName} onChange={handleChange} disabled={!isEditing} minLength={2} maxLength={150} required /></div>
                            <div className="profile-field"><label>Email Address</label><input type="email" value={profile.email || ""} disabled /></div>
                            <div className="profile-field"><label>Department</label><input name="department" value={formData.department} onChange={handleChange} disabled={!isEditing} maxLength={100} /></div>
                            <div className="profile-field"><label>University</label><input value={profile.universityName || "Not provided"} disabled /></div>
                            <div className="profile-field"><label>Account Role</label><input value={profile.requestedRole || "Not provided"} disabled /></div>
                            <div className="profile-field"><label>Approval Status</label><input value={String(profile.approvalStatus)} disabled /></div>
                            <div className="profile-field"><label>Account Status</label><input value={String(profile.accountStatus)} disabled /></div>
                            <div className="profile-field"><label>Created At</label><input value={profile.createdAt ? new Date(profile.createdAt).toLocaleDateString() : "Not provided"} disabled /></div>
                        </div>
                        {isEditing && <div className="profile-form-actions">
                            <button type="button" className="profile-cancel-btn" onClick={handleCancel} disabled={saving}>Cancel</button>
                            <button type="submit" className="profile-save-btn" disabled={saving}>{saving ? "Saving..." : "Save Changes"}</button>
                        </div>}
                    </form>
                </div>
            </div>
        </div>
    );
}
export default Profile;
