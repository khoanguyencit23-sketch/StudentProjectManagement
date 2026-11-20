import { useCallback, useEffect, useState } from "react";
import { groupApi } from "../../../services/api";
import "./groups.css";

const dataOf = (response) => response?.data?.data ?? response?.data ?? [];
const errorOf = (error, fallback) => error?.response?.data?.message || error?.message || fallback;
const invitationStatus = (value) => typeof value === "number"
  ? ({ 1: "Invited", 2: "Joined", 3: "Declined", 4: "Removed" }[value] || "Unknown")
  : value || "Unknown";
const memberRole = (value) => typeof value === "number" ? (value === 1 ? "Leader" : "Member") : value || "Member";

export default function StudentGroups() {
  const [groups, setGroups] = useState([]);
  const [invitations, setInvitations] = useState([]);
  const [groupName, setGroupName] = useState("");
  const [inviteIds, setInviteIds] = useState({});
  const [loading, setLoading] = useState(true);
  const [busy, setBusy] = useState("");
  const [error, setError] = useState("");
  const [notice, setNotice] = useState("");

  const reload = useCallback(async () => {
    setLoading(true);
    setError("");
    try {
      const [groupResponse, invitationResponse] = await Promise.all([
        groupApi.getMyGroups(), groupApi.getMyInvitations(),
      ]);
      const ownGroups = dataOf(groupResponse);
      const pending = dataOf(invitationResponse);
      setGroups(Array.isArray(ownGroups) ? ownGroups : []);
      setInvitations(Array.isArray(pending) ? pending : []);
    } catch (loadError) {
      setError(errorOf(loadError, "Could not load group information."));
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => { reload(); }, [reload]);

  const createGroup = async (event) => {
    event.preventDefault();
    if (!groupName.trim()) return;
    setBusy("create"); setError(""); setNotice("");
    try {
      await groupApi.createGroup({ name: groupName.trim() });
      setGroupName(""); setNotice("Group created. You are the group Leader.");
      await reload();
    } catch (requestError) { setError(errorOf(requestError, "Could not create group.")); }
    finally { setBusy(""); }
  };

  const invite = async (groupId) => {
    const studentId = (inviteIds[groupId] || "").trim();
    const guid = /^[0-9a-f]{8}-[0-9a-f]{4}-[1-8][0-9a-f]{3}-[89ab][0-9a-f]{3}-[0-9a-f]{12}$/i;
    if (!guid.test(studentId)) { setError("Enter a valid Student ID (GUID)."); return; }
    setBusy(`invite-${groupId}`); setError(""); setNotice("");
    try {
      await groupApi.inviteMember(groupId, { studentId });
      setInviteIds((old) => ({ ...old, [groupId]: "" }));
      setNotice("Invitation sent. The student must accept before joining.");
      await reload();
    } catch (requestError) { setError(errorOf(requestError, "Could not send invitation.")); }
    finally { setBusy(""); }
  };

  const respond = async (invitation, accept) => {
    setBusy(`respond-${invitation.groupMemberId}`); setError(""); setNotice("");
    try {
      await groupApi.respondToInvitation(invitation.groupMemberId, accept);
      setNotice(accept ? "You joined the group." : "Invitation declined.");
      await reload();
    } catch (requestError) { setError(errorOf(requestError, "Could not respond to invitation.")); }
    finally { setBusy(""); }
  };

  const remove = async (group, member) => {
    if (!window.confirm(`Remove ${member.studentName || "this student"} from ${group.name}?`)) return;
    setBusy(`remove-${member.id}`); setError(""); setNotice("");
    try {
      await groupApi.removeMember(group.id, member.studentId);
      setNotice("Group membership updated.");
      await reload();
    } catch (requestError) { setError(errorOf(requestError, "Could not remove member.")); }
    finally { setBusy(""); }
  };

  return (
    <main className="student-groups-page">
      <header className="groups-page-header">
        <div><span>TEAM WORKSPACE</span><h1>My Group</h1><p>Organise your project team and manage invitations.</p></div>
        <button type="button" onClick={reload} disabled={loading}>Refresh</button>
      </header>

      {error && <div className="groups-message groups-error" role="alert">{error}</div>}
      {notice && <div className="groups-message groups-success" role="status">{notice}</div>}

      <section className="groups-panel">
        <div><h2>Create a group</h2><p>Every group starts with its creator as Leader.</p></div>
        <form className="groups-create-form" onSubmit={createGroup}>
          <label htmlFor="group-name">Group name</label>
          <div className="groups-input-row">
            <input id="group-name" value={groupName} onChange={(e) => setGroupName(e.target.value)}
              maxLength={120} placeholder="e.g. Smart Campus Team" />
            <button type="submit" disabled={busy === "create" || !groupName.trim()}>
              {busy === "create" ? "Creating…" : "Create group"}
            </button>
          </div>
        </form>
      </section>

      <section className="groups-panel">
        <div className="groups-section-title"><div><h2>Pending invitations</h2><p>Accept to join a group or decline the invitation.</p></div><span>{invitations.length}</span></div>
        {loading ? <p className="groups-muted">Loading invitations…</p> :
          invitations.length === 0 ? <p className="groups-empty-text">No pending invitations.</p> :
          invitations.map((invitation) => (
            <article className="groups-invitation" key={invitation.groupMemberId}>
              <div><strong>{invitation.groupName}</strong><p>Invited by {invitation.leaderName || "Group Leader"}</p></div>
              <div className="groups-actions">
                <button type="button" onClick={() => respond(invitation, true)}
                  disabled={busy === `respond-${invitation.groupMemberId}`}>Accept</button>
                <button type="button" className="groups-secondary"
                  onClick={() => respond(invitation, false)}
                  disabled={busy === `respond-${invitation.groupMemberId}`}>Decline</button>
              </div>
            </article>
          ))}
      </section>

      <section className="groups-your-groups">
        <div className="groups-section-title"><div><h2>Your groups</h2><p>Only Joined members are active group members.</p></div><span>{groups.length}</span></div>
        {loading ? <p className="groups-empty-text">Loading your groups…</p> :
          groups.length === 0 ? <div className="groups-empty"><h3>You are not in a group yet</h3><p>Create one above or accept an invitation.</p></div> :
          <div className="groups-grid">
            {groups.map((group) => {
              const leaderMember = (group.members || []).find((m) => m.studentId === group.leaderId);
              const isLeader = memberRole(leaderMember?.memberRole).toLowerCase() === "leader";
              const joinedCount = (group.members || []).filter((m) => invitationStatus(m.invitationStatus) === "Joined").length;
              return (
                <article className="groups-card" key={group.id}>
                  <header><div><small>PROJECT TEAM</small><h3>{group.name}</h3></div><span className="groups-active">{typeof group.status === "number" ? (group.status === 1 ? "Active" : "Archived") : group.status}</span></header>
                  <p className="groups-leader">Leader: <strong>{group.leaderName || "Student"}</strong></p>
                  <div className="groups-members-title"><strong>Members</strong><span>{joinedCount} joined</span></div>
                  {(group.members || []).map((member) => (
                    <div className="groups-member" key={member.id}>
                      <div className="groups-avatar">{(member.studentName || "S").charAt(0).toUpperCase()}</div>
                      <div className="groups-member-detail"><strong>{member.studentName || "Student"}</strong><small>{member.studentEmail}</small></div>
                      <div className="groups-member-badges"><span className={`groups-status status-${invitationStatus(member.invitationStatus).toLowerCase()}`}>{invitationStatus(member.invitationStatus)}</span><small>{memberRole(member.memberRole)}</small></div>
                      {isLeader && member.studentId !== group.leaderId &&
                        ["Joined", "Invited"].includes(invitationStatus(member.invitationStatus)) &&
                        <button type="button" className="groups-remove"
                          onClick={() => remove(group, member)} disabled={busy === `remove-${member.id}`}>Remove</button>}
                    </div>
                  ))}
                  {isLeader && <form className="groups-invite-form" onSubmit={(e) => { e.preventDefault(); invite(group.id); }}>
                    <label htmlFor={`invite-${group.id}`}>Invite a Student</label>
                    <div className="groups-input-row">
                      <input id={`invite-${group.id}`} value={inviteIds[group.id] || ""}
                        onChange={(e) => setInviteIds((old) => ({ ...old, [group.id]: e.target.value }))}
                        placeholder="Student ID (GUID)" />
                      <button type="submit" disabled={busy === `invite-${group.id}` || !(inviteIds[group.id] || "").trim()}>
                        {busy === `invite-${group.id}` ? "Sending…" : "Send invite"}
                      </button>
                    </div>
                    <small>Only active, approved and verified Students can join.</small>
                  </form>}
                </article>
              );
            })}
          </div>}
      </section>

      <p className="groups-scope-note">This page manages group membership and invitations. Group-based Topic registration will be enabled after the TopicRegistration integration is completed.</p>
    </main>
  );
}
