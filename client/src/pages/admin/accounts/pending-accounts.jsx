import { useCallback, useEffect, useState } from "react";
import { adminAccountApi } from "../../../services/api";
import { requestConfirm } from "../../../components/common/confirm-dialog";
import "./pending-accounts.css";

export default function AdminPendingAccounts() {
    const [accounts, setAccounts] = useState([]);
    const [loading, setLoading] = useState(true);
    const [error, setError] = useState("");
    const [busyId, setBusyId] = useState("");
    const [rejecting, setRejecting] = useState(null);
    const [reason, setReason] = useState("");

    const load = useCallback(async () => {
        setLoading(true); setError("");
        try {
            const response = await adminAccountApi.getPending();
            const payload = response.data?.data ?? response.data;
            setAccounts(Array.isArray(payload) ? payload : []);
        } catch (err) {
            setError(err.response?.data?.message || "Unable to load pending accounts.");
        } finally { setLoading(false); }
    }, []);

    useEffect(() => { load(); }, [load]);

    const approve = async (account) => {
        const confirmed = await requestConfirm(`Approve ${account.fullName} as ${account.requestedRole}?`, { title: "Approve account" });
        if (!confirmed) return;
        setBusyId(account.id); setError("");
        try {
            await adminAccountApi.review(account.id, { approve: true });
            await load();
        } catch (err) { setError(err.response?.data?.message || "Approval failed."); }
        finally { setBusyId(""); }
    };

    const reject = async (event) => {
        event.preventDefault();
        if (!rejecting || !reason.trim()) return;
        setBusyId(rejecting.id); setError("");
        try {
            await adminAccountApi.review(rejecting.id, { approve: false, rejectionReason: reason.trim() });
            setRejecting(null); setReason(""); await load();
        } catch (err) { setError(err.response?.data?.message || "Rejection failed."); }
        finally { setBusyId(""); }
    };

    return <section className="pending-accounts">
        <header className="pa-header">
            <div><h1>Pending account approvals</h1><p>Review verified university registrations before granting access.</p></div>
            <button type="button" onClick={load} disabled={loading}>Refresh</button>
        </header>
        {error && <p className="pa-error" role="alert">{error}</p>}
        {loading ? <p>Loading pending accounts…</p> : accounts.length === 0 ?
            <div className="pa-empty"><h2>No pending requests</h2><p>All verified registration requests have been reviewed.</p></div> :
            <div className="pa-list">{accounts.map(account => <article className="pa-card" key={account.id}>
                <div className="pa-info">
                    <h2>{account.fullName}</h2><p>{account.email}</p>
                    <dl><div><dt>University</dt><dd>{account.universityName || "—"}</dd></div>
                    <div><dt>Requested role</dt><dd>{account.requestedRole}</dd></div>
                    <div><dt>Submitted</dt><dd>{account.submittedAt ? new Date(account.submittedAt).toLocaleString() : "—"}</dd></div></dl>
                </div>
                <div className="pa-actions">
                    <button disabled={!!busyId} onClick={() => approve(account)}>{busyId === account.id ? "Processing…" : "Approve"}</button>
                    <button className="pa-reject" disabled={!!busyId} onClick={() => { setRejecting(account); setReason(""); }}>Reject</button>
                </div>
            </article>)}</div>}
        {rejecting && <div className="pa-overlay" role="presentation">
            <form className="pa-dialog" onSubmit={reject}>
                <h2>Reject registration</h2><p>Provide a clear reason. The applicant can review it and resubmit.</p>
                <label htmlFor="pa-reason">Rejection reason</label>
                <textarea id="pa-reason" value={reason} onChange={e => setReason(e.target.value)} maxLength={1000} required rows={4}/>
                <div className="pa-dialog-actions">
                    <button type="button" onClick={() => setRejecting(null)}>Cancel</button>
                    <button className="pa-reject" type="submit" disabled={!reason.trim() || !!busyId}>Confirm rejection</button>
                </div>
            </form>
        </div>}
    </section>;
}