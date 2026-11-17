
import { useState } from "react";
import "./settings.css";

const initialSettings = {
    systemName: "Capstone Project Management System",
    university: "Eastern International University",
    contactEmail: "cpms@eiu.edu.vn",

    academicYear: "2026-2027",
    semester: "Fall 2026",
    registrationStart: "2026-11-20",
    registrationEnd: "2026-12-20",

    minMembers: 2,
    maxMembers: 4,
    proposalDeadline: "2026-12-25",
    finalReportDeadline: "2027-05-30",

    emailNotifications: true,
    applicationNotifications: true,
    deadlineReminders: true,
    systemAnnouncements: false,
};

function Settings() {
    const [settings, setSettings] = useState(initialSettings);
    const [saved, setSaved] = useState(false);

    const handleChange = (event) => {
        const { name, value, type, checked } = event.target;

        setSettings((previous) => ({
            ...previous,
            [name]:
                type === "checkbox"
                    ? checked
                    : type === "number"
                      ? Number(value)
                      : value,
        }));

        setSaved(false);
    };

    const handleSave = (event) => {
        event.preventDefault();

        if (settings.minMembers < 1 || settings.maxMembers < settings.minMembers) {
            alert("Please enter a valid team size.");
            return;
        }

        if (settings.registrationEnd < settings.registrationStart) {
            alert("Registration end date must be after start date.");
            return;
        }

        setSaved(true);
    };

    const handleReset = () => {
        const confirmed = window.confirm(
            "Are you sure you want to reset all settings?"
        );

        if (confirmed) {
            setSettings(initialSettings);
            setSaved(false);
        }
    };

    return (
        <div className="as-page">
            <div className="as-header">
                <div>
                    <h1>System Settings</h1>
                    <p>Configure and manage your CPMS platform settings.</p>
                </div>

                <button className="as-save-top" onClick={handleSave}>
                    Save Changes
                </button>
            </div>

            {saved && (
                <div className="as-success-message">
                    ✓ Settings saved successfully.
                </div>
            )}

            <form onSubmit={handleSave}>
                <section className="as-section">
                    <div className="as-section-heading">
                        <div className="as-section-icon">⚙</div>
                        <div>
                            <h2>General Settings</h2>
                            <p>Basic information about your CPMS platform.</p>
                        </div>
                    </div>

                    <div className="as-form-grid">
                        <div className="as-form-group">
                            <label>System Name</label>
                            <input
                                name="systemName"
                                value={settings.systemName}
                                onChange={handleChange}
                            />
                        </div>

                        <div className="as-form-group">
                            <label>University Name</label>
                            <input
                                name="university"
                                value={settings.university}
                                onChange={handleChange}
                            />
                        </div>

                        <div className="as-form-group">
                            <label>Contact Email</label>
                            <input
                                type="email"
                                name="contactEmail"
                                value={settings.contactEmail}
                                onChange={handleChange}
                            />
                        </div>
                    </div>
                </section>

                <section className="as-section">
                    <div className="as-section-heading">
                        <div className="as-section-icon purple">📅</div>
                        <div>
                            <h2>Academic Settings</h2>
                            <p>Manage academic year, semester and registration period.</p>
                        </div>
                    </div>

                    <div className="as-form-grid">
                        <div className="as-form-group">
                            <label>Academic Year</label>
                            <select
                                name="academicYear"
                                value={settings.academicYear}
                                onChange={handleChange}
                            >
                                <option value="2025-2026">2025-2026</option>
                                <option value="2026-2027">2026-2027</option>
                                <option value="2027-2028">2027-2028</option>
                            </select>
                        </div>

                        <div className="as-form-group">
                            <label>Current Semester</label>
                            <select
                                name="semester"
                                value={settings.semester}
                                onChange={handleChange}
                            >
                                <option value="Spring 2026">Spring 2026</option>
                                <option value="Summer 2026">Summer 2026</option>
                                <option value="Fall 2026">Fall 2026</option>
                                <option value="Spring 2027">Spring 2027</option>
                            </select>
                        </div>

                        <div className="as-form-group">
                            <label>Registration Start Date</label>
                            <input
                                type="date"
                                name="registrationStart"
                                value={settings.registrationStart}
                                onChange={handleChange}
                            />
                        </div>

                        <div className="as-form-group">
                            <label>Registration End Date</label>
                            <input
                                type="date"
                                name="registrationEnd"
                                value={settings.registrationEnd}
                                onChange={handleChange}
                            />
                        </div>
                    </div>
                </section>

                <section className="as-section">
                    <div className="as-section-heading">
                        <div className="as-section-icon orange">📋</div>
                        <div>
                            <h2>Project Settings</h2>
                            <p>Configure project team requirements and deadlines.</p>
                        </div>
                    </div>

                    <div className="as-form-grid">
                        <div className="as-form-group">
                            <label>Minimum Team Members</label>
                            <input
                                type="number"
                                name="minMembers"
                                min="1"
                                max="10"
                                value={settings.minMembers}
                                onChange={handleChange}
                            />
                        </div>

                        <div className="as-form-group">
                            <label>Maximum Team Members</label>
                            <input
                                type="number"
                                name="maxMembers"
                                min="1"
                                max="10"
                                value={settings.maxMembers}
                                onChange={handleChange}
                            />
                        </div>

                        <div className="as-form-group">
                            <label>Proposal Submission Deadline</label>
                            <input
                                type="date"
                                name="proposalDeadline"
                                value={settings.proposalDeadline}
                                onChange={handleChange}
                            />
                        </div>

                        <div className="as-form-group">
                            <label>Final Report Deadline</label>
                            <input
                                type="date"
                                name="finalReportDeadline"
                                value={settings.finalReportDeadline}
                                onChange={handleChange}
                            />
                        </div>
                    </div>
                </section>

                <section className="as-section">
                    <div className="as-section-heading">
                        <div className="as-section-icon green">🔔</div>
                        <div>
                            <h2>Notification Settings</h2>
                            <p>Choose which notifications should be enabled.</p>
                        </div>
                    </div>

                    <div className="as-notification-list">
                        <label className="as-toggle-row">
                            <div>
                                <strong>Email Notifications</strong>
                                <span>Receive general system notifications through email.</span>
                            </div>
                            <input
                                type="checkbox"
                                name="emailNotifications"
                                checked={settings.emailNotifications}
                                onChange={handleChange}
                            />
                        </label>

                        <label className="as-toggle-row">
                            <div>
                                <strong>Application Notifications</strong>
                                <span>Get notified when students submit applications.</span>
                            </div>
                            <input
                                type="checkbox"
                                name="applicationNotifications"
                                checked={settings.applicationNotifications}
                                onChange={handleChange}
                            />
                        </label>

                        <label className="as-toggle-row">
                            <div>
                                <strong>Deadline Reminders</strong>
                                <span>Send reminders about upcoming project deadlines.</span>
                            </div>
                            <input
                                type="checkbox"
                                name="deadlineReminders"
                                checked={settings.deadlineReminders}
                                onChange={handleChange}
                            />
                        </label>

                        <label className="as-toggle-row">
                            <div>
                                <strong>System Announcements</strong>
                                <span>Display important system-wide announcements.</span>
                            </div>
                            <input
                                type="checkbox"
                                name="systemAnnouncements"
                                checked={settings.systemAnnouncements}
                                onChange={handleChange}
                            />
                        </label>
                    </div>
                </section>

                <div className="as-bottom-actions">
                    <button
                        type="button"
                        className="as-reset-btn"
                        onClick={handleReset}
                    >
                        Reset to Default
                    </button>

                    <button type="submit" className="as-save-btn">
                        Save Settings
                    </button>
                </div>
            </form>
        </div>
    );
}

export default Settings;
