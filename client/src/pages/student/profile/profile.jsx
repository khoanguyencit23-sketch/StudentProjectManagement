
import { useState } from "react";
import "./profile.css";

function Profile() {
    const [isEditing, setIsEditing] = useState(false);
    const [avatar, setAvatar] = useState("");
    const [avatarError, setAvatarError] = useState("");

    const [profile, setProfile] = useState({
        studentId: "EIU20230026",
        fullName: "Nguyen Van A",
        email: "nguyenvana@eiu.edu.vn",
        department: "Computer Science",
        major: "Software Engineering",
        academicYear: "2023 - 2027",
        phone: "0901234567"
    });

    const [formData, setFormData] = useState(profile);

    // Handle profile information
    const handleChange = (e) => {
        const { name, value } = e.target;

        setFormData({
            ...formData,
            [name]: value
        });
    };

    // Handle avatar upload
    const handleAvatarChange = (e) => {
        const file = e.target.files[0];

        if (!file) return;

        // Check image format
        if (!file.type.startsWith("image/")) {
            setAvatarError("Please select a valid image file.");
            e.target.value = "";
            return;
        }

        // Check image size (maximum 5MB)
        if (file.size > 5 * 1024 * 1024) {
            setAvatarError("Image size must not exceed 5MB.");
            e.target.value = "";
            return;
        }

        const reader = new FileReader();

        reader.onloadend = () => {
            setAvatar(reader.result);
            setAvatarError("");
        };

        reader.readAsDataURL(file);
    };

    // Remove avatar
    const handleRemoveAvatar = () => {
        setAvatar("");
        setAvatarError("");
    };

    const handleEdit = () => {
        setFormData(profile);
        setIsEditing(true);
    };

    const handleSave = (e) => {
        e.preventDefault();
        setProfile(formData);
        setIsEditing(false);
    };

    const handleCancel = () => {
        setFormData(profile);
        setIsEditing(false);
    };

    return (
        <div className="profile-page">

            {/* PAGE HEADER */}
            <div className="profile-header">
                <div>
                    <h1>My Profile</h1>
                    <p>Manage your personal and academic information.</p>
                </div>

                {!isEditing && (
                    <button
                        className="profile-edit-btn"
                        onClick={handleEdit}
                    >
                        Edit Profile
                    </button>
                )}
            </div>

            <div className="profile-content">

                {/* PROFILE CARD */}
                <div className="profile-card">

                    {/* AVATAR */}
                    {/* AVATAR */}
<div className="profile-avatar-wrapper">

    <label
        htmlFor="avatar-upload"
        className="profile-avatar-clickable"
        title="Change profile picture"
    >
        <div className="profile-avatar">
            {avatar ? (
                <img
                    src={avatar}
                    alt="Student Profile"
                    className="profile-avatar-image"
                />
            ) : (
                profile.fullName.charAt(0).toUpperCase()
            )}

            <div className="profile-avatar-overlay">
                <span>📷</span>
                <small>Change Photo</small>
            </div>
        </div>
    </label>

    <input
        type="file"
        id="avatar-upload"
        accept="image/*"
        onChange={handleAvatarChange}
        hidden
    />

    {avatarError && (
        <p className="profile-avatar-error">
            {avatarError}
        </p>
    )}

    <span className="profile-avatar-hint">
        Click avatar to change photo
    </span>

    {avatar && (
        <button
            type="button"
            className="profile-avatar-remove"
            onClick={handleRemoveAvatar}
        >
            Remove Photo
        </button>
    )}

</div>

                    <h2>{profile.fullName}</h2>
                    <p>{profile.email}</p>

                    <span className="profile-role">Student</span>

                    <div className="profile-card-divider"></div>

                    <div className="profile-card-info">
                        <span>Student ID</span>
                        <strong>{profile.studentId}</strong>
                    </div>

                    <div className="profile-card-info">
                        <span>Department</span>
                        <strong>{profile.department}</strong>
                    </div>

                </div>

                {/* PROFILE DETAILS */}
                <div className="profile-details">

                    <div className="profile-section-header">
                        <div>
                            <h2>Personal Information</h2>
                            <p>Your personal details and contact information.</p>
                        </div>
                    </div>

                    <form onSubmit={handleSave}>

                        <div className="profile-form-grid">

                            <div className="profile-field">
                                <label>Full Name</label>
                                <input
                                    type="text"
                                    name="fullName"
                                    value={formData.fullName}
                                    onChange={handleChange}
                                    disabled={!isEditing}
                                    required
                                />
                            </div>

                            <div className="profile-field">
                                <label>Student ID</label>
                                <input
                                    type="text"
                                    name="studentId"
                                    value={formData.studentId}
                                    disabled
                                />
                            </div>

                            <div className="profile-field">
                                <label>Email Address</label>
                                <input
                                    type="email"
                                    name="email"
                                    value={formData.email}
                                    onChange={handleChange}
                                    disabled={!isEditing}
                                    required
                                />
                            </div>

                            <div className="profile-field">
                                <label>Phone Number</label>
                                <input
                                    type="tel"
                                    name="phone"
                                    value={formData.phone}
                                    onChange={handleChange}
                                    disabled={!isEditing}
                                />
                            </div>

                        </div>

                        {/* ACADEMIC INFORMATION */}
                        <div className="profile-section-header academic-header">
                            <div>
                                <h2>Academic Information</h2>
                                <p>Your current academic details.</p>
                            </div>
                        </div>

                        <div className="profile-form-grid">

                            <div className="profile-field">
                                <label>Department</label>
                                <input
                                    type="text"
                                    name="department"
                                    value={formData.department}
                                    onChange={handleChange}
                                    disabled={!isEditing}
                                />
                            </div>

                            <div className="profile-field">
                                <label>Major</label>
                                <input
                                    type="text"
                                    name="major"
                                    value={formData.major}
                                    onChange={handleChange}
                                    disabled={!isEditing}
                                />
                            </div>

                            <div className="profile-field">
                                <label>Academic Year</label>
                                <input
                                    type="text"
                                    name="academicYear"
                                    value={formData.academicYear}
                                    disabled
                                />
                            </div>

                        </div>

                        {/* FORM ACTIONS */}
                        {isEditing && (
                            <div className="profile-form-actions">

                                <button
                                    type="button"
                                    className="profile-cancel-btn"
                                    onClick={handleCancel}
                                >
                                    Cancel
                                </button>

                                <button
                                    type="submit"
                                    className="profile-save-btn"
                                >
                                    Save Changes
                                </button>

                            </div>
                        )}

                    </form>

                </div>

            </div>

        </div>
    );
}

export default Profile;
