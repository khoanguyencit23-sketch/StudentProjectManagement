import { useEffect, useMemo, useState } from "react";
import { statsApi } from "../../../services/api";

const cardStyle = { background: "#fff", border: "1px solid #e2e8f0", borderRadius: 10, padding: 18 };
const inputStyle = { width: "100%", boxSizing: "border-box", padding: "9px 10px", border: "1px solid #cbd5e1", borderRadius: 6, background: "#fff" };
const primaryButton = { background: "#1d4ed8", color: "white", border: 0, borderRadius: 6, padding: "9px 13px", fontWeight: 600, cursor: "pointer" };

function unwrap(response) {
    return response?.data?.data ?? response?.data ?? [];
}

function saveBlob(data, fileName, contentType) {
    const blob = new Blob([data], { type: contentType });
    const url = window.URL.createObjectURL(blob);
    const link = document.createElement("a");
    link.href = url;
    link.download = fileName;
    document.body.appendChild(link);
    link.click();
    link.remove();
    window.URL.revokeObjectURL(url);
}

export default function AdminReports() {
    const [periods, setPeriods] = useState([]);
    const [topics, setTopics] = useState([]);
    const [stats, setStats] = useState(null);
    const [summaries, setSummaries] = useState([]);
    const [history, setHistory] = useState([]);
    const [filters, setFilters] = useState({ academicYear: "", semester: "", defenseDateFrom: "", defenseDateTo: "", supervisorId: "", topicId: "" });
    const [periodForm, setPeriodForm] = useState({ academicYear: "", semester: "", startDate: "", endDate: "", isActive: true });
    const [loading, setLoading] = useState(true);
    const [busyAction, setBusyAction] = useState("");
    const [error, setError] = useState("");
    const [notice, setNotice] = useState("");

    const academicYears = useMemo(() => [...new Set(periods.map((period) => period.academicYear))].sort().reverse(), [periods]);
    const semesters = useMemo(() => [...new Set(periods
        .filter((period) => !filters.academicYear || period.academicYear === filters.academicYear)
        .map((period) => period.semester))].sort(), [periods, filters.academicYear]);

    const supervisors = useMemo(() => {
        const lookup = new Map();
        for (const topic of topics) {
            if (topic.supervisorId) lookup.set(topic.supervisorId, topic.supervisorName || "Lecturer");
        }
        return [...lookup.entries()].map(([id, name]) => ({ id, name })).sort((a, b) => a.name.localeCompare(b.name));
    }, [topics]);

    const buildQuery = (overrideFilters = filters) => ({
            ...(overrideFilters.academicYear ? { academicYear: overrideFilters.academicYear } : {}),
            ...(overrideFilters.semester ? { semester: overrideFilters.semester } : {}),
            ...(overrideFilters.defenseDateFrom ? { defenseDateFrom: overrideFilters.defenseDateFrom } : {}),
            ...(overrideFilters.defenseDateTo ? { defenseDateTo: overrideFilters.defenseDateTo } : {}),
            ...(overrideFilters.supervisorId ? { supervisorId: overrideFilters.supervisorId } : {}),
            ...(overrideFilters.topicId ? { topicId: overrideFilters.topicId } : {}),
        });

    const refreshHistory = async () => {
        const response = await statsApi.getReportHistory();
        setHistory(unwrap(response));
    };

    const loadReportData = async (query = buildQuery()) => {
        setLoading(true);
        setError("");
        try {
            const [statsResponse, topicsResponse] = await Promise.all([
                statsApi.getDashboardStats(query),
                statsApi.getTopicSummaries(query),
            ]);
            setStats(unwrap(statsResponse));
            setSummaries(unwrap(topicsResponse));
        } catch (err) {
            setError(err.response?.data?.message || "Unable to load the report data. Check the selected academic period and filters.");
        } finally {
            setLoading(false);
        }
    };

    useEffect(() => {
        const initialize = async () => {
            setLoading(true);
            try {
                const [periodResponse, topicResponse, historyResponse] = await Promise.all([
                    statsApi.getAcademicPeriods(),
                    statsApi.getTopicSummaries(),
                    statsApi.getReportHistory(),
                ]);
                const periodItems = unwrap(periodResponse);
                setPeriods(periodItems);
                setPeriodForm((current) => ({ ...current, isActive: !periodItems.some((item) => item.isActive) }));
                setTopics(unwrap(topicResponse));
                setHistory(unwrap(historyResponse));
                const activePeriod = periodItems.find((item) => item.isActive);
                if (activePeriod) {
                    const nextFilters = { ...filters, academicYear: activePeriod.academicYear, semester: activePeriod.semester };
                    setFilters(nextFilters);
                    const data = { academicYear: activePeriod.academicYear, semester: activePeriod.semester };
                    const [statsResponse, summariesResponse] = await Promise.all([
                        statsApi.getDashboardStats(data),
                        statsApi.getTopicSummaries(data),
                    ]);
                    setStats(unwrap(statsResponse));
                    setSummaries(unwrap(summariesResponse));
                } else {
                    await loadReportData({});
                }
            } catch (err) {
                setError(err.response?.data?.message || "Unable to initialize Statistics & Reporting.");
            } finally {
                setLoading(false);
            }
        };
        initialize();
        // The report page loads once; subsequent refreshes are triggered by the filter form.
        // eslint-disable-next-line react-hooks/exhaustive-deps
    }, []);

    const handleFilter = async (event) => {
        event.preventDefault();
        await loadReportData(buildQuery());
    };

    const handleExport = async (format) => {
        setBusyAction(`export-${format}`);
        setError("");
        setNotice("");
        try {
            const query = buildQuery();
            const response = format === "pdf" ? await statsApi.downloadPdfReport(query)
                : format === "xlsx" ? await statsApi.downloadExcelReport(query)
                    : await statsApi.downloadCsvReport(query);
            const extension = format === "xlsx" ? "xlsx" : format;
            const contentType = format === "pdf" ? "application/pdf" : format === "xlsx"
                ? "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet" : "text/csv;charset=utf-8";
            saveBlob(response.data, `CPMS_Statistics_${new Date().toISOString().replace(/[:.]/g, "-")}.${extension}`, contentType);
            setNotice(`${format.toUpperCase()} report generated and saved to report history.`);
            await refreshHistory();
        } catch (err) {
            setError(err.response?.data?.message || `Unable to generate ${format.toUpperCase()} report.`);
        } finally {
            setBusyAction("");
        }
    };

    const handleHistoryDownload = async (item) => {
        setBusyAction(`history-${item.id}`);
        try {
            const response = await statsApi.downloadHistoricalReport(item.id);
            saveBlob(response.data, item.fileName, item.contentType || "application/octet-stream");
        } catch (err) {
            setError(err.response?.data?.message || "Unable to download the saved report.");
        } finally {
            setBusyAction("");
        }
    };

    const handleCreatePeriod = async (event) => {
        event.preventDefault();
        setBusyAction("period");
        setError("");
        setNotice("");
        try {
            const response = await statsApi.createAcademicPeriod(periodForm);
            const created = unwrap(response);
            const nextPeriodsResponse = await statsApi.getAcademicPeriods();
            const nextPeriods = unwrap(nextPeriodsResponse);
            setPeriods(nextPeriods);
            setFilters((current) => ({ ...current, academicYear: created.academicYear || current.academicYear, semester: created.semester || current.semester }));
            setPeriodForm({ academicYear: periodForm.academicYear, semester: "", startDate: "", endDate: "", isActive: !nextPeriods.some((item) => item.isActive) });
            setNotice("Academic period created. You can now use it as a report filter.");
        } catch (err) {
            setError(err.response?.data?.message || "Unable to create academic period.");
        } finally {
            setBusyAction("");
        }
    };


    const handleTogglePeriodActive = async (period) => {
        const anotherActivePeriodExists = periods.some((item) => item.isActive && item.id !== period.id);
        if (!period.isActive && anotherActivePeriodExists) {
            setError("Deactivate the current active period before activating a different period.");
            return;
        }
        setBusyAction(`toggle-period-${period.id}`);
        setError("");
        setNotice("");
        try {
            await statsApi.updateAcademicPeriod(period.id, {
                academicYear: period.academicYear,
                semester: period.semester,
                startDate: period.startDate,
                endDate: period.endDate,
                isActive: !period.isActive,
            });
            const response = await statsApi.getAcademicPeriods();
            const nextPeriods = unwrap(response);
            setPeriods(nextPeriods);
            setPeriodForm((current) => ({ ...current, isActive: !nextPeriods.some((item) => item.isActive) }));
            setNotice(period.isActive ? "Academic period deactivated." : "Academic period activated.");
        } catch (err) {
            setError(err.response?.data?.message || "Unable to update academic period.");
        } finally {
            setBusyAction("");
        }
    };

    const handleDeletePeriod = async (period) => {
        setBusyAction(`delete-period-${period.id}`);
        try {
            await statsApi.deleteAcademicPeriod(period.id);
            const response = await statsApi.getAcademicPeriods();
            const nextPeriods = unwrap(response);
            setPeriods(nextPeriods);
            setPeriodForm((current) => ({ ...current, isActive: !nextPeriods.some((item) => item.isActive) }));
            setFilters((current) => current.academicYear === period.academicYear && current.semester === period.semester
                ? { ...current, academicYear: "", semester: "" } : current);
            setNotice("Academic period removed from available filters.");
        } catch (err) {
            setError(err.response?.data?.message || "Unable to remove academic period.");
        } finally {
            setBusyAction("");
        }
    };

    return (
        <div style={{ display: "grid", gap: 18, color: "#0f172a" }}>
            <header>
                <h1 style={{ margin: "0 0 6px", fontSize: 26 }}>Statistics & Reporting</h1>
                <p style={{ margin: 0, color: "#64748b" }}>Role-secured CPMS statistics, filtered exports and downloadable report history.</p>
            </header>

            {error && <div role="alert" style={{ padding: 12, borderRadius: 8, background: "#fef2f2", color: "#b91c1c" }}>{error}</div>}
            {notice && <div role="status" style={{ padding: 12, borderRadius: 8, background: "#eff6ff", color: "#1d4ed8" }}>{notice}</div>}

            <section style={cardStyle}>
                <h2 style={{ margin: "0 0 14px", fontSize: 18 }}>Report filters</h2>
                <form onSubmit={handleFilter} style={{ display: "grid", gridTemplateColumns: "repeat(auto-fit, minmax(190px, 1fr))", gap: 12, alignItems: "end" }}>
                    <label style={{ display: "grid", gap: 6, fontSize: 13, fontWeight: 600 }}>Academic year
                        <select style={inputStyle} value={filters.academicYear} onChange={(e) => setFilters({ ...filters, academicYear: e.target.value, semester: "" })}>
                            <option value="">All academic years</option>
                            {academicYears.map((year) => <option key={year} value={year}>{year}</option>)}
                        </select>
                    </label>
                    <label style={{ display: "grid", gap: 6, fontSize: 13, fontWeight: 600 }}>Semester
                        <select style={inputStyle} value={filters.semester} disabled={!filters.academicYear} onChange={(e) => setFilters({ ...filters, semester: e.target.value })}>
                            <option value="">All semesters</option>
                            {semesters.map((semester) => <option key={semester} value={semester}>{semester}</option>)}
                        </select>
                    </label>
                    <label style={{ display: "grid", gap: 6, fontSize: 13, fontWeight: 600 }}>Defense date from
                        <input style={inputStyle} type="date" value={filters.defenseDateFrom} onChange={(e) => setFilters({ ...filters, defenseDateFrom: e.target.value })} />
                    </label>
                    <label style={{ display: "grid", gap: 6, fontSize: 13, fontWeight: 600 }}>Defense date to
                        <input style={inputStyle} type="date" value={filters.defenseDateTo} onChange={(e) => setFilters({ ...filters, defenseDateTo: e.target.value })} />
                    </label>
                    <label style={{ display: "grid", gap: 6, fontSize: 13, fontWeight: 600 }}>Supervisor
                        <select style={inputStyle} value={filters.supervisorId} onChange={(e) => setFilters({ ...filters, supervisorId: e.target.value })}>
                            <option value="">All supervisors</option>
                            {supervisors.map((item) => <option key={item.id} value={item.id}>{item.name}</option>)}
                        </select>
                    </label>
                    <label style={{ display: "grid", gap: 6, fontSize: 13, fontWeight: 600 }}>Topic
                        <select style={inputStyle} value={filters.topicId} onChange={(e) => setFilters({ ...filters, topicId: e.target.value })}>
                            <option value="">All topics</option>
                            {topics.map((item) => <option key={item.topicId} value={item.topicId}>{item.topicTitle}</option>)}
                        </select>
                    </label>
                    <button style={primaryButton} type="submit" disabled={loading}>{loading ? "Loading..." : "Apply filters"}</button>
                </form>
                <div style={{ display: "flex", flexWrap: "wrap", gap: 8, marginTop: 14 }}>
                    {["pdf", "xlsx", "csv"].map((format) => (
                        <button key={format} type="button" onClick={() => handleExport(format)} disabled={!!busyAction || loading}
                            style={{ ...primaryButton, background: format === "pdf" ? "#334155" : format === "xlsx" ? "#047857" : "#475569", opacity: busyAction ? 0.65 : 1 }}>
                            {busyAction === `export-${format}` ? "Generating..." : `Export ${format.toUpperCase()}`}
                        </button>
                    ))}
                </div>
            </section>

            <section style={{ display: "grid", gridTemplateColumns: "repeat(auto-fit, minmax(145px, 1fr))", gap: 12 }}>
                {[
                    ["Topics", stats?.totalTopics], ["Students", stats?.totalStudents], ["Groups", stats?.totalGroups],
                    ["Pending registrations", stats?.pendingRegistrations], ["Completed milestones", stats?.completedMilestones],
                    ["Published results", stats?.publishedResults], ["Average score", stats?.publishedResults > 0 ? `${Number(stats.averageGrade || 0).toFixed(2)}/100` : "—"],
                ].map(([label, value]) => <div key={label} style={cardStyle}><div style={{ color: "#64748b", fontSize: 12 }}>{label}</div><strong style={{ display: "block", fontSize: 24, marginTop: 7 }}>{loading ? "…" : value ?? 0}</strong></div>)}
            </section>

            <section style={cardStyle}>
                <h2 style={{ margin: "0 0 12px", fontSize: 18 }}>Topic summaries</h2>
                <div style={{ overflowX: "auto" }}>
                    <table style={{ width: "100%", borderCollapse: "collapse", minWidth: 900, fontSize: 13 }}>
                        <thead><tr style={{ background: "#f8fafc", textAlign: "left" }}>
                            {["Topic", "Supervisor", "Status", "Registrations", "Groups", "Students", "Milestones", "Published results", "Average / 100"].map((heading) => <th key={heading} style={{ padding: 10, borderBottom: "1px solid #e2e8f0" }}>{heading}</th>)}
                        </tr></thead>
                        <tbody>
                            {summaries.map((topic) => <tr key={topic.topicId}>
                                <td style={{ padding: 10, borderBottom: "1px solid #f1f5f9", fontWeight: 600 }}>{topic.topicTitle}</td>
                                <td style={{ padding: 10, borderBottom: "1px solid #f1f5f9" }}>{topic.supervisorName || "—"}</td>
                                <td style={{ padding: 10, borderBottom: "1px solid #f1f5f9" }}>{topic.status}</td>
                                <td style={{ padding: 10, borderBottom: "1px solid #f1f5f9" }}>{topic.approvedRegistrations}</td>
                                <td style={{ padding: 10, borderBottom: "1px solid #f1f5f9" }}>{topic.groupRegistrations}</td>
                                <td style={{ padding: 10, borderBottom: "1px solid #f1f5f9" }}>{topic.studentCount}</td>
                                <td style={{ padding: 10, borderBottom: "1px solid #f1f5f9" }}>{topic.completedMilestones}/{topic.milestoneCount}</td>
                                <td style={{ padding: 10, borderBottom: "1px solid #f1f5f9" }}>{topic.publishedResults}</td>
                                <td style={{ padding: 10, borderBottom: "1px solid #f1f5f9" }}>{topic.averageGrade == null ? "—" : Number(topic.averageGrade).toFixed(2)}</td>
                            </tr>)}
                            {!loading && summaries.length === 0 && <tr><td colSpan={9} style={{ padding: 20, textAlign: "center", color: "#64748b" }}>No matching topics.</td></tr>}
                        </tbody>
                    </table>
                </div>
            </section>

            <section style={cardStyle}>
                <h2 style={{ margin: "0 0 12px", fontSize: 18 }}>Report export history</h2>
                <div style={{ overflowX: "auto" }}>
                    <table style={{ width: "100%", borderCollapse: "collapse", minWidth: 720, fontSize: 13 }}>
                        <thead><tr style={{ background: "#f8fafc", textAlign: "left" }}>
                            {["Generated", "Format", "File", "Generated by", "Filters", "Action"].map((heading) => <th key={heading} style={{ padding: 10, borderBottom: "1px solid #e2e8f0" }}>{heading}</th>)}
                        </tr></thead>
                        <tbody>
                            {history.map((item) => <tr key={item.id}>
                                <td style={{ padding: 10, borderBottom: "1px solid #f1f5f9", whiteSpace: "nowrap" }}>{new Date(item.generatedAt).toLocaleString()}</td>
                                <td style={{ padding: 10, borderBottom: "1px solid #f1f5f9" }}>{item.format}</td>
                                <td style={{ padding: 10, borderBottom: "1px solid #f1f5f9" }}>{item.fileName}</td>
                                <td style={{ padding: 10, borderBottom: "1px solid #f1f5f9" }}>{item.generatedByName}</td>
                                <td style={{ padding: 10, borderBottom: "1px solid #f1f5f9", maxWidth: 260 }}>{item.filterSummary}</td>
                                <td style={{ padding: 10, borderBottom: "1px solid #f1f5f9" }}>
                                    <button type="button" onClick={() => handleHistoryDownload(item)} disabled={!!busyAction} style={{ ...primaryButton, padding: "6px 9px" }}>
                                        {busyAction === `history-${item.id}` ? "Loading..." : "Download"}
                                    </button>
                                </td>
                            </tr>)}
                            {history.length === 0 && <tr><td colSpan={6} style={{ padding: 20, textAlign: "center", color: "#64748b" }}>No reports have been exported yet.</td></tr>}
                        </tbody>
                    </table>
                </div>
            </section>

            <section style={cardStyle}>
                <h2 style={{ margin: "0 0 6px", fontSize: 18 }}>Configure academic reporting periods</h2>
                <p style={{ margin: "0 0 14px", color: "#64748b", fontSize: 13 }}>Define a date range for each academic year and semester. This creates meaningful historical period filters instead of inferring dates from a semester label.</p>
                <form onSubmit={handleCreatePeriod} style={{ display: "grid", gridTemplateColumns: "repeat(auto-fit, minmax(170px, 1fr))", gap: 12, alignItems: "end" }}>
                    <label style={{ display: "grid", gap: 6, fontSize: 13, fontWeight: 600 }}>Academic year
                        <input style={inputStyle} placeholder="2026-2027" pattern="[0-9]{4}-[0-9]{4}" value={periodForm.academicYear} onChange={(e) => setPeriodForm({ ...periodForm, academicYear: e.target.value })} required />
                    </label>
                    <label style={{ display: "grid", gap: 6, fontSize: 13, fontWeight: 600 }}>Semester
                        <input style={inputStyle} placeholder="Fall 2026" maxLength={40} value={periodForm.semester} onChange={(e) => setPeriodForm({ ...periodForm, semester: e.target.value })} required />
                    </label>
                    <label style={{ display: "grid", gap: 6, fontSize: 13, fontWeight: 600 }}>Start date
                        <input style={inputStyle} type="date" value={periodForm.startDate} onChange={(e) => setPeriodForm({ ...periodForm, startDate: e.target.value })} required />
                    </label>
                    <label style={{ display: "grid", gap: 6, fontSize: 13, fontWeight: 600 }}>End date
                        <input style={inputStyle} type="date" value={periodForm.endDate} onChange={(e) => setPeriodForm({ ...periodForm, endDate: e.target.value })} required />
                    </label>
                    <label style={{ display: "flex", alignItems: "center", gap: 8, fontSize: 13, fontWeight: 600 }}>
                        <input type="checkbox" checked={periodForm.isActive} onChange={(e) => setPeriodForm({ ...periodForm, isActive: e.target.checked })} /> Active period
                    </label>
                    <button type="submit" style={primaryButton} disabled={busyAction === "period"}>{busyAction === "period" ? "Saving..." : "Add period"}</button>
                </form>
                {periods.length > 0 && <div style={{ marginTop: 14, display: "flex", flexWrap: "wrap", gap: 8 }}>
                    {periods.map((period) => <div key={period.id} style={{ display: "flex", gap: 8, alignItems: "center", padding: "6px 9px", borderRadius: 6, background: "#f1f5f9", fontSize: 12 }}>
                        <span>{period.academicYear} · {period.semester} · {period.startDate} → {period.endDate}</span>
                        {period.isActive && <strong style={{ color: "#047857" }}>Active</strong>}
                        <button type="button" onClick={() => handleTogglePeriodActive(period)}
                            disabled={!!busyAction || (!period.isActive && periods.some((item) => item.isActive))}
                            title={!period.isActive && periods.some((item) => item.isActive) ? "Deactivate the active period first" : "Change active period"}
                            style={{ border: 0, color: period.isActive ? "#475569" : "#047857", background: "transparent", cursor: "pointer", fontWeight: 600 }}>
                            {busyAction === `toggle-period-${period.id}` ? "Saving..." : period.isActive ? "Deactivate" : "Activate"}
                        </button>
                        <button type="button" onClick={() => handleDeletePeriod(period)} disabled={!!busyAction} aria-label={`Remove ${period.semester}`} style={{ border: 0, color: "#b91c1c", background: "transparent", cursor: "pointer" }}>×</button>
                    </div>)}
                </div>}
            </section>
        </div>
    );
}
