import { useState, useEffect } from "react";
import { defenseApi, topicApi } from "../../../services/api";
import "./defense.css";

export default function LecturerDefense() {
    const [committees, setCommittees] = useState([]);
    const [loading, setLoading] = useState(true);
    const [error, setError] = useState("");
    const [successMsg, setSuccessMsg] = useState("");

    // Create Committee Modal
    const [isCreateCommModalOpen, setIsCreateCommModalOpen] = useState(false);
    const [newCommName, setNewCommName] = useState("");
    const [newCommDate, setNewCommDate] = useState("");
    const [newAcademicYear, setNewAcademicYear] = useState("");
    const [newSemester, setNewSemester] = useState("Semester 1");
    const [newCommLocation, setNewCommLocation] = useState("");
    const [newCommNote, setNewCommNote] = useState("");
    const [submittingComm, setSubmittingComm] = useState(false);
    const [isAddMemberModalOpen, setIsAddMemberModalOpen] = useState(false);
    const [lecturers, setLecturers] = useState([]);
    const [selectedLecturerId, setSelectedLecturerId] = useState("");
    const [selectedMemberRole, setSelectedMemberRole] = useState("Chairman");

    // Assign Slot Modal
    const [isAssignSlotModalOpen, setIsAssignSlotModalOpen] = useState(false);
    const [targetCommitteeId, setTargetCommitteeId] = useState("");
    const [availableTopics, setAvailableTopics] = useState([]);
    const [selectedTopicId, setSelectedTopicId] = useState("");
    const [registrations, setRegistrations] = useState([]);
    const [selectedRegId, setSelectedRegId] = useState("");
    const [scheduledTime, setScheduledTime] = useState("");
    const [room, setRoom] = useState("");
    const [submittingSlot, setSubmittingSlot] = useState(false);

    const loadCommittees = async () => {
        setLoading(true);
        setError("");
        try {
            const res = await defenseApi.getCommittees();
            const data = res.data?.data || res.data || [];
            setCommittees(data);
        } catch (err) {
            setError(err.response?.data?.message || "Failed to load defense committees.");
        } finally {
            setLoading(false);
        }
    };

    const loadLecturers = async () => {
        try {
            const res = await topicApi.getSupervisors();
            const items = res.data?.data || res.data || [];
            setLecturers(Array.isArray(items) ? items : []);
        } catch {
            setLecturers([]);
        }
    };
    const loadTopics = async () => {
        try {
            const res = await topicApi.getTopics();
            const items = res.data?.data?.items || res.data?.items || res.data || [];
            setAvailableTopics(items);
            if (items.length > 0) {
                setSelectedTopicId(items[0].id);
            }
        } catch (err) {
            console.error("Failed to load topics:", err);
        }
    };

    const loadTopicRegistrations = async (topicId) => {
        try {
            const res = await topicApi.getRegistrations(topicId);
            const items = res.data?.data || res.data || [];
            const approved = items.filter(r => r.status === 1 || r.status === "Approved");
            setRegistrations(approved);
            if (approved.length > 0) {
                setSelectedRegId(approved[0].id);
            } else {
                setSelectedRegId("");
            }
        } catch (err) {
            console.error("Failed to load registrations:", err);
        }
    };

    useEffect(() => {
        loadCommittees();
        loadTopics();
        loadLecturers();
    }, []);

    useEffect(() => {
        if (selectedTopicId) {
            loadTopicRegistrations(selectedTopicId);
        } else {
            setRegistrations([]);
        }
    }, [selectedTopicId]);

    const handleCreateCommittee = async (e) => {
        e.preventDefault();
        setSubmittingComm(true);
        setError("");
        setSuccessMsg("");

        try {
            await defenseApi.createCommittee({
                name: newCommName.trim(),
                defenseDate: newCommDate,
                academicYear: newAcademicYear.trim(),
                semester: newSemester,
                location: newCommLocation.trim(),
                note: newCommNote.trim(),
                members: []
            });
            setSuccessMsg("Defense committee created successfully.");
            setIsCreateCommModalOpen(false);
            setNewCommName("");
            setNewCommDate("");
            setNewAcademicYear("");
            setNewSemester("Semester 1");
            setNewCommLocation("");
            setNewCommNote("");
            loadCommittees();
        } catch (err) {
            setError(err.response?.data?.message || "Failed to create committee.");
        } finally {
            setSubmittingComm(false);
        }
    };

    const handleDeleteCommittee = async (id) => {
        if (!window.confirm("Are you sure you want to delete this defense committee?")) return;
        try {
            await defenseApi.deleteCommittee(id);
            setSuccessMsg("Defense committee deleted successfully.");
            loadCommittees();
        } catch (err) {
            setError(err.response?.data?.message || "Failed to delete committee.");
        }
    };

    const handleOpenAddMember = (committeeId) => {
        setTargetCommitteeId(committeeId);
        setSelectedLecturerId("");
        setSelectedMemberRole("Chairman");
        setIsAddMemberModalOpen(true);
    };

    const handleAddMember = async (e) => {
        e.preventDefault();
        if (!selectedLecturerId) {
            setError("Select a Lecturer for this committee role.");
            return;
        }
        try {
            await defenseApi.addMember(targetCommitteeId, { lecturerId: selectedLecturerId, memberRole: selectedMemberRole });
            setSuccessMsg("Committee role assigned.");
            setIsAddMemberModalOpen(false);
            await loadCommittees();
        } catch (err) {
            setError(err.response?.data?.message || "Unable to assign this committee role.");
        }
    };
    const handleOpenAssignSlot = (commId) => {
        setTargetCommitteeId(commId);
        setScheduledTime("");
        setRoom("");
        setIsAssignSlotModalOpen(true);
    };

    const handleAssignSlot = async (e) => {
        e.preventDefault();
        if (!selectedRegId) {
            setError("Please select an approved topic registration.");
            return;
        }

        setSubmittingSlot(true);
        setError("");
        setSuccessMsg("");

        try {
            await defenseApi.assignSlot(targetCommitteeId, {
                topicRegistrationId: selectedRegId,
                scheduledTime: new Date(scheduledTime).toISOString(),
                room: room.trim()
            });

            setSuccessMsg("Defense slot assigned successfully.");
            setIsAssignSlotModalOpen(false);
            loadCommittees();
        } catch (err) {
            setError(err.response?.data?.message || "Failed to assign defense slot.");
        } finally {
            setSubmittingSlot(false);
        }
    };

    const handleUpdateSlotStatus = async (slotId, newStatus) => {
        try {
            await defenseApi.updateSlotStatus(slotId, { status: newStatus });
            setSuccessMsg("Slot status updated.");
            loadCommittees();
        } catch (err) {
            setError(err.response?.data?.message || "Failed to update slot status.");
        }
    };

    return (
        <div className="lecturer-defense-page">
            <div className="lecturer-defense-header">
                <div>
                    <h1>Defense Committees & Schedules</h1>
                    <p>Organize defense councils, schedule presentations and assign project defense slots.</p>
                </div>
                <button
                    className="action-btn primary"
                    style={{ padding: "10px 18px", fontSize: "14px" }}
                    onClick={() => setIsCreateCommModalOpen(true)}
                >
                    + Create Committee
                </button>
            </div>

            {error && (
                <div style={{ padding: "12px 16px", background: "#fee2e2", color: "#b91c1c", borderRadius: "8px", marginBottom: "20px" }}>
                    {error}
                </div>
            )}
            {successMsg && (
                <div style={{ padding: "12px 16px", background: "#dcfce7", color: "#15803d", borderRadius: "8px", marginBottom: "20px" }}>
                    {successMsg}
                </div>
            )}

            {loading ? (
                <p style={{ color: "#64748b" }}>Loading defense committees...</p>
            ) : committees.length === 0 ? (
                <div className="committee-card" style={{ textAlign: "center", padding: "40px 20px" }}>
                    <p style={{ color: "#64748b", margin: 0 }}>No defense committees scheduled yet.</p>
                    <button
                        className="action-btn primary"
                        style={{ marginTop: "15px" }}
                        onClick={() => setIsCreateCommModalOpen(true)}
                    >
                        Create First Committee
                    </button>
                </div>
            ) : (
                <div className="defense-committees-list">
                    {committees.map((comm) => (
                        <div key={comm.id} className="committee-card">
                            <div className="committee-card-header">
                                <div>
                                    <div className="committee-title">{comm.name}</div>
                                    <div className="committee-meta">
                                        <span>📅 {new Date(comm.defenseDate).toLocaleDateString()}</span>
                                        <span>📍 Location: {comm.location || "TBA"}</span>
                                        {comm.note && <span>💬 {comm.note}</span>}
                                    </div>
                                </div>
                                <div style={{ display: "flex", gap: "8px" }}>
                                    <button
                                        className="action-btn"
                                        onClick={() => handleOpenAddMember(comm.id)}
                                        disabled={(comm.members?.length || 0) >= 3}
                                    >
                                        + Assign Role
                                    </button>
                                    <button
                                        className="action-btn primary"
                                        onClick={() => handleOpenAssignSlot(comm.id)}
                                        disabled={(comm.members?.length || 0) !== 3}
                                        title={(comm.members?.length || 0) !== 3 ? "Assign all three committee roles first" : "Assign a 20-minute slot"}
                                    >
                                        + Assign Slot
                                    </button>
                                    <button
                                        className="action-btn danger"
                                        onClick={() => handleDeleteCommittee(comm.id)}
                                    >
                                        Delete
                                    </button>
                                </div>
                            </div>

                            <div className="committee-members-section">
                                <div className="committee-members-title">
                                    <span>Council Members ({comm.members?.length || 0})</span>
                                </div>
                                <div className="member-chips">
                                    {comm.members && comm.members.length > 0 ? (
                                        comm.members.map((m) => (
                                            <span key={m.id} className="member-chip">
                                                <span>👤 {m.lecturerName}</span>
                                                <span className="member-chip-role">{m.memberRole}</span>
                                            </span>
                                        ))
                                    ) : (
                                        <span style={{ color: "#94a3b8", fontSize: "13px" }}>No members assigned yet.</span>
                                    )}
                                </div>
                            </div>

                            <div>
                                <h4 style={{ margin: "14px 0 8px 0", color: "#334155", fontSize: "14px" }}>
                                    Scheduled Defense Slots ({comm.slots?.length || 0})
                                </h4>
                                {comm.slots && comm.slots.length > 0 ? (
                                    <table className="defense-slots-table">
                                        <thead>
                                            <tr>
                                                <th>Start</th>
                                                <th>End</th>
                                                <th>Room</th>
                                                <th>Student</th>
                                                <th>Topic</th>
                                                <th>Status</th>
                                                <th>Actions</th>
                                            </tr>
                                        </thead>
                                        <tbody>
                                            {comm.slots.map((slot) => (
                                                <tr key={slot.id}>
                                                    <td><strong>{new Date(slot.scheduledTime).toLocaleTimeString([], { hour: '2-digit', minute: '2-digit' })}</strong></td>
                                                    <td>{new Date(slot.endTime).toLocaleTimeString([], { hour: '2-digit', minute: '2-digit' })}</td>
                                                    <td>{slot.room || "TBA"}</td>
                                                    <td><strong>{slot.studentName}</strong></td>
                                                    <td style={{ color: "#475569" }}>{slot.topicTitle}</td>
                                                    <td>
                                                        <span className={`slot-status-badge ${slot.status}`}>
                                                            {slot.status}
                                                        </span>
                                                    </td>
                                                    <td>
                                                        <select
                                                            value={slot.status}
                                                            onChange={(e) => handleUpdateSlotStatus(slot.id, e.target.value)}
                                                            style={{ padding: "4px 8px", borderRadius: "4px", fontSize: "12px", border: "1px solid #cbd5e1" }}
                                                        >
                                                            <option value="Scheduled">Scheduled</option>
                                                            <option value="Completed">Completed</option>
                                                            <option value="Cancelled">Cancelled</option>
                                                        </select>
                                                    </td>
                                                </tr>
                                            ))}
                                        </tbody>
                                    </table>
                                ) : (
                                    <p style={{ color: "#94a3b8", fontSize: "13px", margin: "8px 0" }}>
                                        No defense presentations assigned to this council yet.
                                    </p>
                                )}
                            </div>
                        </div>
                    ))}
                </div>
            )}

            {/* Modal Create Committee */}
            {isCreateCommModalOpen && (
                <div className="modal-overlay">
                    <div className="modal-content">
                        <div className="modal-header">
                            <h2>Create Defense Committee</h2>
                            <button className="modal-close-btn" onClick={() => setIsCreateCommModalOpen(false)}>✕</button>
                        </div>
                        <form onSubmit={handleCreateCommittee}>
                            <div className="form-group">
                                <label>Committee Name *</label>
                                <input
                                    type="text"
                                    required
                                    value={newCommName}
                                    onChange={(e) => setNewCommName(e.target.value)}
                                    placeholder="e.g. Software Engineering Defense Council 1"
                                />
                            </div>
                            <div className="form-group">
                                <label>Defense Date *</label>
                                <input
                                    type="date"
                                    required
                                    value={newCommDate}
                                    onChange={(e) => setNewCommDate(e.target.value)}
                                />
                            </div>
                            <div className="form-group">
                                <label>Academic Year *</label>
                                <input type="text" required maxLength={20} value={newAcademicYear}
                                    onChange={(e) => setNewAcademicYear(e.target.value)} placeholder="e.g. 2026-2027" />
                            </div>
                            <div className="form-group">
                                <label>Semester *</label>
                                <select value={newSemester} onChange={(e) => setNewSemester(e.target.value)}>
                                    <option value="Semester 1">Semester 1</option>
                                    <option value="Semester 2">Semester 2</option>
                                    <option value="Summer">Summer</option>
                                </select>
                            </div>
                            <div className="form-group">
                                <label>Location / Building</label>
                                <input
                                    type="text"
                                    value={newCommLocation}
                                    onChange={(e) => setNewCommLocation(e.target.value)}
                                    placeholder="e.g. Building 1, Hall B"
                                />
                            </div>
                            <div className="form-group">
                                <label>Note</label>
                                <textarea
                                    value={newCommNote}
                                    onChange={(e) => setNewCommNote(e.target.value)}
                                    placeholder="Optional instructions or council requirements..."
                                />
                            </div>
                            <div className="modal-actions">
                                <button
                                    type="button"
                                    className="action-btn"
                                    style={{ background: "#f1f5f9", color: "#475569" }}
                                    onClick={() => setIsCreateCommModalOpen(false)}
                                >
                                    Cancel
                                </button>
                                <button
                                    type="submit"
                                    className="action-btn primary"
                                    disabled={submittingComm}
                                >
                                    {submittingComm ? "Creating..." : "Create Committee"}
                                </button>
                            </div>
                        </form>
                    </div>
                </div>
            )}

            {isAddMemberModalOpen && (
                <div className="modal-overlay">
                    <div className="modal-content">
                        <div className="modal-header">
                            <h2>Assign Committee Role</h2>
                            <button className="modal-close-btn" onClick={() => setIsAddMemberModalOpen(false)}>✕</button>
                        </div>
                        <form onSubmit={handleAddMember}>
                            <div className="form-group">
                                <label>Committee Role *</label>
                                <select value={selectedMemberRole} onChange={(e) => setSelectedMemberRole(e.target.value)}>
                                    <option value="Chairman">Chairman</option>
                                    <option value="Reviewer">Reviewer</option>
                                    <option value="Supervisor">Supervisor</option>
                                </select>
                            </div>
                            <div className="form-group">
                                <label>Approved Lecturer *</label>
                                <select value={selectedLecturerId} onChange={(e) => setSelectedLecturerId(e.target.value)} required>
                                    <option value="">Select a Lecturer</option>
                                    {lecturers.map(lecturer => (
                                        <option value={lecturer.id} key={lecturer.id}>
                                            {lecturer.fullName} ({lecturer.email})
                                        </option>
                                    ))}
                                </select>
                            </div>
                            <p>Each committee must contain three different lecturers. The Supervisor role must match the selected topic’s assigned Supervisor.</p>
                            <div className="modal-actions">
                                <button type="button" className="action-btn" onClick={() => setIsAddMemberModalOpen(false)}>Cancel</button>
                                <button type="submit" className="action-btn primary">Assign Role</button>
                            </div>
                        </form>
                    </div>
                </div>
            )}
            {/* Modal Assign Slot */}
            {isAssignSlotModalOpen && (
                <div className="modal-overlay">
                    <div className="modal-content">
                        <div className="modal-header">
                            <h2>Assign Defense Slot</h2>
                            <button className="modal-close-btn" onClick={() => setIsAssignSlotModalOpen(false)}>✕</button>
                        </div>
                        <form onSubmit={handleAssignSlot}>
                            <div className="form-group">
                                <label>Select Capstone Topic *</label>
                                <select
                                    value={selectedTopicId}
                                    onChange={(e) => setSelectedTopicId(e.target.value)}
                                >
                                    {availableTopics.map(t => (
                                        <option key={t.id} value={t.id}>{t.title}</option>
                                    ))}
                                </select>
                            </div>

                            <div className="form-group">
                                <label>Select Approved Student *</label>
                                {registrations.length === 0 ? (
                                    <p style={{ color: "#ef4444", fontSize: "13px" }}>
                                        No approved student registrations available for this topic.
                                    </p>
                                ) : (
                                    <select
                                        value={selectedRegId}
                                        onChange={(e) => setSelectedRegId(e.target.value)}
                                    >
                                        {registrations.map(r => (
                                            <option key={r.id} value={r.id}>
                                                {r.studentName} ({r.studentEmail})
                                            </option>
                                        ))}
                                    </select>
                                )}
                            </div>

                            <div className="form-group">
                                <label>Scheduled Presentation Time *</label>
                                <input
                                    type="datetime-local"
                                    required
                                    value={scheduledTime}
                                    onChange={(e) => setScheduledTime(e.target.value)}
                                />
                            </div>

                            <div className="form-group">
                                <p>Each session lasts exactly 20 minutes. The end time is calculated automatically.</p>
                                <label>Room / Venue *</label>
                                <input
                                    type="text"
                                    required
                                    value={room}
                                    onChange={(e) => setRoom(e.target.value)}
                                    placeholder="e.g. Room 402, Meeting Room A"
                                />
                            </div>

                            <div className="modal-actions">
                                <button
                                    type="button"
                                    className="action-btn"
                                    style={{ background: "#f1f5f9", color: "#475569" }}
                                    onClick={() => setIsAssignSlotModalOpen(false)}
                                >
                                    Cancel
                                </button>
                                <button
                                    type="submit"
                                    className="action-btn primary"
                                    disabled={submittingSlot || registrations.length === 0}
                                >
                                    {submittingSlot ? "Scheduling..." : "Assign Slot"}
                                </button>
                            </div>
                        </form>
                    </div>
                </div>
            )}
        </div>
    );
}
