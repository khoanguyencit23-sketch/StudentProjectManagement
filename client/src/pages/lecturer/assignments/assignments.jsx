import { useCallback, useEffect, useState } from "react";
import { topicApi } from "../../../services/api";
import { requestConfirm } from "../../../components/common/confirm-dialog";
const unwrap = (response) => response?.data?.data ?? response?.data ?? null;
const errorText = (error) => error?.response?.data?.message || error?.message || "Request failed.";

export default function SupervisorAssignments() {
    const [assignments, setAssignments] = useState([]);
    const [loading, setLoading] = useState(true);
    const [busyId, setBusyId] = useState(null);
    const [error, setError] = useState("");
    const [notice, setNotice] = useState("");
    const [selected, setSelected] = useState(null);
    const load = useCallback(async () => {
        setLoading(true); setError("");
        try { const result = await topicApi.getMySupervisorAssignments(); const items = unwrap(result); setAssignments(Array.isArray(items) ? items : []); }
        catch (err) { setError(errorText(err)); setAssignments([]); }
        finally { setLoading(false); }
    }, []);
    useEffect(() => { load(); }, [load]);
    const accept = async (item) => {
        const confirmed = await requestConfirm(`Accept the Supervisor assignment for “${item.topicTitle}”?`, { title: "Accept assignment" });
        if (!confirmed) return;
        setBusyId(item.id); setError(""); setNotice("");
        try { await topicApi.acceptSupervisorAssignment(item.id); setNotice("Assignment accepted. The topic is now assigned to you and the Student group has been notified."); setSelected(null); await load(); }
        catch (err) { setError(errorText(err)); }
        finally { setBusyId(null); }
    };
    const btn = (background, color = "#fff") => ({ border: 0, borderRadius: 8, padding: "9px 13px", background, color, fontWeight: 700, cursor: "pointer" });
    const card = { background: "#fff", border: "1px solid #e2e8f0", borderRadius: 14, padding: 18 };
    const pending = assignments.filter(x => x.status === 0).length;
    const accepted = assignments.filter(x => x.status === 1).length;
    return <div style={{ maxWidth: 1180, margin: "0 auto", color: "#172554" }}>
        <header style={{ display: "flex", justifyContent: "space-between", alignItems: "center", flexWrap: "wrap", gap: 16, marginBottom: 20 }}><div><h1 style={{ margin: "0 0 6px" }}>Supervisor Assignments</h1><p style={{ color: "#64748b", margin: 0 }}>Review assignments made by Admin. You may accept an assignment; Lecturer cannot reject it.</p></div><button type="button" onClick={load} style={{ ...btn("#fff", "#1e293b"), border: "1px solid #cbd5e1" }}>↻ Refresh</button></header>
        {error && <div role="alert" style={{ padding: 12, borderRadius: 8, color: "#b91c1c", background: "#fee2e2", marginBottom: 14 }}>{error}</div>}
        {notice && <div role="status" style={{ padding: 12, borderRadius: 8, color: "#166534", background: "#dcfce7", marginBottom: 14 }}>{notice}</div>}
        <div style={{ display: "grid", gridTemplateColumns: "repeat(auto-fit,minmax(190px,1fr))", gap: 12, marginBottom: 18 }}><div style={card}><div style={{ color: "#64748b", fontSize: 13 }}>Total assignments</div><strong style={{ fontSize: 28 }}>{loading ? "—" : assignments.length}</strong></div><div style={card}><div style={{ color: "#64748b", fontSize: 13 }}>Awaiting acceptance</div><strong style={{ fontSize: 28 }}>{loading ? "—" : pending}</strong></div><div style={card}><div style={{ color: "#64748b", fontSize: 13 }}>Accepted</div><strong style={{ fontSize: 28 }}>{loading ? "—" : accepted}</strong></div></div>
        {loading ? <div style={card}>Loading assignments…</div> : assignments.length === 0 ? <div style={{ ...card, textAlign: "center", color: "#64748b", padding: 40 }}>You do not have any Supervisor assignments yet.</div> : <div style={{ display: "grid", gap: 12 }}>{assignments.map(item => <article key={item.id} style={card}><div style={{ display: "flex", justifyContent: "space-between", flexWrap: "wrap", gap: 12, alignItems: "start" }}><div><div style={{ fontSize: 12, color: "#64748b", fontWeight: 700, letterSpacing: ".05em" }}>TOPIC</div><h2 style={{ margin: "4px 0 6px", fontSize: 20 }}>{item.topicTitle}</h2><div style={{ color: "#475569", fontSize: 14 }}>{item.groupName || "Student group"} · {item.studentName}</div><div style={{ color: "#64748b", fontSize: 12, marginTop: 4 }}>Assigned {item.assignedAt ? new Date(item.assignedAt).toLocaleString() : ""}</div></div><span style={{ background: item.status === 1 ? "#dcfce7" : item.status === 2 ? "#f1f5f9" : "#fef3c7", color: item.status === 1 ? "#166534" : item.status === 2 ? "#475569" : "#92400e", borderRadius: 20, padding: "5px 10px", fontWeight: 700, fontSize: 12 }}>{item.status === 1 ? "Accepted" : item.status === 2 ? "Cancelled" : "Pending acceptance"}</span></div><div style={{ display: "flex", justifyContent: "space-between", alignItems: "center", flexWrap: "wrap", gap: 10, marginTop: 16, paddingTop: 14, borderTop: "1px solid #e2e8f0" }}><button type="button" onClick={() => setSelected(item)} style={{ ...btn("#eff6ff", "#1d4ed8"), border: "1px solid #bfdbfe" }}>View details</button>{item.status === 0 ? <button type="button" disabled={busyId === item.id} onClick={() => accept(item)} style={btn("#15803d")}>{busyId === item.id ? "Accepting…" : "Accept assignment"}</button> : item.status === 1 ? <span style={{ color: "#166534", fontSize: 13, fontWeight: 600 }}>Accepted {item.acceptedAt ? new Date(item.acceptedAt).toLocaleString() : ""}</span> : null}</div></article>)}</div>}
        {selected && <div onClick={() => setSelected(null)} style={{ position: "fixed", inset: 0, zIndex: 1000, background: "rgba(15,23,42,.55)", display: "grid", placeItems: "center", padding: 16 }}><section onClick={e => e.stopPropagation()} style={{ background: "#fff", borderRadius: 16, padding: 22, width: "min(650px,100%)", maxHeight: "90vh", overflow: "auto" }}><div style={{ display: "flex", justifyContent: "space-between", gap: 10 }}><div><h2 style={{ margin: 0 }}>{selected.topicTitle}</h2><p style={{ color: "#64748b", marginTop: 5 }}>Supervisor assignment details</p></div><button type="button" onClick={() => setSelected(null)} style={btn("#f1f5f9", "#334155")}>Close</button></div><div style={{ marginTop: 12 }}><strong>Student:</strong> {selected.studentName}<br/><strong>Email:</strong> {selected.studentEmail}<br/><strong>Group:</strong> {selected.groupName || "—"}</div>{selected.studentMembers?.length > 0 && <div style={{ marginTop: 14 }}><strong>Group members</strong><ul>{selected.studentMembers.map(member => <li key={member.studentId}>{member.fullName} ({member.email})</li>)}</ul></div>}{selected.proposalUrl && <p><a href={selected.proposalUrl} target="_blank" rel="noreferrer">Open proposal document ↗</a></p>}{selected.status === 0 && <button type="button" disabled={busyId === selected.id} onClick={() => accept(selected)} style={btn("#15803d")}>Accept assignment</button>}</section></div>}
    </div>;
}
