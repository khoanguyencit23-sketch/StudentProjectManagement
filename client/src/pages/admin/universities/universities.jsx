import { useCallback, useEffect, useState } from "react";
import { universityAdminApi } from "../../../services/api";

const emptyForm = { name: "", emailDomains: "", isActive: true };
const panelStyle = {
    background: "#fff",
    border: "1px solid #e5e7eb",
    borderRadius: 12,
    padding: 20,
};
const inputStyle = {
    width: "100%",
    padding: "10px 12px",
    border: "1px solid #d1d5db",
    borderRadius: 8,
    boxSizing: "border-box",
};

export default function AdminUniversities() {
    const [universities, setUniversities] = useState([]);
    const [form, setForm] = useState(emptyForm);
    const [editingId, setEditingId] = useState(null);
    const [loading, setLoading] = useState(true);
    const [saving, setSaving] = useState(false);
    const [error, setError] = useState("");
    const [notice, setNotice] = useState("");

    const load = useCallback(async () => {
        setLoading(true);
        setError("");
        try {
            const response = await universityAdminApi.getAll();
            const data = response.data?.data ?? [];
            setUniversities(Array.isArray(data) ? data : []);
        } catch (err) {
            setError(err.response?.data?.message || "Unable to load universities.");
        } finally {
            setLoading(false);
        }
    }, []);

    useEffect(() => { load(); }, [load]);

    const resetForm = () => {
        setForm(emptyForm);
        setEditingId(null);
        setError("");
        setNotice("");
    };

    const edit = (university) => {
        setEditingId(university.id);
        setForm({
            name: university.name,
            emailDomains: (university.emailDomains || []).join("\n"),
            isActive: university.isActive,
        });
        setNotice("");
        setError("");
        window.scrollTo({ top: 0, behavior: "smooth" });
    };

    const submit = async (event) => {
        event.preventDefault();
        setSaving(true);
        setError("");
        setNotice("");
        const domains = form.emailDomains
            .split(/[\n,;]+/)
            .map((value) => value.trim().replace(/^@/, "").toLowerCase())
            .filter(Boolean);

        try {
            const payload = {
                name: form.name.trim(),
                emailDomains: domains,
                isActive: form.isActive,
            };
            if (editingId) {
                await universityAdminApi.update(editingId, payload);
                setNotice("University updated successfully.");
            } else {
                await universityAdminApi.create(payload);
                setNotice("University created successfully.");
            }
            setForm(emptyForm);
            setEditingId(null);
            await load();
        } catch (err) {
            setError(err.response?.data?.message || "Unable to save the university.");
        } finally {
            setSaving(false);
        }
    };

    return (
        <section style={{ display: "grid", gap: 20 }}>
            <header>
                <h1 style={{ marginBottom: 6 }}>University Management</h1>
                <p style={{ margin: 0, color: "#64748b" }}>
                    Manage universities and the email domains accepted during account registration.
                </p>
            </header>

            <form onSubmit={submit} style={{ ...panelStyle, display: "grid", gap: 14, maxWidth: 760 }}>
                <h2 style={{ margin: 0, fontSize: 18 }}>{editingId ? "Edit university" : "Add university"}</h2>
                <label style={{ display: "grid", gap: 6 }}>
                    <span>University name</span>
                    <input
                        style={inputStyle}
                        value={form.name}
                        onChange={(event) => setForm((old) => ({ ...old, name: event.target.value }))}
                        minLength={2}
                        maxLength={200}
                        required
                    />
                </label>
                <label style={{ display: "grid", gap: 6 }}>
                    <span>Email domains (one per line or separated by commas)</span>
                    <textarea
                        style={{ ...inputStyle, minHeight: 100, resize: "vertical" }}
                        value={form.emailDomains}
                        onChange={(event) => setForm((old) => ({ ...old, emailDomains: event.target.value }))}
                        placeholder={"eiu.edu.vn\nstudent.example.edu"}
                        required
                    />
                </label>
                <label style={{ display: "flex", alignItems: "center", gap: 8 }}>
                    <input
                        type="checkbox"
                        checked={form.isActive}
                        onChange={(event) => setForm((old) => ({ ...old, isActive: event.target.checked }))}
                    />
                    University is active and can be selected during registration
                </label>
                {error && <p role="alert" style={{ color: "#b91c1c", margin: 0 }}>{error}</p>}
                {notice && <p role="status" style={{ color: "#047857", margin: 0 }}>{notice}</p>}
                <div style={{ display: "flex", gap: 10 }}>
                    <button type="submit" disabled={saving} style={{ padding: "10px 16px" }}>
                        {saving ? "Saving..." : editingId ? "Save changes" : "Create university"}
                    </button>
                    {editingId && <button type="button" onClick={resetForm} disabled={saving}>Cancel edit</button>}
                </div>
            </form>

            <div style={panelStyle}>
                <div style={{ display: "flex", justifyContent: "space-between", alignItems: "center", gap: 12 }}>
                    <h2 style={{ margin: 0, fontSize: 18 }}>Registered universities</h2>
                    <button type="button" onClick={load} disabled={loading}>Refresh</button>
                </div>
                {loading ? <p>Loading universities…</p> : universities.length === 0 ? (
                    <p style={{ color: "#64748b" }}>No universities have been configured.</p>
                ) : (
                    <div style={{ display: "grid", gap: 12, marginTop: 16 }}>
                        {universities.map((university) => (
                            <article key={university.id} style={{ borderTop: "1px solid #e5e7eb", paddingTop: 14, display: "flex", justifyContent: "space-between", gap: 16 }}>
                                <div style={{ minWidth: 0 }}>
                                    <strong>{university.name}</strong>
                                    <span style={{ marginLeft: 10, color: university.isActive ? "#047857" : "#b91c1c", fontSize: 12 }}>
                                        {university.isActive ? "Active" : "Inactive"}
                                    </span>
                                    <p style={{ margin: "6px 0 0", color: "#64748b", overflowWrap: "anywhere" }}>
                                        {(university.emailDomains || []).join(", ") || "No active email domains"}
                                    </p>
                                </div>
                                <button type="button" onClick={() => edit(university)}>Edit</button>
                            </article>
                        ))}
                    </div>
                )}
            </div>
        </section>
    );
}
