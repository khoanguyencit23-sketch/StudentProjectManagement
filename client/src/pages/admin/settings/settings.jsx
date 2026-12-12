import { useCallback, useEffect, useState } from "react";
import { systemSettingsApi } from "../../../services/api";
import { requestConfirm } from "../../../components/common/confirm-dialog";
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

function dateValue(value) {
    return typeof value === "string" ? value.slice(0, 10) : "";
}

function mapSettings(data) {
    return {
        systemName: data.systemName ?? initialSettings.systemName,
        university: data.university ?? initialSettings.university,
        contactEmail: data.contactEmail ?? initialSettings.contactEmail,
        academicYear: data.academicYear ?? initialSettings.academicYear,
        semester: data.semester ?? initialSettings.semester,
        registrationStart: dateValue(data.registrationStart) || initialSettings.registrationStart,
        registrationEnd: dateValue(data.registrationEnd) || initialSettings.registrationEnd,
        minMembers: Number(data.minMembers ?? initialSettings.minMembers),
        maxMembers: Number(data.maxMembers ?? initialSettings.maxMembers),
        proposalDeadline: dateValue(data.proposalDeadline) || initialSettings.proposalDeadline,
        finalReportDeadline: dateValue(data.finalReportDeadline) || initialSettings.finalReportDeadline,
        emailNotifications: Boolean(data.emailNotifications ?? initialSettings.emailNotifications),
        applicationNotifications: Boolean(data.applicationNotifications ?? initialSettings.applicationNotifications),
        deadlineReminders: Boolean(data.deadlineReminders ?? initialSettings.deadlineReminders),
        systemAnnouncements: Boolean(data.systemAnnouncements ?? initialSettings.systemAnnouncements),
    };
}

function getResponseData(response) {
    return response.data?.data ?? response.data;
}

function Settings() {
    const [settings, setSettings] = useState(initialSettings);
    const [loading, setLoading] = useState(true);
    const [saving, setSaving] = useState(false);
    const [saved, setSaved] = useState(false);
    const [error, setError] = useState("");
    const [notice, setNotice] = useState("");

    const loadSettings = useCallback(async () => {
        setLoading(true);
        setError("");
        setNotice("");
        try {
            const response = await systemSettingsApi.get();
            setSettings(mapSettings(getResponseData(response)));
            setSaved(false);
        } catch (err) {
            setError(err.response?.data?.message || "Unable to load system settings from the server.");
        } finally {
            setLoading(false);
        }
    }, []);

    useEffect(() => {
        loadSettings();
    }, [loadSettings]);

    const handleChange = (event) => {
        const { name, value, type, checked } = event.target;
        setSettings((previous) => ({
            ...previous,
            [name]: type === "checkbox" ? checked : type === "number" ? Number(value) : value,
        }));
        setSaved(false);
        setNotice("");
        setError("");
    };

    const handleSave = async (event) => {
        event?.preventDefault();

        if (settings.minMembers < 1 || settings.maxMembers > 10 || settings.maxMembers < settings.minMembers) {
            setError("Team size must be between 1 and 10, and the maximum must not be smaller than the minimum.");
            setSaved(false);
            return;
        }

        if (settings.registrationEnd < settings.registrationStart) {
            setError("Registration end date must be on or after the start date.");
            setSaved(false);
            return;
        }

        if (!settings.systemName.trim() || !settings.university.trim() || !settings.contactEmail.trim()) {
            setError("System name, university name and contact email are required.");
            setSaved(false);
            return;
        }

        setSaving(true);
        setError("");
        setNotice("");
        try {
            const response = await systemSettingsApi.update({
                systemName: settings.systemName.trim(),
                university: settings.university.trim(),
                contactEmail: settings.contactEmail.trim(),
                academicYear: settings.academicYear,
                semester: settings.semester,
                registrationStart: settings.registrationStart,
                registrationEnd: settings.registrationEnd,
                minMembers: settings.minMembers,
                maxMembers: settings.maxMembers,
                proposalDeadline: settings.proposalDeadline,
                finalReportDeadline: settings.finalReportDeadline,
                emailNotifications: settings.emailNotifications,
                applicationNotifications: settings.applicationNotifications,
                deadlineReminders: settings.deadlineReminders,
                systemAnnouncements: settings.systemAnnouncements,
            });
            setSettings(mapSettings(getResponseData(response)));
            setSaved(true);
            setNotice("Settings saved successfully to the database.");
        } catch (err) {
            setError(err.response?.data?.message || "Unable to save system settings. Please try again.");
            setSaved(false);
        } finally {
            setSaving(false);
        }
    };

    const handleReset = async () => {
        const confirmed = await requestConfirm("Restore the default CPMS settings? Save changes to persist these defaults.", { title: "Restore default settings" });
        if (confirmed) {
            setSettings(initialSettings);
            setSaved(false);
            setError("");
            setNotice("Default values restored in this form. Select Save Settings to store them in the database.");
        }
    };

    return (
        <div className="as-page">
            <div className="as-header">
                <div>
                    <h1>System Settings</h1>
                    <p>Configure and manage your CPMS platform settings.</p>
                </div>
                <button className="as-save-top" type="button" onClick={handleSave} disabled={loading || saving}>
                    {saving ? "Saving…" : "Save Changes"}
                </button>
            </div>

            {loading && <div className="as-loading-message" role="status">Loading settings from the database…</div>}
            {error && <div className="as-error-message" role="alert">{error}</div>}
            {notice && (
                <div className={saved ? "as-success-message" : "as-notice-message"} role="status">
                    {saved ? "✓ " : ""}{notice}
                </div>
            )}

            <form id="system-settings-form" onSubmit={handleSave}>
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
                            <label htmlFor="systemName">System Name</label>
                            <input id="systemName" name="systemName" value={settings.systemName} onChange={handleChange} maxLength={150} required disabled={loading || saving} />
                        </div>
                        <div className="as-form-group">
                            <label htmlFor="university">University Name</label>
                            <input id="university" name="university" value={settings.university} onChange={handleChange} maxLength={200} required disabled={loading || saving} />
                        </div>
                        <div className="as-form-group">
                            <label htmlFor="contactEmail">Contact Email</label>
                            <input id="contactEmail" type="email" name="contactEmail" value={settings.contactEmail} onChange={handleChange} maxLength={256} required disabled={loading || saving} />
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
                            <label htmlFor="academicYear">Academic Year</label>
                            <select id="academicYear" name="academicYear" value={settings.academicYear} onChange={handleChange} disabled={loading || saving}>
                                <option value="2025-2026">2025-2026</option>
                                <option value="2026-2027">2026-2027</option>
                                <option value="2027-2028">2027-2028</option>
                            </select>
                        </div>
                        <div className="as-form-group">
                            <label htmlFor="semester">Current Semester</label>
                            <select id="semester" name="semester" value={settings.semester} onChange={handleChange} disabled={loading || saving}>
                                <option value="Spring 2026">Spring 2026</option>
                                <option value="Summer 2026">Summer 2026</option>
                                <option value="Fall 2026">Fall 2026</option>
                                <option value="Spring 2027">Spring 2027</option>
                            </select>
                        </div>
                        <div className="as-form-group">
                            <label htmlFor="registrationStart">Registration Start Date</label>
                            <input id="registrationStart" type="date" name="registrationStart" value={settings.registrationStart} onChange={handleChange} required disabled={loading || saving} />
                        </div>
                        <div className="as-form-group">
                            <label htmlFor="registrationEnd">Registration End Date</label>
                            <input id="registrationEnd" type="date" name="registrationEnd" value={settings.registrationEnd} onChange={handleChange} required disabled={loading || saving} />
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
                            <label htmlFor="minMembers">Minimum Team Members</label>
                            <input id="minMembers" type="number" name="minMembers" min="1" max="10" value={settings.minMembers} onChange={handleChange} required disabled={loading || saving} />
                        </div>
                        <div className="as-form-group">
                            <label htmlFor="maxMembers">Maximum Team Members</label>
                            <input id="maxMembers" type="number" name="maxMembers" min="1" max="10" value={settings.maxMembers} onChange={handleChange} required disabled={loading || saving} />
                        </div>
                        <div className="as-form-group">
                            <label htmlFor="proposalDeadline">Proposal Submission Deadline</label>
                            <input id="proposalDeadline" type="date" name="proposalDeadline" value={settings.proposalDeadline} onChange={handleChange} required disabled={loading || saving} />
                        </div>
                        <div className="as-form-group">
                            <label htmlFor="finalReportDeadline">Final Report Deadline</label>
                            <input id="finalReportDeadline" type="date" name="finalReportDeadline" value={settings.finalReportDeadline} onChange={handleChange} required disabled={loading || saving} />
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
                        <label className="as-toggle-row" htmlFor="emailNotifications">
                            <div>
                                <strong>Email Notifications</strong>
                                <span>Receive general system notifications through email.</span>
                            </div>
                            <input id="emailNotifications" type="checkbox" name="emailNotifications" checked={settings.emailNotifications} onChange={handleChange} disabled={loading || saving} />
                        </label>
                        <label className="as-toggle-row" htmlFor="applicationNotifications">
                            <div>
                                <strong>Application Notifications</strong>
                                <span>Get notified when students submit applications.</span>
                            </div>
                            <input id="applicationNotifications" type="checkbox" name="applicationNotifications" checked={settings.applicationNotifications} onChange={handleChange} disabled={loading || saving} />
                        </label>
                        <label className="as-toggle-row" htmlFor="deadlineReminders">
                            <div>
                                <strong>Deadline Reminders</strong>
                                <span>Send reminders about upcoming project deadlines.</span>
                            </div>
                            <input id="deadlineReminders" type="checkbox" name="deadlineReminders" checked={settings.deadlineReminders} onChange={handleChange} disabled={loading || saving} />
                        </label>
                        <label className="as-toggle-row" htmlFor="systemAnnouncements">
                            <div>
                                <strong>System Announcements</strong>
                                <span>Display important system-wide announcements.</span>
                            </div>
                            <input id="systemAnnouncements" type="checkbox" name="systemAnnouncements" checked={settings.systemAnnouncements} onChange={handleChange} disabled={loading || saving} />
                        </label>
                    </div>
                </section>

                <div className="as-bottom-actions">
                    <button type="button" className="as-reset-btn" onClick={handleReset} disabled={loading || saving}>
                        Reset to Default
                    </button>
                    <button type="submit" className="as-save-btn" disabled={loading || saving}>
                        {saving ? "Saving…" : "Save Settings"}
                    </button>
                </div>
            </form>
        </div>
    );
}

export default Settings;
