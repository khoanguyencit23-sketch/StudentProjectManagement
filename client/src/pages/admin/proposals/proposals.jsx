import { useCallback, useEffect, useState } from "react";
import { topicApi } from "../../../services/api";
import { requestConfirm } from "../../../components/common/confirm-dialog";

const unwrap = (response) => response?.data?.data ?? response?.data ?? null;
const errorText = (error) => error?.response?.data?.message || error?.message || "Request failed.";
const proposalStatus = (status) => ({ 1: "Pending Approval", 6: "Revision Requested" }[status] || String(status));

function AdminProposals() {
    const [proposals, setProposals] = useState([]);
    const [categories, setCategories] = useState([]);
    const [supervisors, setSupervisors] = useState([]);
    const [selectedSupervisors, setSelectedSupervisors] = useState({});
    const [categoryName, setCategoryName] = useState("");
    const [notes, setNotes] = useState({});
    const [loading, setLoading] = useState(true);
    const [busyId, setBusyId] = useState(null);
    const [error, setError] = useState("");
    const [notice, setNotice] = useState("");

    const load = useCallback(async () => {
        setLoading(true);
        setError("");
        try {
            const [proposalResult, categoryResult, supervisorResult] = await Promise.all([
                topicApi.getPendingProposals(),
                topicApi.getAllCategories(),
                topicApi.getSupervisors(),
            ]);
            const proposalData = unwrap(proposalResult);
            const categoryData = unwrap(categoryResult);
            const supervisorData = unwrap(supervisorResult);
            setProposals(Array.isArray(proposalData) ? proposalData : []);
            setCategories(Array.isArray(categoryData) ? categoryData : []);
            setSupervisors(Array.isArray(supervisorData) ? supervisorData : []);
        } catch (err) {
            setError(errorText(err));
        } finally {
            setLoading(false);
        }
    }, []);

    useEffect(() => { load(); }, [load]);

    const review = async (proposal, action) => {
        const reviewNotes = (notes[proposal.id] || "").trim();
        const supervisorId = selectedSupervisors[proposal.id] || "";
        if (action === 1 && proposal.isStudentProposal && !supervisorId) {
            setError("Select a Supervisor before approving this Student Proposal.");
            return;
        }
        if (action === 3 && !reviewNotes) {
            setError("Enter revision instructions before requesting a revision.");
            return;
        }
        if (action === 2 && !reviewNotes) {
            setError("Enter a rejection reason before rejecting a proposal.");
            return;
        }
        if (action === 2 && !(await requestConfirm(`Reject proposal “${proposal.title}”?`, { title: "Reject proposal", tone: "danger", confirmText: "Reject" }))) return;
        setBusyId(proposal.id);
        setError("");
        setNotice("");
        try {
            await topicApi.reviewProposal(proposal.id, {
                action,
                reviewNotes: reviewNotes || null,
                supervisorId: proposal.isStudentProposal && action === 1 ? supervisorId : null,
            });
            setNotice(action === 1 ? "Proposal approved." : action === 2 ? "Proposal rejected." : "Revision requested.");
            await load();
        } catch (err) {
            setError(errorText(err));
        } finally {
            setBusyId(null);
        }
    };

    const createCategory = async (event) => {
        event.preventDefault();
        if (!categoryName.trim()) return;
        setError("");
        setNotice("");
        try {
            await topicApi.createCategory({ name: categoryName.trim() });
            setCategoryName("");
            setNotice("Category created and activated.");
            await load();
        } catch (err) {
            setError(errorText(err));
        }
    };

    const toggleCategory = async (category) => {
        setError("");
        setNotice("");
        try {
            await topicApi.updateCategory(category.id, { name: category.name, isActive: !category.isActive });
            setNotice(`Category “${category.name}” ${category.isActive ? "deactivated" : "activated"}.`);
            await load();
        } catch (err) {
            setError(errorText(err));
        }
    };

    const card = { background: "#fff", border: "1px solid #e2e8f0", borderRadius: 12, padding: 20, marginBottom: 16 };
    const field = { width: "100%", boxSizing: "border-box", border: "1px solid #cbd5e1", borderRadius: 8, padding: "10px 12px", font: "inherit" };
    const btn = { border: 0, borderRadius: 8, padding: "9px 13px", color: "#fff", cursor: "pointer", fontWeight: 600 };

    return (
        <div style={{ maxWidth: 1100, margin: "0 auto" }}>
            <div style={{ marginBottom: 22 }}>
                <h1 style={{ margin: "0 0 6px", color: "#172554" }}>Topic Proposals & Categories</h1>
                <p style={{ margin: 0, color: "#64748b" }}>Review Student and Lecturer proposals. Manage active categories used by every topic.</p>
            </div>
            {error && <div role="alert" style={{ ...card, color: "#b91c1c", background: "#fef2f2", borderColor: "#fecaca" }}>{error}</div>}
            {notice && <div role="status" style={{ ...card, color: "#166534", background: "#f0fdf4", borderColor: "#bbf7d0" }}>{notice}</div>}

            <section style={card}>
                <div style={{ display: "flex", justifyContent: "space-between", gap: 12, flexWrap: "wrap", alignItems: "baseline" }}>
                    <div><h2 style={{ margin: "0 0 5px" }}>Proposals awaiting decision</h2><p style={{ margin: 0, color: "#64748b", fontSize: 14 }}>Approval publishes lecturer proposals or approves student proposals for their group.</p></div>
                    <strong>{loading ? "…" : `${proposals.length} pending`}</strong>
                </div>
                {loading ? <p>Loading proposals…</p> : proposals.length === 0 ? <p style={{ color: "#64748b", marginBottom: 0 }}>There are no proposals awaiting review.</p> : (
                    <div style={{ display: "grid", gap: 14, marginTop: 16 }}>
                        {proposals.map((proposal) => (
                            <article key={proposal.id} style={{ border: "1px solid #e2e8f0", borderRadius: 10, padding: 16 }}>
                                <div style={{ display: "flex", justifyContent: "space-between", gap: 12, alignItems: "start", flexWrap: "wrap" }}>
                                    <div>
                                        <h3 style={{ margin: "0 0 5px", color: "#1e293b" }}>{proposal.title}</h3>
                                        <div style={{ color: "#64748b", fontSize: 13 }}>
                                            {proposal.isStudentProposal ? "Student Group Proposal" : "Lecturer Proposal"} · {proposal.major} · {proposal.domain}
                                        </div>
                                    </div>
                                    <span style={{ padding: "5px 10px", borderRadius: 20, background: proposal.status === 6 ? "#fff7ed" : "#eff6ff", color: proposal.status === 6 ? "#c2410c" : "#1d4ed8", fontSize: 12, fontWeight: 700 }}>{proposalStatus(proposal.status)}</span>
                                </div>
                                <p style={{ whiteSpace: "pre-wrap", color: "#475569", lineHeight: 1.5 }}>{proposal.description}</p>
                                <div style={{ display: "flex", gap: 12, flexWrap: "wrap", fontSize: 13, color: "#64748b" }}>
                                    <span>Supervisor: <strong>{proposal.supervisorName || "Not assigned"}</strong></span>
                                    {proposal.proposedByLecturerName && <span>Submitted by: <strong>{proposal.proposedByLecturerName}</strong></span>}
                                    {proposal.proposedByStudentName && <span>Group representative: <strong>{proposal.proposedByStudentName}</strong></span>}
                                    {proposal.proposalUrl && <a href={proposal.proposalUrl} target="_blank" rel="noreferrer">Open proposal document</a>}
                                </div>
                                <div style={{ display: "flex", gap: 6, flexWrap: "wrap", marginTop: 10 }}>
                                    {(proposal.categories || []).map((category) => <span key={category.id} style={{ background: "#f1f5f9", color: "#475569", borderRadius: 20, padding: "4px 9px", fontSize: 12 }}>{category.name}</span>)}
                                </div>
                                {proposal.proposalReviewNotes && <p style={{ color: "#b45309", fontSize: 13 }}>Previous feedback: {proposal.proposalReviewNotes}</p>}
                                {proposal.isStudentProposal && (
                                    <label style={{ display: "block", marginTop: 14, marginBottom: 6, fontSize: 13, fontWeight: 600 }}>
                                        Assign Supervisor before approval
                                        <select
                                            value={selectedSupervisors[proposal.id] || ""}
                                            onChange={(event) => setSelectedSupervisors((previous) => ({ ...previous, [proposal.id]: event.target.value }))}
                                            style={{ ...field, display: "block", marginTop: 6 }}
                                        >
                                            <option value="">Select a Supervisor</option>
                                            {supervisors.map((supervisor) => (
                                                <option key={supervisor.id} value={supervisor.id}>{supervisor.fullName} ({supervisor.email})</option>
                                            ))}
                                        </select>
                                    </label>
                                )}
                                <label style={{ display: "block", marginTop: 14, marginBottom: 6, fontSize: 13, fontWeight: 600 }}>Review notes / revision instructions</label>
                                <textarea value={notes[proposal.id] ?? proposal.proposalReviewNotes ?? ""} onChange={(e) => setNotes((previous) => ({ ...previous, [proposal.id]: e.target.value }))} rows={3} maxLength={1000} style={{ ...field, resize: "vertical" }} placeholder="Explain what must be improved when requesting a revision…" />
                                <div style={{ display: "flex", gap: 8, marginTop: 12, flexWrap: "wrap" }}>
                                    <button type="button" disabled={busyId === proposal.id} style={{ ...btn, background: "#15803d" }} onClick={() => review(proposal, 1)}>Approve</button>
                                    <button type="button" disabled={busyId === proposal.id} style={{ ...btn, background: "#c2410c" }} onClick={() => review(proposal, 3)}>Request Revision</button>
                                    <button type="button" disabled={busyId === proposal.id} style={{ ...btn, background: "#b91c1c" }} onClick={() => review(proposal, 2)}>Reject</button>
                                </div>
                            </article>
                        ))}
                    </div>
                )}
            </section>

            <section style={card}>
                <h2 style={{ margin: "0 0 5px" }}>Category Management</h2>
                <p style={{ color: "#64748b", fontSize: 14 }}>Every topic must retain at least one active category. Categories used as the last active category of a topic cannot be deactivated.</p>
                <form onSubmit={createCategory} style={{ display: "flex", gap: 10, maxWidth: 620, alignItems: "center", flexWrap: "wrap" }}>
                    <input style={{ ...field, flex: "1 1 260px" }} value={categoryName} onChange={(e) => setCategoryName(e.target.value)} placeholder="New category name" minLength={2} maxLength={100} required />
                    <button type="submit" style={{ ...btn, background: "#3347a8" }}>Add Category</button>
                </form>
                <div style={{ display: "grid", gap: 8, marginTop: 16 }}>
                    {categories.map((category) => (
                        <div key={category.id} style={{ display: "flex", justifyContent: "space-between", alignItems: "center", gap: 12, borderBottom: "1px solid #e2e8f0", padding: "10px 0" }}>
                            <div><strong>{category.name}</strong><div style={{ fontSize: 12, color: category.isActive ? "#15803d" : "#64748b" }}>{category.isActive ? "Active" : "Inactive"}</div></div>
                            <button type="button" style={{ ...btn, background: category.isActive ? "#64748b" : "#15803d" }} onClick={() => toggleCategory(category)}>{category.isActive ? "Deactivate" : "Activate"}</button>
                        </div>
                    ))}
                </div>
            </section>
        </div>
    );
}

export default AdminProposals;
