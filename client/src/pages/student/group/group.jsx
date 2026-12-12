import { useCallback, useEffect, useState } from "react";
import { groupApi } from "../../../services/api";
import { requestConfirm } from "../../../components/common/confirm-dialog";

const unwrap = (response) => response?.data?.data ?? response?.data ?? null;
const getError = (error) => error?.response?.data?.message || error?.message || "Request failed.";

function StudentGroup() {
    const [group, setGroup] = useState(null);
    const [incoming, setIncoming] = useState([]);
    const [loading, setLoading] = useState(true);
    const [error, setError] = useState("");
    const [notice, setNotice] = useState("");
    const [groupName, setGroupName] = useState("");
    const [inviteEmail, setInviteEmail] = useState("");
    const [busy, setBusy] = useState(false);
    const [newLeaderId, setNewLeaderId] = useState("");

    const load = useCallback(async () => {
        setLoading(true);
        setError("");
        try {
            const [groupResult, invitationResult] = await Promise.allSettled([
                groupApi.getMine(),
                groupApi.getMyInvitations(),
            ]);
            if (groupResult.status === "fulfilled") {
                setGroup(unwrap(groupResult.value));
            } else if (groupResult.reason?.response?.status === 404) {
                setGroup(null);
            } else {
                setError(getError(groupResult.reason));
            }
            if (invitationResult.status === "fulfilled") {
                const data = unwrap(invitationResult.value);
                setIncoming(Array.isArray(data) ? data : []);
            } else {
                setIncoming([]);
            }
        } finally {
            setLoading(false);
        }
    }, []);

    useEffect(() => { load(); }, [load]);

    const perform = async (action, successMessage) => {
        setBusy(true);
        setError("");
        setNotice("");
        try {
            await action();
            setNotice(successMessage);
            await load();
        } catch (err) {
            setError(getError(err));
        } finally {
            setBusy(false);
        }
    };

    const createGroup = (event) => {
        event.preventDefault();
        if (!groupName.trim()) return;
        perform(() => groupApi.create({ name: groupName.trim() }), "Your student group has been created.");
        setGroupName("");
    };

    const invite = (event) => {
        event.preventDefault();
        if (!group || !inviteEmail.trim()) return;
        perform(() => groupApi.invite(group.id, { email: inviteEmail.trim() }), "Invitation sent. It expires in 7 days.");
        setInviteEmail("");
    };

    const respond = (id, accept) => perform(
        () => accept ? groupApi.acceptInvitation(id) : groupApi.declineInvitation(id),
        accept ? "Invitation accepted. You joined the group." : "Invitation declined."
    );

    const removeMember = (studentId) => {
        if (!group) return;
        perform(() => groupApi.removeMember(group.id, studentId), "Group membership updated.");
    };

    const transferLeadership = async () => {
        if (!group || !newLeaderId) return;
        const confirmed = await requestConfirm("Transfer group leadership to this member?", { title: "Transfer group leadership" });
        if (!confirmed) return;
        perform(() => groupApi.transferLeadership(group.id, newLeaderId), "Group Leader role transferred.");
        setNewLeaderId("");
    };

    const panelStyle = { background: "#fff", border: "1px solid #e2e8f0", borderRadius: 12, padding: 22, marginBottom: 18 };
    const buttonStyle = { border: 0, borderRadius: 8, padding: "10px 14px", background: "#3347a8", color: "white", cursor: "pointer", fontWeight: 600 };
    const inputStyle = { width: "100%", boxSizing: "border-box", border: "1px solid #cbd5e1", borderRadius: 8, padding: "10px 12px", margin: "6px 0 12px", font: "inherit" };

    return (
        <div style={{ maxWidth: 1000, margin: "0 auto" }}>
            <div style={{ marginBottom: 22 }}>
                <h1 style={{ margin: "0 0 6px", color: "#172554" }}>My Student Group</h1>
                <p style={{ margin: 0, color: "#64748b" }}>Create a group, invite classmates, and manage the Group Leader. Topic proposals and topic registrations are submitted by the Group Leader on behalf of the group.</p>
            </div>

            {error && <div role="alert" style={{ ...panelStyle, color: "#b91c1c", background: "#fef2f2", borderColor: "#fecaca" }}>{error}</div>}
            {notice && <div role="status" style={{ ...panelStyle, color: "#166534", background: "#f0fdf4", borderColor: "#bbf7d0" }}>{notice}</div>}

            {loading ? <div style={panelStyle}>Loading group information…</div> : group ? (
                <>
                    <section style={panelStyle}>
                        <div style={{ display: "flex", justifyContent: "space-between", alignItems: "start", gap: 12, flexWrap: "wrap" }}>
                            <div>
                                <h2 style={{ margin: "0 0 6px", color: "#1e293b" }}>{group.name}</h2>
                                <p style={{ margin: 0, color: "#64748b" }}>Group Leader: <strong>{group.leaderName}</strong> · {group.members?.length || 0} member(s)</p>
                            </div>
                            {group.registeredTopicTitle && <span style={{ background: "#eff6ff", color: "#1d4ed8", borderRadius: 20, padding: "6px 12px", fontSize: 13 }}>Topic: {group.registeredTopicTitle}</span>}
                        </div>

                        <h3 style={{ margin: "22px 0 10px" }}>Members</h3>
                        <div style={{ display: "grid", gap: 10 }}>
                            {(group.members || []).map((member) => {
                                const isLeader = member.role === 1 || member.role === "Leader";
                                return (
                                    <div key={member.studentId} style={{ border: "1px solid #e2e8f0", borderRadius: 9, padding: 12, display: "flex", alignItems: "center", justifyContent: "space-between", gap: 12, flexWrap: "wrap" }}>
                                        <div>
                                            <strong>{member.fullName}</strong> {isLeader && <span style={{ color: "#1d4ed8", fontSize: 12, fontWeight: 700, marginLeft: 6 }}>GROUP LEADER</span>}
                                            <div style={{ color: "#64748b", fontSize: 13 }}>{member.email}</div>
                                        </div>
                                        <div style={{ display: "flex", gap: 8, flexWrap: "wrap" }}>
                                            {group.isCurrentUserLeader && !isLeader && <button type="button" disabled={busy} style={{ ...buttonStyle, background: "#475569" }} onClick={() => { setNewLeaderId(member.studentId); }}>Select as new Leader</button>}
                                            {!isLeader && (group.isCurrentUserLeader || member.isCurrentUser) && <button type="button" disabled={busy} style={{ ...buttonStyle, background: "#b91c1c" }} onClick={() => removeMember(member.studentId)}>{group.isCurrentUserLeader ? "Remove member" : "Leave group"}</button>}
                                        </div>
                                    </div>
                                );
                            })}
                        </div>
                        {group.isCurrentUserLeader && newLeaderId && (
                            <div style={{ marginTop: 12, display: "flex", gap: 10, alignItems: "center", flexWrap: "wrap" }}>
                                <span style={{ color: "#475569", fontSize: 13 }}>Transfer leadership to the selected member?</span>
                                <button type="button" disabled={busy} style={buttonStyle} onClick={transferLeadership}>Confirm transfer</button>
                                <button type="button" disabled={busy} style={{ ...buttonStyle, background: "#64748b" }} onClick={() => setNewLeaderId("")}>Cancel</button>
                            </div>
                        )}
                    </section>

                    {group.isCurrentUserLeader && (
                        <section style={panelStyle}>
                            <h3 style={{ marginTop: 0 }}>Invite a Student</h3>
                            <p style={{ color: "#64748b", fontSize: 14 }}>Enter the registered university email address of an active Student account.</p>
                            <form onSubmit={invite} style={{ display: "flex", gap: 10, alignItems: "flex-end", flexWrap: "wrap" }}>
                                <label style={{ flex: "1 1 280px", display: "flex", flexDirection: "column", gap: 6 }}>
                                    Student email
                                    <input style={{ ...inputStyle, margin: 0, minWidth: 0 }} type="email" value={inviteEmail} onChange={(e) => setInviteEmail(e.target.value)} placeholder="student@eiu.edu.vn" required />
                                </label>
                                <button type="submit" disabled={busy} style={{ ...buttonStyle, alignSelf: "flex-end", whiteSpace: "nowrap", flex: "0 0 auto" }}>Send invitation</button>
                            </form>
                            {(group.pendingInvitations || []).length > 0 && <div style={{ marginTop: 8 }}><strong>Pending outgoing invitations</strong>{group.pendingInvitations.map((item) => <div key={item.id} style={{ padding: "7px 0", color: "#64748b", fontSize: 13 }}>{item.invitedStudentName || item.invitedStudentEmail || item.invitedStudentId} · expires {new Date(item.expiresAt).toLocaleDateString()}</div>)}</div>}
                        </section>
                    )}
                </>
            ) : (
                <section style={panelStyle}>
                    <h2 style={{ marginTop: 0 }}>You are not in a group yet</h2>
                    <p style={{ color: "#64748b" }}>Create your group or accept an invitation. A student can belong to only one active group at a time.</p>
                    <form onSubmit={createGroup} style={{ maxWidth: 520 }}>
                        <label>Group name<input style={inputStyle} value={groupName} onChange={(e) => setGroupName(e.target.value)} placeholder="e.g. CPMS Team 01" minLength={2} maxLength={120} required /></label>
                        <button type="submit" disabled={busy} style={buttonStyle}>Create Group</button>
                    </form>
                </section>
            )}

            {incoming.length > 0 && (
                <section style={panelStyle}>
                    <h2 style={{ marginTop: 0 }}>Incoming Invitations</h2>
                    <div style={{ display: "grid", gap: 10 }}>
                        {incoming.map((invitation) => (
                            <div key={invitation.id} style={{ border: "1px solid #e2e8f0", borderRadius: 9, padding: 13, display: "flex", alignItems: "center", justifyContent: "space-between", gap: 12, flexWrap: "wrap" }}>
                                <div><strong>{invitation.groupName}</strong><div style={{ color: "#64748b", fontSize: 13 }}>Invited by {invitation.invitedByName} · expires {new Date(invitation.expiresAt).toLocaleDateString()}</div></div>
                                <div style={{ display: "flex", gap: 8 }}>
                                    <button type="button" disabled={busy || !!group} style={buttonStyle} onClick={() => respond(invitation.id, true)}>Accept</button>
                                    <button type="button" disabled={busy} style={{ ...buttonStyle, background: "#64748b" }} onClick={() => respond(invitation.id, false)}>Decline</button>
                                </div>
                            </div>
                        ))}
                    </div>
                </section>
            )}
        </div>
    );
}

export default StudentGroup;
