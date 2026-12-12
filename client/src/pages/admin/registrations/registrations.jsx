import { useCallback, useEffect, useMemo, useState } from "react";
import { topicApi } from "../../../services/api";
import { requestConfirm } from "../../../components/common/confirm-dialog";

const unwrap = (response) => response?.data?.data ?? response?.data ?? null;
const errorText = (error) => error?.response?.data?.message || error?.message || "Request failed.";
const registrationStatus = (status) => ({ 0: "Pending", 1: "Approved", 2: "Rejected" }[status] || String(status));
const assignmentStatus = (status) => ({ 0: "Pending acceptance", 1: "Accepted", 2: "Cancelled" }[status] || "Not assigned");

export default function AdminRegistrations() {
    const [registrations, setRegistrations] = useState([]);
    const [lecturers, setLecturers] = useState([]);
    const [filter, setFilter] = useState("Pending");
    const [search, setSearch] = useState("");
    const [notes, setNotes] = useState({});
    const [selectedLecturers, setSelectedLecturers] = useState({});
    const [loading, setLoading] = useState(true);
    const [busyId, setBusyId] = useState(null);
    const [error, setError] = useState("");
    const [notice, setNotice] = useState("");
    const [selected, setSelected] = useState(null);

    const load = useCallback(async () => {
        setLoading(true); setError("");
        try {
            const [apps, staff] = await Promise.all([topicApi.getAllApplications(), topicApi.getSupervisors()]);
            const appData = unwrap(apps); const staffData = unwrap(staff);
            setRegistrations(Array.isArray(appData) ? appData : []);
            setLecturers(Array.isArray(staffData) ? staffData : []);
        } catch (err) { setError(errorText(err)); setRegistrations([]); }
        finally { setLoading(false); }
    }, []);
    useEffect(() => { load(); }, [load]);

    const filtered = useMemo(() => registrations.filter(item => {
        const status = registrationStatus(item.status);
        const awaiting = status === "Approved" && item.supervisorAssignmentStatus !== 1;
        const matchFilter = filter === "All" || (filter === "Pending" && status === "Pending") ||
            (filter === "Awaiting Supervisor" && awaiting) || (filter === "Assigned" && status === "Approved" && item.supervisorAssignmentStatus === 1) ||
            (filter === "Rejected" && status === "Rejected");
        const haystack = `${item.studentName || ""} ${item.studentEmail || ""} ${item.topicTitle || ""} ${item.groupName || ""}`.toLowerCase();
        return matchFilter && haystack.includes(search.trim().toLowerCase());
    }), [registrations, filter, search]);

    const counts = {
        pending: registrations.filter(x => registrationStatus(x.status) === "Pending").length,
        awaiting: registrations.filter(x => registrationStatus(x.status) === "Approved" && x.supervisorAssignmentStatus !== 1).length,
        assigned: registrations.filter(x => x.supervisorAssignmentStatus === 1).length,
        rejected: registrations.filter(x => registrationStatus(x.status) === "Rejected").length,
    };

    const review = async (item, status) => {
        const reviewNotes = (notes[item.id] || "").trim();
        if (status === 2 && !reviewNotes) { setError("A rejection reason is required."); return; }
        if (status === 2 && !(await requestConfirm(`Reject registration for “${item.topicTitle}”?`, { title: "Reject registration", tone: "danger", confirmText: "Reject" }))) return;
        setBusyId(item.id); setError(""); setNotice("");
        try {
            await topicApi.reviewRegistration(item.topicId, item.id, { status, reviewNotes: reviewNotes || null });
            setNotice(status === 1 ? "Registration approved. Assign a Supervisor to continue." : "Registration rejected.");
            setSelected(null);
            await load();
        } catch (err) { setError(errorText(err)); }
        finally { setBusyId(null); }
    };

    const assign = async (item) => {
        const lecturerId = selectedLecturers[item.id] || "";
        if (!lecturerId) { setError("Select a Lecturer before assigning the Supervisor."); return; }
        setBusyId(item.id); setError(""); setNotice("");
        try {
            await topicApi.assignSupervisor(item.id, { lecturerId });
            setNotice("Supervisor assignment created. The Lecturer must accept it before the topic is closed.");
            setSelected(null);
            await load();
        } catch (err) { setError(errorText(err)); }
        finally { setBusyId(null); }
    };

    const card = { background: "#fff", border: "1px solid #e2e8f0", borderRadius: 14, padding: 18 };
    const btn = (background, color = "#fff") => ({ border: 0, borderRadius: 8, padding: "9px 13px", background, color, fontWeight: 700, cursor: "pointer" });
    const field = { width: "100%", boxSizing: "border-box", border: "1px solid #cbd5e1", borderRadius: 8, padding: "10px 12px", font: "inherit", background: "#fff" };

    return (
        <div style={{ maxWidth: 1320, margin: "0 auto", color: "#172554" }}>
            <header style={{ display: "flex", justifyContent: "space-between", alignItems: "center", gap: 16, flexWrap: "wrap", marginBottom: 20 }}>
                <div><h1 style={{ margin: "0 0 6px" }}>Topic Registrations</h1><p style={{ margin: 0, color: "#64748b" }}>Review Student applications, then assign one Supervisor. The Lecturer must accept before the topic is closed.</p></div>
                <button type="button" onClick={load} style={{ ...btn("#fff", "#1e293b"), border: "1px solid #cbd5e1" }}>↻ Refresh</button>
            </header>
            {error && <div role="alert" style={{ padding: 12, borderRadius: 8, color: "#b91c1c", background: "#fee2e2", marginBottom: 14 }}>{error}</div>}
            {notice && <div role="status" style={{ padding: 12, borderRadius: 8, color: "#166534", background: "#dcfce7", marginBottom: 14 }}>{notice}</div>}
            <div style={{ display: "grid", gridTemplateColumns: "repeat(auto-fit,minmax(170px,1fr))", gap: 12, marginBottom: 18 }}>
                {[["Pending review", counts.pending], ["Awaiting Supervisor", counts.awaiting], ["Accepted assignments", counts.assigned], ["Rejected", counts.rejected]].map(([label, count]) => <div key={label} style={{ ...card, padding: 16 }}><div style={{ color: "#64748b", fontSize: 13 }}>{label}</div><strong style={{ display: "block", fontSize: 28, marginTop: 5 }}>{loading ? "—" : count}</strong></div>)}
            </div>
            <section style={card}>
                <div style={{ display: "flex", gap: 12, alignItems: "center", justifyContent: "space-between", flexWrap: "wrap", marginBottom: 14 }}>
                    <input style={{ ...field, maxWidth: 390 }} value={search} onChange={e => setSearch(e.target.value)} placeholder="Search student, group or topic…" />
                    <div style={{ display: "flex", gap: 6, flexWrap: "wrap" }}>{["Pending", "Awaiting Supervisor", "Assigned", "Rejected", "All"].map(value => <button key={value} type="button" onClick={() => setFilter(value)} style={{ ...btn(filter === value ? "#2563eb" : "#f1f5f9", filter === value ? "#fff" : "#475569"), padding: "8px 10px" }}>{value}</button>)}</div>
                </div>
                <div style={{ overflowX: "auto" }}><table style={{ width: "100%", borderCollapse: "collapse", minWidth: 850 }}>
                    <thead><tr style={{ textAlign: "left", background: "#f8fafc", color: "#475569" }}>{["Student / Group", "Topic", "Submitted", "Registration", "Supervisor assignment", "Action"].map(x => <th key={x} style={{ padding: "12px 10px", fontSize: 12 }}>{x}</th>)}</tr></thead>
                    <tbody>{loading ? <tr><td colSpan="6" style={{ padding: 28, textAlign: "center", color: "#64748b" }}>Loading registrations…</td></tr> : filtered.length === 0 ? <tr><td colSpan="6" style={{ padding: 28, textAlign: "center", color: "#64748b" }}>No registrations in this view.</td></tr> : filtered.map(item => {
                        const status = registrationStatus(item.status);
                        return <tr key={item.id} style={{ borderTop: "1px solid #e2e8f0", verticalAlign: "top" }}>
                            <td style={{ padding: 12 }}><strong>{item.studentName || "Student"}</strong><div style={{ fontSize: 12, color: "#64748b" }}>{item.studentEmail}</div>{item.groupName && <div style={{ fontSize: 12, marginTop: 4 }}>Group: {item.groupName}</div>}</td>
                            <td style={{ padding: 12 }}><strong>{item.topicTitle}</strong>{item.isStudentProposal && <div style={{ color: "#a16207", fontSize: 11, marginTop: 4 }}>Student proposal workflow</div>}</td>
                            <td style={{ padding: 12, whiteSpace: "nowrap" }}>{item.createdAt ? new Date(item.createdAt).toLocaleDateString() : "—"}</td>
                            <td style={{ padding: 12 }}><span style={{ borderRadius: 20, padding: "4px 9px", background: status === "Approved" ? "#dcfce7" : status === "Rejected" ? "#fee2e2" : "#fef3c7", color: status === "Approved" ? "#166534" : status === "Rejected" ? "#991b1b" : "#92400e", fontSize: 12, fontWeight: 700 }}>{status}</span></td>
                            <td style={{ padding: 12 }}><div style={{ fontWeight: 600, fontSize: 13 }}>{item.assignedSupervisorName || "—"}</div><div style={{ color: "#64748b", fontSize: 12 }}>{item.supervisorAssignmentStatus == null ? "Not assigned" : assignmentStatus(item.supervisorAssignmentStatus)}</div></td>
                            <td style={{ padding: 12 }}><button type="button" onClick={() => setSelected(item)} style={{ ...btn("#eff6ff", "#1d4ed8"), border: "1px solid #bfdbfe", whiteSpace: "nowrap" }}>Review / Manage</button></td>
                        </tr>;
                    })}</tbody>
                </table></div>
            </section>
            {selected && <div onClick={() => setSelected(null)} style={{ position: "fixed", inset: 0, zIndex: 1000, background: "rgba(15,23,42,.55)", display: "grid", placeItems: "center", padding: 16 }}>
                <section onClick={e => e.stopPropagation()} style={{ background: "#fff", width: "min(760px,100%)", maxHeight: "90vh", overflowY: "auto", borderRadius: 16, padding: 22, boxShadow: "0 24px 70px rgba(15,23,42,.25)" }}>
                    <div style={{ display: "flex", justifyContent: "space-between", gap: 12, alignItems: "start" }}><div><h2 style={{ margin: "0 0 5px" }}>Registration review</h2><p style={{ margin: 0, color: "#64748b" }}>{selected.topicTitle}</p></div><button type="button" onClick={() => setSelected(null)} style={btn("#f1f5f9", "#334155")}>Close</button></div>
                    <div style={{ display: "grid", gridTemplateColumns: "repeat(auto-fit,minmax(220px,1fr))", gap: 16, marginTop: 18 }}><div><div style={{ color: "#64748b", fontSize: 12, fontWeight: 700 }}>APPLICANT</div><strong>{selected.studentName}</strong><div>{selected.studentEmail}</div><div style={{ marginTop: 6 }}>Group: {selected.groupName || "Individual / legacy registration"}</div></div><div><div style={{ color: "#64748b", fontSize: 12, fontWeight: 700 }}>CURRENT STATUS</div><strong>{registrationStatus(selected.status)}</strong><div>{selected.assignedSupervisorName || "No Supervisor assigned"}</div><div>{selected.supervisorAssignmentStatus == null ? "" : assignmentStatus(selected.supervisorAssignmentStatus)}</div></div></div>
                    {selected.proposalUrl && <p style={{ marginTop: 16 }}><a href={selected.proposalUrl} target="_blank" rel="noreferrer">Open proposal document ↗</a></p>}
                    {selected.reviewNotes && <div style={{ marginTop: 12, padding: 12, background: "#f8fafc", borderRadius: 8 }}><strong>Previous review note</strong><p style={{ margin: "5px 0 0" }}>{selected.reviewNotes}</p></div>}
                    {registrationStatus(selected.status) === "Pending" && !selected.isStudentProposal && <div style={{ marginTop: 20, borderTop: "1px solid #e2e8f0", paddingTop: 16 }}><h3 style={{ margin: "0 0 8px" }}>Step 1 · Academic Staff Affair decision</h3><label style={{ display: "block", fontSize: 13, fontWeight: 700, marginBottom: 6 }}>Review note / rejection reason</label><textarea rows={3} maxLength={1000} style={{ ...field, resize: "vertical" }} value={notes[selected.id] ?? selected.reviewNotes ?? ""} onChange={e => setNotes(prev => ({ ...prev, [selected.id]: e.target.value }))} placeholder="Required when rejecting; optional when approving."/><div style={{ display: "flex", gap: 8, marginTop: 12, flexWrap: "wrap" }}><button type="button" disabled={busyId === selected.id} onClick={() => review(selected, 1)} style={btn("#15803d")}>{busyId === selected.id ? "Saving…" : "Approve registration"}</button><button type="button" disabled={busyId === selected.id} onClick={() => review(selected, 2)} style={btn("#b91c1c")}>Reject registration</button></div></div>}
                    {registrationStatus(selected.status) === "Approved" && !selected.isStudentProposal && selected.supervisorAssignmentStatus !== 1 && <div style={{ marginTop: 20, borderTop: "1px solid #e2e8f0", paddingTop: 16 }}><h3 style={{ margin: "0 0 6px" }}>Step 2 · Assign Supervisor</h3><p style={{ margin: "0 0 12px", color: "#64748b", fontSize: 13 }}>Choose one active Lecturer. The topic remains open until that Lecturer accepts.</p><select style={field} value={selectedLecturers[selected.id] || selected.assignedSupervisorId || ""} onChange={e => setSelectedLecturers(prev => ({ ...prev, [selected.id]: e.target.value }))}><option value="">Select Lecturer…</option>{lecturers.map(x => <option key={x.id} value={x.id}>{x.fullName} ({x.email})</option>)}</select><button type="button" disabled={busyId === selected.id} onClick={() => assign(selected)} style={{ ...btn("#2563eb"), marginTop: 12 }}>{busyId === selected.id ? "Assigning…" : selected.supervisorAssignmentStatus === 0 ? "Reassign Supervisor" : "Assign Supervisor"}</button></div>}
                    {selected.supervisorAssignmentStatus === 1 && <div style={{ marginTop: 20, padding: 14, borderRadius: 10, background: "#dcfce7", color: "#166534" }}><strong>Supervisor accepted</strong><div>{selected.assignedSupervisorName} · {selected.supervisorAcceptedAt ? new Date(selected.supervisorAcceptedAt).toLocaleString() : "Accepted"}</div><div style={{ fontSize: 13, marginTop: 4 }}>The topic is now closed and the group is locked.</div></div>}
                    {selected.isStudentProposal && <div style={{ marginTop: 20, color: "#92400e", background: "#fef3c7", padding: 12, borderRadius: 8 }}>Student Proposals are handled in Proposals & Categories using their separate workflow.</div>}
                </section>
            </div>}
        </div>
    );
}
