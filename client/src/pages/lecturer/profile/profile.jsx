
import { useState } from "react";
import "./profile.css";

const initialProfile = {
    fullName: "Dr. Nguyen Van B",
    email: "nguyenvanb@eiu.edu.vn",
    phone: "0901 234 567",
    department: "Computer Science",
    position: "Senior Lecturer",
    degree: "Ph.D. in Computer Science",
    specialization: "Artificial Intelligence, Machine Learning",
    office: "Room A2.301",
    bio: "Experienced lecturer with a strong interest in Artificial Intelligence, Machine Learning, and academic research.",
};

function LecturerProfile() {
    const [profile, setProfile] = useState(initialProfile);
    const [formData, setFormData] = useState(initialProfile);
    const [isEditing, setIsEditing] = useState(false);
    const [saved, setSaved] = useState(false);

    // Avatar
    const [avatar, setAvatar] = useState("");
    const [avatarError, setAvatarError] = useState("");

    const handleChange = (e) => {
        const { name, value } = e.target;

        setFormData((previous) => ({
            ...previous,
            [name]: value,
        }));

        setSaved(false);
    };

    const handleAvatarChange = (e) => {
        const file = e.target.files[0];

        if (!file) return;

        if (!file.type.startsWith("image/")) {
            setAvatarError("Please select a valid image file.");
            e.target.value = "";
            return;
        }

        if (file.size > 5 * 1024 * 1024) {
            setAvatarError("Image size must be less than 5MB.");
            e.target.value = "";
            return;
        }

        const reader = new FileReader();

        reader.onloadend = () => {
            setAvatar(reader.result);
            setAvatarError("");
        };

        reader.readAsDataURL(file);

        // Allow selecting the same file again
        e.target.value = "";
    };

    const handleRemoveAvatar = () => {
        setAvatar("");
        setAvatarError("");
    };

    const handleEdit = () => {
        setFormData(profile);
        setIsEditing(true);
        setSaved(false);
    };

    const handleCancel = () => {
        setFormData(profile);
        setIsEditing(false);
        setSaved(false);
    };

    const handleSave = (e) => {
        e.preventDefault();

        if (!formData.fullName.trim() || !formData.email.trim()) {
            return;
        }

        setProfile(formData);
        setIsEditing(false);
        setSaved(true);
    };

    const getInitials = (name) => {
        return name
            .split(" ")
            .slice(-2)
            .map((word) => word[0])
            .join("")
            .toUpperCase();
    };

    return (
        <div className="lecturer-profile">
            <div className="lp-page-header">
                <div>
                    <h1>My Profile</h1>
                    <p>Manage your personal and academic information.</p>
                </div>

                {!isEditing && (
                    <button className="lp-edit-btn" onClick={handleEdit}>
                        <span>✎</span> Edit Profile
                    </button>
                )}
            </div>

            {saved && (
                <div className="lp-success-message">
                    Profile updated successfully.
                </div>
            )}

            <div className="lp-profile-card">
                <div className="lp-cover" />

                <div className="lp-profile-summary">
                    {/* AVATAR */}
                    <div className="lp-avatar-wrapper">
                        <label
                            htmlFor="lecturer-avatar-upload"
                            className="lp-avatar-clickable"
                            title="Change profile picture"
                        >
                            <div className="lp-avatar">
                                {avatar ? (
                                    <img
                                        src={avatar}
                                        alt="Lecturer Profile"
                                        className="lp-avatar-image"
                                    />
                                ) : (
                                    getInitials(profile.fullName)
                                )}

                                <div className="lp-avatar-overlay">
                                    <span>📷</span>
                                    <small>Change Photo</small>
                                </div>
                            </div>
                        </label>

                        <input
                            type="file"
                            id="lecturer-avatar-upload"
                            accept="image/*"
                            onChange={handleAvatarChange}
                            hidden
                        />

                        {avatarError && (
                            <p className="lp-avatar-error">
                                {avatarError}
                            </p>
                        )}

                        <span className="lp-avatar-hint">
                            Click avatar to change photo
                        </span>

                        {avatar && (
                            <button
                                type="button"
                                className="lp-avatar-remove"
                                onClick={handleRemoveAvatar}
                            >
                                Remove Photo
                            </button>
                        )}
                    </div>

                    <div className="lp-summary-info">
                        <h2>{profile.fullName}</h2>
                        <p>{profile.position}</p>
                        <span>{profile.department} Department</span>
                    </div>

                    <div className="lp-member-badge">
                        <span>●</span> Lecturer Account
                    </div>
                </div>
            </div>

            <form onSubmit={handleSave}>
                <div className="lp-section-card">
                    <div className="lp-section-heading">
                        <div>
                            <h2>Personal Information</h2>
                            <p>Your basic contact and personal details.</p>
                        </div>
                    </div>

                    <div className="lp-form-grid">
                        <div className="lp-form-group">
                            <label>Full Name</label>
                            <input
                                name="fullName"
                                value={formData.fullName}
                                onChange={handleChange}
                                disabled={!isEditing}
                                required
                            />
                        </div>

                        <div className="lp-form-group">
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

                        <div className="lp-form-group">
                            <label>Phone Number</label>
                            <input
                                name="phone"
                                value={formData.phone}
                                onChange={handleChange}
                                disabled={!isEditing}
                            />
                        </div>

                        <div className="lp-form-group">
                            <label>Department</label>
                            <input
                                name="department"
                                value={formData.department}
                                onChange={handleChange}
                                disabled={!isEditing}
                            />
                        </div>

                        <div className="lp-form-group lp-full-width">
                            <label>Office Location</label>
                            <input
                                name="office"
                                value={formData.office}
                                onChange={handleChange}
                                disabled={!isEditing}
                            />
                        </div>
                    </div>
                </div>

                <div className="lp-section-card">
                    <div className="lp-section-heading">
                        <div>
                            <h2>Academic Information</h2>
                            <p>Your professional and academic background.</p>
                        </div>
                    </div>

                    <div className="lp-form-grid">
                        <div className="lp-form-group">
                            <label>Academic Position</label>
                            <input
                                name="position"
                                value={formData.position}
                                onChange={handleChange}
                                disabled={!isEditing}
                            />
                        </div>

                        <div className="lp-form-group">
                            <label>Academic Degree</label>
                            <input
                                name="degree"
                                value={formData.degree}
                                onChange={handleChange}
                                disabled={!isEditing}
                            />
                        </div>

                        <div className="lp-form-group lp-full-width">
                            <label>Areas of Specialization</label>
                            <input
                                name="specialization"
                                value={formData.specialization}
                                onChange={handleChange}
                                disabled={!isEditing}
                            />
                        </div>

                        <div className="lp-form-group lp-full-width">
                            <label>About Me</label>
                            <textarea
                                name="bio"
                                rows="4"
                                value={formData.bio}
                                onChange={handleChange}
                                disabled={!isEditing}
                            />
                        </div>
                    </div>
                </div>

                {isEditing && (
                    <div className="lp-form-actions">
                        <button
                            type="button"
                            className="lp-cancel-btn"
                            onClick={handleCancel}
                        >
                            Cancel
                        </button>

                        <button type="submit" className="lp-save-btn">
                            Save Changes
                        </button>
                    </div>
                )}
            </form>
        </div>
    );
}

export default LecturerProfile;
