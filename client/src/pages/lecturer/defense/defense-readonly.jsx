import { useEffect, useState } from "react";
import { defenseApi } from "../../../services/api";
import "./defense.css";

export default function LecturerDefenseReadonly() {
    const [committees, setCommittees] = useState([]);
    const [loading, setLoading] = useState(true);
    const [error, setError] = useState("");

    useEffect(() => {
        const load = async () => {
            try {
                const response = await defenseApi.getMySchedule();
                const data = response.data?.data || response.data || [];
                setCommittees(Array.isArray(data) ? data : []);
            } catch (err) {
                setError(err.response?.data?.message || "Unable to load your defense schedule.");
            } finally {
                setLoading(false);
            }
        };
        load();
    }, []);

    return (
        <div className="lecturer-defense-page">
            <div className="lecturer-defense-header">
                <div>
                    <h1>My Defense Schedule</h1>
                    <p>Defense sessions for topics you supervise and committees where you are Chairman or Reviewer.</p>
                </div>
            </div>
            {error && <div role="alert" className="defense-error">{error}</div>}
            {loading ? <p>Loading your schedule...</p> : committees.length === 0 ? (
                <div className="committee-card"><p>No defense sessions are assigned to you yet.</p></div>
            ) : (
                <div className="defense-committees-list">
                    {committees.map(committee => (
                        <section className="committee-card" key={committee.id}>
                            <div className="committee-card-header">
                                <div>
                                    <h2 className="committee-title">{committee.name}</h2>
                                    <div className="committee-meta">
                                        <span>{new Date(committee.defenseDate).toLocaleDateString()}</span>
                                        {committee.academicYear && <span>{committee.academicYear}</span>}
                                        {committee.semester && <span>{committee.semester}</span>}
                                        <span>{committee.location || "Location not set"}</span>
                                    </div>
                                </div>
                            </div>
                            <div className="committee-members-section">
                                <div className="committee-members-title">Committee members</div>
                                <div className="member-chips">
                                    {(committee.members || []).map(member => (
                                        <span className="member-chip" key={member.id}>
                                            <span>{member.lecturerName}</span>
                                            <span className="member-chip-role">{member.memberRole}</span>
                                        </span>
                                    ))}
                                </div>
                            </div>
                            <h4>Sessions</h4>
                            {(committee.slots || []).length === 0 ? <p>No sessions.</p> : (
                                <table className="defense-slots-table">
                                    <thead><tr><th>Time</th><th>Room</th><th>Topic</th><th>Status</th></tr></thead>
                                    <tbody>
                                        {committee.slots.map(slot => (
                                            <tr key={slot.id}>
                                                <td>{new Date(slot.scheduledTime).toLocaleTimeString([], { hour: "2-digit", minute: "2-digit" })} – {new Date(slot.endTime).toLocaleTimeString([], { hour: "2-digit", minute: "2-digit" })}</td>
                                                <td>{slot.room || "TBA"}</td>
                                                <td>{slot.topicTitle}</td>
                                                <td>{slot.status}</td>
                                            </tr>
                                        ))}
                                    </tbody>
                                </table>
                            )}
                        </section>
                    ))}
                </div>
            )}
        </div>
    );
}