import { useCallback, useEffect, useState } from "react";
import { Link } from "react-router-dom";
import { defenseApi } from "../../../services/api";
import "./defense.css";

const unwrap = (response) => response?.data?.data ?? response?.data ?? [];
const formatDate = (value) => value ? new Date(value).toLocaleDateString() : "—";
const formatTime = (value) => value ? new Date(value).toLocaleTimeString([], { hour: "2-digit", minute: "2-digit" }) : "—";

export default function LecturerDefense() {
    const [committees, setCommittees] = useState([]);
    const [loading, setLoading] = useState(true);
    const [error, setError] = useState("");

    const loadCommittees = useCallback(async () => {
        setLoading(true);
        setError("");
        try {
            const response = await defenseApi.getCommittees();
            const items = unwrap(response);
            setCommittees(Array.isArray(items) ? items : []);
        } catch (requestError) {
            setError(requestError.response?.data?.message || "Unable to load your assigned defense schedules.");
            setCommittees([]);
        } finally {
            setLoading(false);
        }
    }, []);

    useEffect(() => { loadCommittees(); }, [loadCommittees]);

    return (
        <div className="lecturer-defense-page">
            <div className="lecturer-defense-header">
                <div>
                    <h1>My Defense Schedule</h1>
                    <p>View defense sessions for committees you serve on and projects you supervise.</p>
                </div>
                <Link to="/lecturer/grading" className="action-btn primary" style={{ textDecoration: "none", padding: "10px 16px" }}>
                    Open Grading & Evaluation
                </Link>
            </div>

            {error && <div role="alert" style={{ padding: 12, marginBottom: 18, borderRadius: 8, color: "#991b1b", background: "#fee2e2" }}>{error}</div>}

            {loading ? <p style={{ color: "#64748b" }}>Loading your defense schedule…</p> : committees.length === 0 ? (
                <div className="committee-card" style={{ textAlign: "center", padding: 36 }}>
                    <h2 style={{ marginTop: 0, color: "#1e293b" }}>No assigned defense sessions</h2>
                    <p style={{ marginBottom: 0, color: "#64748b" }}>When you are assigned to a committee or supervise a project with a scheduled defense, it will appear here.</p>
                </div>
            ) : (
                <div className="defense-committees-list">
                    {committees.map((committee) => (
                        <section className="committee-card" key={committee.id}>
                            <div className="committee-card-header">
                                <div>
                                    <div className="committee-title">{committee.name}</div>
                                    <div className="committee-meta" style={{ flexWrap: "wrap" }}>
                                        <span>📅 {formatDate(committee.defenseDate)}</span>
                                        <span>📍 {committee.location || "Location to be confirmed"}</span>
                                    </div>
                                    {committee.note && <p style={{ margin: "8px 0 0", color: "#64748b", fontSize: 13 }}>{committee.note}</p>}
                                </div>
                                <span style={{ ...statusPill, background: "#eff6ff", color: "#1d4ed8" }}>{(committee.slots || []).length} session(s)</span>
                            </div>

                            <div className="committee-members-section">
                                <div className="committee-members-title">Committee members</div>
                                <div className="member-chips">
                                    {(committee.members || []).map((member) => (
                                        <span className="member-chip" key={member.id}>
                                            <span>{member.lecturerName || "Lecturer"}</span>
                                            <span className="member-chip-role">{member.memberRole}</span>
                                        </span>
                                    ))}
                                </div>
                            </div>

                            <div style={{ overflowX: "auto" }}>
                                <table className="defense-slots-table">
                                    <thead><tr><th>Time</th><th>Topic</th><th>Room</th><th>Students</th><th>Status</th></tr></thead>
                                    <tbody>
                                        {(committee.slots || []).map((slot) => (
                                            <tr key={slot.id}>
                                                <td style={{ whiteSpace: "nowrap" }}>{formatTime(slot.scheduledTime)}–{formatTime(slot.endTime)}</td>
                                                <td>{slot.topicTitle || "Topic"}</td>
                                                <td>{slot.room || "TBA"}</td>
                                                <td>{Array.isArray(slot.studentNames) && slot.studentNames.length ? slot.studentNames.join(", ") : `${(slot.studentResults || []).length} student(s)`}</td>
                                                <td><span className={`slot-status-badge ${slot.status || "Scheduled"}`}>{slot.status || "Scheduled"}</span></td>
                                            </tr>
                                        ))}
                                        {(committee.slots || []).length === 0 && <tr><td colSpan={5} style={{ color: "#64748b", textAlign: "center" }}>No sessions visible for this committee.</td></tr>}
                                    </tbody>
                                </table>
                            </div>
                        </section>
                    ))}
                </div>
            )}
        </div>
    );
}

const statusPill = { display: "inline-block", padding: "5px 9px", borderRadius: 999, fontSize: 12, fontWeight: 700, whiteSpace: "nowrap" };
