import { useState, useEffect } from "react";
import { defenseApi } from "../../../services/api";
import "./defense.css";

export default function StudentDefense() {
    const [schedule, setSchedule] = useState(null);
    const [loading, setLoading] = useState(true);
    const [error, setError] = useState("");

    const loadMyDefenseSchedule = async () => {
        setLoading(true);
        setError("");
        try {
            // The API returns only active defense slots in which this student's scheduled
            // roster entry exists. Do not re-check current group membership here: membership
            // can change after the defense roster has been frozen.
            const commRes = await defenseApi.getCommittees();
            const committees = commRes.data?.data || commRes.data || [];
            const currentUserId = JSON.parse(localStorage.getItem("user") || "{}").userId;

            let foundSlot = null;
            let foundComm = null;
            for (const comm of committees) {
                const match = (comm.slots || []).find((slot) =>
                    slot.status?.toLowerCase() !== "cancelled" &&
                    (slot.studentResults || []).some((result) => String(result.studentId).toLowerCase() === String(currentUserId).toLowerCase())
                );
                if (match) {
                    foundSlot = match;
                    foundComm = comm;
                    break;
                }
            }

            if (foundSlot && foundComm) {
                setSchedule({
                    committeeName: foundComm.name,
                    defenseDate: foundComm.defenseDate,
                    location: foundComm.location,
                    note: foundComm.note,
                    members: foundComm.members || [],
                    scheduledTime: foundSlot.scheduledTime,
                    endTime: foundSlot.endTime,
                    studentNames: foundSlot.studentNames || [],
                    studentResult: (foundSlot.studentResults || []).find((result) => String(result.studentId).toLowerCase() === String(currentUserId).toLowerCase()),
                    room: foundSlot.room,
                    status: foundSlot.status,
                    topicTitle: foundSlot.topicTitle
                });
            } else {
                setSchedule(null);
            }
        } catch (err) {
            setError(err.response?.data?.message || "Failed to load defense schedule.");
        } finally {
            setLoading(false);
        }
    };

    useEffect(() => {
        loadMyDefenseSchedule();
    }, []);

    return (
        <div className="student-defense-page" style={{ width: "100%" }}>
            <div style={{ marginBottom: "25px" }}>
                <h1 style={{ color: "#172554", fontSize: "25px", marginBottom: "8px" }}>Defense Schedule</h1>
                <p style={{ color: "#64748b", fontSize: "14px" }}>
                    Track your capstone project defense council, venue, and presentation schedule.
                </p>
            </div>

            {error && (
                <div style={{ padding: "12px 16px", background: "#fee2e2", color: "#b91c1c", borderRadius: "8px", marginBottom: "20px" }}>
                    {error}
                </div>
            )}

            {loading ? (
                <p style={{ color: "#64748b" }}>Checking your defense schedule...</p>
            ) : schedule ? (
                <div style={{ background: "white", border: "1px solid #e2e8f0", borderRadius: "12px", padding: "28px" }}>
                    <div style={{ display: "flex", justifyContent: "space-between", alignItems: "flex-start", borderBottom: "1px solid #f1f5f9", paddingBottom: "16px", marginBottom: "20px" }}>
                        <div>
                            <span style={{ fontSize: "12px", background: "#eff6ff", color: "#2563eb", fontWeight: "700", padding: "4px 8px", borderRadius: "4px" }}>
                                {schedule.status}
                            </span>
                            <h2 style={{ color: "#1e293b", margin: "10px 0 6px 0", fontSize: "20px" }}>
                                {schedule.committeeName}
                            </h2>
                            <p style={{ color: "#475569", margin: 0, fontSize: "14px" }}>
                                Topic: <strong>{schedule.topicTitle}</strong>
                            </p>
                            {schedule.studentNames.length > 1 && <p style={{ color: "#64748b", margin: "5px 0 0", fontSize: 13 }}>Group members: {schedule.studentNames.join(", ")}</p>}
                        </div>
                        <div style={{ textAlign: "right" }}>
                            <div style={{ fontSize: "22px", fontWeight: "800", color: "#2563eb" }}>
                                {new Date(schedule.scheduledTime).toLocaleTimeString([], { hour: '2-digit', minute: '2-digit' })}
                            </div>
                            <div style={{ fontSize: "13px", color: "#64748b" }}>
                                {new Date(schedule.scheduledTime).toLocaleDateString()}
                            </div>
                            <div style={{ fontSize: "12px", color: "#64748b" }}>20 minutes · Until {new Date(schedule.endTime).toLocaleTimeString([], { hour: "2-digit", minute: "2-digit" })}</div>
                        </div>
                    </div>

                    <div style={{ display: "grid", gridTemplateColumns: "repeat(auto-fit, minmax(200px, 1fr))", gap: "20px", marginBottom: "25px" }}>
                        <div style={{ background: "#f8fafc", padding: "14px 18px", borderRadius: "8px" }}>
                            <div style={{ color: "#64748b", fontSize: "12px", marginBottom: "4px" }}>Room / Venue</div>
                            <div style={{ color: "#1e293b", fontWeight: "700", fontSize: "16px" }}>{schedule.room || "TBA"}</div>
                        </div>
                        <div style={{ background: "#f8fafc", padding: "14px 18px", borderRadius: "8px" }}>
                            <div style={{ color: "#64748b", fontSize: "12px", marginBottom: "4px" }}>Council Location</div>
                            <div style={{ color: "#1e293b", fontWeight: "700", fontSize: "16px" }}>{schedule.location || "TBA"}</div>
                        </div>
                        <div style={{ background: "#f8fafc", padding: "14px 18px", borderRadius: "8px" }}>
                            <div style={{ color: "#64748b", fontSize: "12px", marginBottom: "4px" }}>Council Date</div>
                            <div style={{ color: "#1e293b", fontWeight: "700", fontSize: "16px" }}>
                                {new Date(schedule.defenseDate).toLocaleDateString()}
                            </div>
                        </div>
                    </div>

                    {schedule.note && (
                        <div style={{ background: "#fffbeb", border: "1px solid #fef3c7", padding: "12px 16px", borderRadius: "8px", marginBottom: "20px", color: "#92400e", fontSize: "14px" }}>
                            <strong>Note:</strong> {schedule.note}
                        </div>
                    )}

                    {schedule.studentResult && <div style={{ background: "#f8fafc", borderRadius: 8, padding: 14, marginBottom: 18 }}>
                        <strong style={{ color: "#334155", fontSize: 14 }}>My defense status</strong>
                        <p style={{ margin: "6px 0 0", color: "#64748b", fontSize: 13 }}>Attendance: {schedule.studentResult.attendanceStatus} · Result: {schedule.studentResult.isFinalLocked ? `${schedule.studentResult.resultStatus} (${schedule.studentResult.finalScore}/100)` : "Awaiting final result"}</p>
                    </div>}
                    <h4 style={{ color: "#334155", margin: "0 0 12px 0", fontSize: "15px" }}>Evaluation Council Members</h4>
                    <div style={{ display: "flex", flexWrap: "wrap", gap: "10px" }}>
                        {schedule.members.map((m) => (
                            <div key={m.id} style={{ display: "flex", alignItems: "center", gap: "10px", background: "#f1f5f9", padding: "8px 14px", borderRadius: "8px" }}>
                                <div style={{ width: "32px", height: "32px", borderRadius: "50%", background: "#2563eb", color: "white", display: "flex", alignItems: "center", justifyContent: "center", fontWeight: "700", fontSize: "13px" }}>
                                    {m.lecturerName?.charAt(0) || "L"}
                                </div>
                                <div>
                                    <div style={{ fontWeight: "600", fontSize: "13px", color: "#1e293b" }}>{m.lecturerName}</div>
                                    <div style={{ fontSize: "11px", color: "#64748b" }}>{m.memberRole}</div>
                                </div>
                            </div>
                        ))}
                    </div>
                </div>
            ) : (
                <div style={{ background: "white", border: "1px solid #e2e8f0", borderRadius: "12px", padding: "40px 20px", textAlign: "center" }}>
                    <div style={{ fontSize: "36px", marginBottom: "12px" }}>📅</div>
                    <h3 style={{ color: "#1e293b", margin: "0 0 8px 0" }}>No Defense Schedule Yet</h3>
                    <p style={{ color: "#64748b", fontSize: "14px", margin: 0, maxWidth: "450px", marginLeft: "auto", marginRight: "auto" }}>
                        Your capstone project has not been scheduled for defense yet. Schedules will appear once the administrator assigns your approved group or project to a council.
                    </p>
                </div>
            )}
        </div>
    );
}
