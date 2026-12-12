import { useCallback, useEffect, useMemo, useState } from "react";
import { defenseApi, gradingApi, topicApi } from "../../../services/api";

const ROLES = ["Chairman", "Reviewer", "Supervisor"];
const unwrap = (response) => response?.data?.data ?? response?.data ?? [];
const toVietnamDateTime = (value) => `${value}:00+07:00`;
const toVietnamDate = (value) => `${value}T12:00:00+07:00`;
const dateValue = (value) => value ? new Date(value).toLocaleString("vi-VN", { dateStyle: "medium", timeStyle: "short", timeZone: "Asia/Ho_Chi_Minh" }) : "—";
const messageOf = (error, fallback) => error?.response?.data?.message || error?.response?.data?.title || fallback;

const styles = {
    page: { color: "#172033", display: "grid", gap: 20 },
    header: { display: "flex", justifyContent: "space-between", alignItems: "flex-start", gap: 16, flexWrap: "wrap" },
    card: { background: "#fff", border: "1px solid #e2e8f0", borderRadius: 12, padding: 18, boxShadow: "0 1px 2px rgba(15,23,42,.04)" },
    grid: { display: "grid", gridTemplateColumns: "repeat(auto-fit,minmax(220px,1fr))", gap: 12 },
    label: { display: "grid", gap: 6, color: "#475569", fontSize: 13, fontWeight: 600 },
    input: { width: "100%", minWidth: 0, boxSizing: "border-box", border: "1px solid #cbd5e1", borderRadius: 8, padding: "9px 10px", background: "#fff", color: "#0f172a" },
    button: { border: 0, borderRadius: 8, padding: "9px 13px", background: "#1d4ed8", color: "white", fontWeight: 600, cursor: "pointer" },
    secondary: { border: "1px solid #cbd5e1", borderRadius: 8, padding: "8px 11px", background: "white", color: "#334155", cursor: "pointer" },
    table: { width: "100%", borderCollapse: "collapse", fontSize: 13 },
    cell: { padding: "9px 8px", textAlign: "left", borderBottom: "1px solid #e2e8f0", verticalAlign: "top" },
    muted: { color: "#64748b", fontSize: 13 },
    chip: { display: "inline-block", borderRadius: 20, padding: "3px 8px", background: "#eff6ff", color: "#1d4ed8", fontSize: 11, fontWeight: 700 },
};

export default function AdminDefense() {
    const [committees, setCommittees] = useState([]);
    const [lecturers, setLecturers] = useState([]);
    const [topics, setTopics] = useState([]);
    const [registrations, setRegistrations] = useState([]);
    const [selectedTopicId, setSelectedTopicId] = useState("");
    const [loading, setLoading] = useState(true);
    const [saving, setSaving] = useState(false);
    const [error, setError] = useState("");
    const [notice, setNotice] = useState("");
    const [assigningCommitteeId, setAssigningCommitteeId] = useState("");

    const [committeeForm, setCommitteeForm] = useState({
        name: "",
        defenseDate: "",
        location: "",
        note: "",
        chairmanId: "",
        reviewerId: "",
        supervisorId: "",
    });
    const [slotForm, setSlotForm] = useState({ topicRegistrationId: "", scheduledTime: "", room: "" });

    const selectedTopic = useMemo(() => topics.find((topic) => topic.id === selectedTopicId), [topics, selectedTopicId]);

    const loadData = useCallback(async () => {
        setLoading(true);
        setError("");
        try {
            const [committeeResponse, lecturerResponse, registrationResponse] = await Promise.all([
                defenseApi.getCommittees(),
                defenseApi.getEligibleLecturers(),
                topicApi.getAllApplications(),
            ]);
            const committeeData = unwrap(committeeResponse);
            const lecturerData = unwrap(lecturerResponse);
            const registrationData = unwrap(registrationResponse);
            const allRegistrations = Array.isArray(registrationData) ? registrationData : [];
            const approvedRegistrations = allRegistrations.filter((item) => item.status === 1 || item.status === "Approved");
            const topicMap = new Map();
            approvedRegistrations.forEach((registration) => {
                topicMap.set(registration.topicId, { id: registration.topicId, title: registration.topicTitle || "Defense topic" });
            });
            setCommittees(Array.isArray(committeeData) ? committeeData : committeeData.items || []);
            setLecturers(Array.isArray(lecturerData) ? lecturerData : []);
            setTopics(Array.from(topicMap.values()));
        } catch (err) {
            setError(messageOf(err, "Không thể tải dữ liệu hội đồng và lịch bảo vệ."));
        } finally {
            setLoading(false);
        }
    }, []);

    useEffect(() => { loadData(); }, [loadData]);

    useEffect(() => {
        let active = true;
        if (!selectedTopicId) {
            setRegistrations([]);
            return () => { active = false; };
        }
        topicApi.getRegistrations(selectedTopicId)
            .then((response) => {
                if (!active) return;
                const data = unwrap(response);
                const items = Array.isArray(data) ? data : [];
                setRegistrations(items.filter((item) => item.status === 1 || item.status === "Approved"));
            })
            .catch((err) => { if (active) setError(messageOf(err, "Không thể tải đăng ký đề tài.")); });
        return () => { active = false; };
    }, [selectedTopicId]);

    const handleCreateCommittee = async (event) => {
        event.preventDefault();
        setError("");
        setNotice("");
        const lecturerIds = [committeeForm.chairmanId, committeeForm.reviewerId, committeeForm.supervisorId];
        if (!committeeForm.name.trim() || !committeeForm.defenseDate || lecturerIds.some((id) => !id)) {
            setError("Vui lòng nhập tên, ngày bảo vệ và phân công đủ ba vai trò.");
            return;
        }
        if (new Set(lecturerIds).size !== 3) {
            setError("Chairman, Reviewer và Supervisor phải là ba giảng viên khác nhau.");
            return;
        }
        setSaving(true);
        try {
            await defenseApi.createCommittee({
                name: committeeForm.name.trim(),
                defenseDate: toVietnamDate(committeeForm.defenseDate),
                location: committeeForm.location.trim() || null,
                note: committeeForm.note.trim() || null,
                members: ROLES.map((memberRole, index) => ({ lecturerId: lecturerIds[index], memberRole })),
            });
            setCommitteeForm({ name: "", defenseDate: "", location: "", note: "", chairmanId: "", reviewerId: "", supervisorId: "" });
            setNotice("Đã tạo hội đồng với đúng ba vai trò.");
            await loadData();
        } catch (err) {
            setError(messageOf(err, "Không thể tạo hội đồng."));
        } finally {
            setSaving(false);
        }
    };

    const openSlotForm = (committee) => {
        setError("");
        setNotice("");
        setAssigningCommitteeId(committee.id);
        setSelectedTopicId("");
        setSlotForm({ topicRegistrationId: "", scheduledTime: "", room: committee.location || "" });
    };

    const handleAssignSlot = async (event) => {
        event.preventDefault();
        if (!assigningCommitteeId || !slotForm.topicRegistrationId || !slotForm.scheduledTime) {
            setError("Vui lòng chọn đăng ký đề tài và thời gian bảo vệ.");
            return;
        }
        setSaving(true);
        setError("");
        setNotice("");
        try {
            await defenseApi.assignSlot(assigningCommitteeId, {
                topicRegistrationId: slotForm.topicRegistrationId,
                scheduledTime: toVietnamDateTime(slotForm.scheduledTime),
                room: slotForm.room.trim() || null,
            });
            setAssigningCommitteeId("");
            setNotice("Đã xếp lịch bảo vệ 20 phút.");
            await loadData();
        } catch (err) {
            setError(messageOf(err, "Không thể xếp lịch. Vui lòng kiểm tra xung đột phòng, hội đồng, giảng viên hoặc sinh viên."));
        } finally {
            setSaving(false);
        }
    };

    const handleAttendance = async (slot, studentResult, attendanceStatus) => {
        setError("");
        setNotice("");
        try {
            await defenseApi.updateAttendance(slot.id, studentResult.studentId, { attendanceStatus });
            setNotice(attendanceStatus === "Absent" ? `Đã ghi nhận vắng mặt cho ${studentResult.studentName}; hệ thống tự sinh ba điểm 0.` : `Đã ghi nhận có mặt cho ${studentResult.studentName}.`);
            await loadData();
        } catch (err) {
            setError(messageOf(err, "Không thể cập nhật điểm danh."));
        }
    };

    const handleLockFinal = async (slot, studentResult) => {
        setError("");
        setNotice("");
        try {
            await gradingApi.lockFinalResult(slot.topicRegistrationId, studentResult.studentId);
            setNotice(`Đã khóa kết quả cuối cùng của ${studentResult.studentName}.`);
            await loadData();
        } catch (err) {
            setError(messageOf(err, "Chưa thể khóa kết quả. Cần đủ ba điểm đã khóa hoặc xác nhận vắng mặt."));
        }
    };

    const handleSlotStatus = async (slot, status) => {
        setError("");
        setNotice("");
        try {
            await defenseApi.updateSlotStatus(slot.id, { status });
            setNotice(`Đã cập nhật trạng thái lịch: ${status}.`);
            await loadData();
        } catch (err) {
            setError(messageOf(err, "Không thể cập nhật trạng thái lịch."));
        }
    };

    const handleDeleteCommittee = async (committee) => {
        if (committee.slots?.length) return;
        try {
            await defenseApi.deleteCommittee(committee.id);
            setNotice("Đã xóa hội đồng.");
            await loadData();
        } catch (err) {
            setError(messageOf(err, "Không thể xóa hội đồng."));
        }
    };

    return (
        <div style={styles.page}>
            <div style={styles.header}>
                <div>
                    <h1 style={{ margin: "0 0 6px" }}>Defense Schedule & Evaluation</h1>
                    <p style={styles.muted}>Quản lý hội đồng, lịch bảo vệ 20 phút, điểm danh và khóa kết quả cuối cho từng sinh viên.</p>
                </div>
                <button style={styles.secondary} onClick={loadData} disabled={loading}>Làm mới</button>
            </div>

            {error && <div role="alert" style={{ padding: 12, borderRadius: 8, background: "#fee2e2", color: "#991b1b" }}>{error}</div>}
            {notice && <div role="status" style={{ padding: 12, borderRadius: 8, background: "#dcfce7", color: "#166534" }}>{notice}</div>}

            <section style={styles.card}>
                <h2 style={{ margin: "0 0 14px", fontSize: 18 }}>Tạo hội đồng bảo vệ</h2>
                <form onSubmit={handleCreateCommittee} style={{ display: "grid", gap: 14 }}>
                    <div style={styles.grid}>
                        <label style={styles.label}>Tên hội đồng
                            <input style={styles.input} value={committeeForm.name} onChange={(e) => setCommitteeForm({ ...committeeForm, name: e.target.value })} placeholder="Ví dụ: Hội đồng bảo vệ đợt 1" required />
                        </label>
                        <label style={styles.label}>Ngày bảo vệ
                            <input style={styles.input} type="date" value={committeeForm.defenseDate} onChange={(e) => setCommitteeForm({ ...committeeForm, defenseDate: e.target.value })} required />
                        </label>
                        <label style={styles.label}>Phòng / địa điểm
                            <input style={styles.input} value={committeeForm.location} onChange={(e) => setCommitteeForm({ ...committeeForm, location: e.target.value })} placeholder="Ví dụ: A.301" />
                        </label>
                        <label style={styles.label}>Ghi chú
                            <input style={styles.input} value={committeeForm.note} onChange={(e) => setCommitteeForm({ ...committeeForm, note: e.target.value })} placeholder="Không bắt buộc" />
                        </label>
                    </div>
                    <div style={styles.grid}>
                        {ROLES.map((role, index) => {
                            const key = ["chairmanId", "reviewerId", "supervisorId"][index];
                            return <label key={role} style={styles.label}>{role}
                                <select style={styles.input} value={committeeForm[key]} onChange={(e) => setCommitteeForm({ ...committeeForm, [key]: e.target.value })} required>
                                    <option value="">Chọn giảng viên</option>
                                    {lecturers.map((lecturer) => <option key={lecturer.id} value={lecturer.id}>{lecturer.fullName} — {lecturer.email}</option>)}
                                </select>
                            </label>;
                        })}
                    </div>
                    <div style={{ display: "flex", alignItems: "center", gap: 10, flexWrap: "wrap" }}>
                        <button type="submit" style={styles.button} disabled={saving || lecturers.length < 3}>{saving ? "Đang lưu…" : "Tạo hội đồng (3 thành viên)"}</button>
                        <span style={styles.muted}>Mỗi vai trò phải là một giảng viên khác nhau; Supervisor phải đúng GVHD của đề tài khi xếp lịch.</span>
                    </div>
                </form>
            </section>

            <section style={{ display: "grid", gap: 14 }}>
                <div style={{ display: "flex", justifyContent: "space-between", alignItems: "center" }}>
                    <h2 style={{ margin: 0, fontSize: 18 }}>Danh sách hội đồng và lịch</h2>
                    <span style={styles.muted}>{committees.length} hội đồng</span>
                </div>
                {loading ? <div style={styles.card}>Đang tải dữ liệu…</div> : committees.length === 0 ? <div style={styles.card}>Chưa có hội đồng nào. Hãy tạo hội đồng đầu tiên.</div> : committees.map((committee) => (
                    <article key={committee.id} style={{ ...styles.card, display: "grid", gap: 14 }}>
                        <div style={{ display: "flex", justifyContent: "space-between", gap: 12, alignItems: "flex-start", flexWrap: "wrap" }}>
                            <div>
                                <h3 style={{ margin: "0 0 5px", fontSize: 16 }}>{committee.name}</h3>
                                <div style={styles.muted}>{dateValue(committee.defenseDate)} · {committee.location || "Chưa xác định phòng"}</div>
                                <div style={{ display: "flex", flexWrap: "wrap", gap: 6, marginTop: 9 }}>
                                    {(committee.members || []).map((member) => <span key={member.id} style={styles.chip}>{member.memberRole}: {member.lecturerName}</span>)}
                                </div>
                            </div>
                            <div style={{ display: "flex", gap: 8, flexWrap: "wrap" }}>
                                <button style={styles.button} onClick={() => openSlotForm(committee)}>+ Xếp lịch bảo vệ</button>
                                {!committee.slots?.length && <button style={styles.secondary} onClick={() => handleDeleteCommittee(committee)}>Xóa hội đồng</button>}
                            </div>
                        </div>

                        {assigningCommitteeId === committee.id && (
                            <form onSubmit={handleAssignSlot} style={{ padding: 14, background: "#f8fafc", borderRadius: 10, display: "grid", gap: 12 }}>
                                <strong>Xếp lịch cho hội đồng này</strong>
                                <div style={styles.grid}>
                                    <label style={styles.label}>Đề tài
                                        <select style={styles.input} value={selectedTopicId} onChange={(e) => { setSelectedTopicId(e.target.value); setSlotForm({ ...slotForm, topicRegistrationId: "" }); }} required>
                                            <option value="">Chọn đề tài</option>
                                            {topics.map((topic) => <option key={topic.id} value={topic.id}>{topic.title}</option>)}
                                        </select>
                                    </label>
                                    <label style={styles.label}>Đăng ký đã được duyệt
                                        <select style={styles.input} value={slotForm.topicRegistrationId} onChange={(e) => setSlotForm({ ...slotForm, topicRegistrationId: e.target.value })} required disabled={!selectedTopicId}>
                                            <option value="">Chọn nhóm / sinh viên</option>
                                            {registrations.map((registration) => <option key={registration.id} value={registration.id}>{registration.groupName ? `${registration.groupName} — ` : ""}{registration.studentName} · {registration.topicTitle}</option>)}
                                        </select>
                                    </label>
                                    <label style={styles.label}>Bắt đầu (20 phút)
                                        <input style={styles.input} type="datetime-local" value={slotForm.scheduledTime} onChange={(e) => setSlotForm({ ...slotForm, scheduledTime: e.target.value })} required />
                                    </label>
                                    <label style={styles.label}>Phòng
                                        <input style={styles.input} value={slotForm.room} onChange={(e) => setSlotForm({ ...slotForm, room: e.target.value })} placeholder="A.301" required />
                                    </label>
                                </div>
                                {selectedTopic && <p style={styles.muted}>Lưu ý: Supervisor trong hội đồng phải trùng GVHD của đề tài “{selectedTopic.title}”. Hệ thống tự kiểm tra xung đột 20 phút.</p>}
                                {selectedTopicId && registrations.length === 0 && <p style={{ ...styles.muted, color: "#b45309" }}>Đề tài này chưa có đăng ký được duyệt.</p>}
                                <div style={{ display: "flex", gap: 8 }}>
                                    <button type="submit" style={styles.button} disabled={saving}>{saving ? "Đang lưu…" : "Lưu lịch (20 phút)"}</button>
                                    <button type="button" style={styles.secondary} onClick={() => setAssigningCommitteeId("")}>Đóng</button>
                                </div>
                            </form>
                        )}

                        <div style={{ overflowX: "auto" }}>
                            {(committee.slots || []).length === 0 ? <p style={styles.muted}>Chưa có lịch bảo vệ.</p> : (
                                <table style={styles.table}>
                                    <thead><tr><th style={styles.cell}>Thời gian</th><th style={styles.cell}>Đề tài / Nhóm</th><th style={styles.cell}>Sinh viên</th><th style={styles.cell}>Phòng</th><th style={styles.cell}>Trạng thái</th><th style={styles.cell}>Thao tác</th></tr></thead>
                                    <tbody>{committee.slots.map((slot) => (
                                        <tr key={slot.id}>
                                            <td style={styles.cell}><strong>{dateValue(slot.scheduledTime)}</strong><div style={styles.muted}>Đến {dateValue(slot.endTime)} · 20 phút</div></td>
                                            <td style={styles.cell}><strong>{slot.topicTitle}</strong><div style={styles.muted}>{slot.groupName || slot.studentName}</div></td>
                                            <td style={styles.cell}>{(slot.studentNames || []).join(", ") || slot.studentName}</td>
                                            <td style={styles.cell}>{slot.room || "—"}</td>
                                            <td style={styles.cell}>{slot.status}</td>
                                            <td style={styles.cell}>
                                                {slot.status === "Scheduled" && <div style={{ display: "flex", gap: 6, flexWrap: "wrap" }}><button style={styles.secondary} onClick={() => handleSlotStatus(slot, "Completed")}>Hoàn tất</button><button style={styles.secondary} onClick={() => handleSlotStatus(slot, "Cancelled")}>Hủy</button></div>}
                                            </td>
                                        </tr>
                                    ))}</tbody>
                                </table>
                            )}
                        </div>
                        {(committee.slots || []).map((slot) => (
                            <div key={`${slot.id}-students`} style={{ padding: 12, background: "#f8fafc", borderRadius: 10, display: "grid", gap: 9 }}>
                                <strong style={{ fontSize: 13 }}>Điểm danh và kết quả từng sinh viên · {slot.topicTitle}</strong>
                                {(slot.studentResults || []).map((studentResult) => (
                                    <div key={studentResult.studentId} style={{ display: "grid", gridTemplateColumns: "minmax(140px,1fr) repeat(3,auto)", gap: 10, alignItems: "center", borderTop: "1px solid #e2e8f0", paddingTop: 8 }}>
                                        <div><strong style={{ fontSize: 13 }}>{studentResult.studentName}</strong><div style={styles.muted}>{studentResult.attendanceStatus} · {studentResult.resultStatus}{studentResult.finalScore != null ? ` · ${studentResult.finalScore}/100` : ""}</div></div>
                                        {studentResult.attendanceStatus === "Pending" && slot.status !== "Cancelled" ? <><button style={styles.secondary} onClick={() => handleAttendance(slot, studentResult, "Present")}>Có mặt</button><button style={styles.secondary} onClick={() => handleAttendance(slot, studentResult, "Absent")}>Vắng</button></> : <span style={{ ...styles.chip, background: studentResult.attendanceStatus === "Absent" ? "#fee2e2" : "#dcfce7", color: studentResult.attendanceStatus === "Absent" ? "#991b1b" : "#166534" }}>{studentResult.attendanceStatus}</span>}
                                        {studentResult.isFinalLocked ? <span style={{ ...styles.chip, background: "#dcfce7", color: "#166534" }}>Đã khóa</span> : <button style={styles.button} onClick={() => handleLockFinal(slot, studentResult)} disabled={studentResult.attendanceStatus === "Pending"}>Khóa kết quả</button>}
                                    </div>
                                ))}
                            </div>
                        ))}
                    </article>
                ))}
            </section>
        </div>
    );
}
