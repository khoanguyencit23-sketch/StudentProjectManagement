import { useCallback, useEffect, useState } from "react";
import { universityAdminApi } from "../../../services/api";
import "./universities.css";

const emptyForm = { name: "", emailDomains: "", isActive: true };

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

    useEffect(() => {
        load();
    }, [load]);

    const resetForm = () => {
        setForm(emptyForm);
        setEditingId(null);
        setError("");
        setNotice("");
    };

    const edit = (university) => {
        setEditingId(university.id);
        setForm({
            name: university.name || "",
            emailDomains: (university.emailDomains || []).join("\n"),
            isActive: Boolean(university.isActive),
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
        <section className="admin-universities">
            <header className="um-page-header">
                <div>
                    <h1>University Management</h1>
                    <p>Manage universities and the email domains accepted during account registration.</p>
                </div>
            </header>

            {error && <p className="um-feedback error" role="alert">{error}</p>}
            {notice && <p className="um-feedback notice" role="status">{notice}</p>}

            <div className="um-content-grid">
                <section className="um-panel" aria-labelledby="um-form-title">
                    <div className="um-panel-heading">
                        <div>
                            <h2 id="um-form-title">{editingId ? "Edit university" : "Add university"}</h2>
                            <p>{editingId ? "Update the university details and accepted email domains." : "Register a university and its approved email domains."}</p>
                        </div>
                    </div>

                    <form className="um-form" onSubmit={submit}>
                        <div className="um-form-group">
                            <label htmlFor="um-university-name">University name</label>
                            <input
                                id="um-university-name"
                                type="text"
                                value={form.name}
                                onChange={(event) => setForm((old) => ({ ...old, name: event.target.value }))}
                                placeholder="Enter university name"
                                minLength={2}
                                maxLength={200}
                                autoComplete="organization"
                                required
                            />
                        </div>

                        <div className="um-form-group">
                            <label htmlFor="um-email-domains">Email domains</label>
                            <textarea
                                id="um-email-domains"
                                value={form.emailDomains}
                                onChange={(event) => setForm((old) => ({ ...old, emailDomains: event.target.value }))}
                                placeholder={"eiu.edu.vn\nstudent.example.edu"}
                                aria-describedby="um-domain-help"
                                required
                            />
                            <span id="um-domain-help" className="um-form-help">
                                Enter one domain per line, or separate multiple domains with commas.
                            </span>
                        </div>

                        <label className="um-active-label" htmlFor="um-university-active">
                            <input
                                id="um-university-active"
                                type="checkbox"
                                checked={form.isActive}
                                onChange={(event) => setForm((old) => ({ ...old, isActive: event.target.checked }))}
                            />
                            <span>University is active and can be selected during registration</span>
                        </label>

                        <div className="um-form-actions">
                            <button className="um-primary-button" type="submit" disabled={saving}>
                                {saving ? "Saving…" : editingId ? "Save changes" : "Create university"}
                            </button>
                            {editingId && (
                                <button className="um-secondary-button" type="button" onClick={resetForm} disabled={saving}>
                                    Cancel
                                </button>
                            )}
                        </div>
                    </form>
                </section>

                <section className="um-panel" aria-labelledby="um-list-title">
                    <div className="um-panel-heading">
                        <div>
                            <h2 id="um-list-title">Registered universities</h2>
                            <p>Universities and email domains currently configured in CPMS.</p>
                        </div>
                        <button className="um-refresh-button" type="button" onClick={load} disabled={loading}>
                            {loading ? "Loading…" : "Refresh"}
                        </button>
                    </div>

                    {loading ? (
                        <div className="um-loading" role="status">Loading universities…</div>
                    ) : universities.length === 0 ? (
                        <div className="um-empty">
                            <strong>No universities configured</strong>
                            <p>Add a university to make it available during registration.</p>
                        </div>
                    ) : (
                        <div className="um-university-list">
                            {universities.map((university) => (
                                <article className="um-university-item" key={university.id}>
                                    <div className="um-university-info">
                                        <div className="um-university-title">
                                            <h3>{university.name}</h3>
                                            <span className={`um-status-badge ${university.isActive ? "active" : "inactive"}`}>
                                                {university.isActive ? "Active" : "Inactive"}
                                            </span>
                                        </div>
                                        <p className="um-university-domains">
                                            {(university.emailDomains || []).join(", ") || "No active email domains"}
                                        </p>
                                    </div>
                                    <button className="um-edit-button" type="button" onClick={() => edit(university)}>
                                        Edit
                                    </button>
                                </article>
                            ))}
                        </div>
                    )}
                </section>
            </div>
        </section>
    );
}
