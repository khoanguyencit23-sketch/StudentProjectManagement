import { useState, useEffect, useCallback } from "react";
import { topicApi } from "../../../services/api";
import "./topics.css";

const emptyProposalForm = {
  title: "",
  description: "",
  major: "Computer Science",
  domain: "Web Development",
  supervisorId: "",
  proposalUrl: "",
  categoryIds: [],
};

function Topics() {
  const [topics, setTopics] = useState([]);
  const [categories, setCategories] = useState([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState("");
  const [search, setSearch] = useState("");
  const [department, setDepartment] = useState("All Departments");
  const [categoryFilter, setCategoryFilter] = useState([]);

  const [selectedTopic, setSelectedTopic] = useState(null);
  const [proposalUrl, setProposalUrl] = useState("");
  const [note, setNote] = useState("");
  const [message, setMessage] = useState("");
  const [submitting, setSubmitting] = useState(false);

  // State cho Propose Custom Topic Modal
  const [showProposeModal, setShowProposeModal] = useState(false);
  const [proposalData, setProposalData] = useState(emptyProposalForm);
  const [proposalError, setProposalError] = useState("");
  const [proposalSuccess, setProposalSuccess] = useState("");
  const [proposing, setProposing] = useState(false);
  const [supervisors, setSupervisors] = useState([]);
  const [loadingSupervisors, setLoadingSupervisors] = useState(false);

  const fetchTopics = useCallback(async () => {
    setLoading(true);
    setError("");
    try {
      const params = { pageSize: 100 };
      if (department !== "All Departments") params.major = department;
      if (search.trim()) params.keyword = search.trim();
      if (categoryFilter.length > 0) params.categoryIds = categoryFilter;

      const response = await topicApi.getTopics(params);
      const items = response.data?.data?.items || response.data?.items || response.data || [];
      if (Array.isArray(items)) {
        setTopics(
          items.map((t) => ({
            id: t.id,
            title: t.title,
            description: t.description || "",
            categories: t.categories || [],
            department: t.major || "Computer Science",
            lecturer: t.supervisorName || "Assigned Lecturer",
            currentSlots: t.currentSlots || 0,
            maxSlots: t.maxSlots || 3,
            members: `${t.currentSlots || 0}/${t.maxSlots || 3} Students`,
            deadline: t.createdAt ? new Date(t.createdAt).toLocaleDateString("en-GB") : "Open",
            status: (t.status === 2 || t.status === "OpenForRegistration" || t.status === "Open") ? "Open" : "Closed",
            rawStatus: t.status,
          }))
        );
      } else {
        setTopics([]);
      }
    } catch (err) {
      setError(err.response?.data?.message || err.message || "Unable to fetch topics from Backend.");
      setTopics([]);
    } finally {
      setLoading(false);
    }
  }, [department, search, categoryFilter]);

  const loadCategories = useCallback(async () => {
    try {
      const res = await topicApi.getCategories();
      const items = res.data?.data || res.data || [];
      if (Array.isArray(items)) setCategories(items);
    } catch {
      // silent
    }
  }, []);

  useEffect(() => { fetchTopics(); }, [fetchTopics]);
  useEffect(() => { loadCategories(); }, [loadCategories]);

  const filteredTopics = topics.filter((topic) => {
    const matchSearch =
      topic.title.toLowerCase().includes(search.toLowerCase()) ||
      topic.description.toLowerCase().includes(search.toLowerCase()) ||
      topic.lecturer.toLowerCase().includes(search.toLowerCase());
    const matchDepartment = department === "All Departments" || topic.department === department;
    return matchSearch && matchDepartment;
  });

  const toggleFilterCategory = (catId) => {
    setCategoryFilter((prev) =>
      prev.includes(catId) ? prev.filter((id) => id !== catId) : [...prev, catId]
    );
  };

  const toggleProposalCategory = (catId) => {
    setProposalData((prev) => ({
      ...prev,
      categoryIds: prev.categoryIds.includes(catId)
        ? prev.categoryIds.filter((id) => id !== catId)
        : [...prev.categoryIds, catId],
    }));
  };

  const handleApply = (topic) => {
    setSelectedTopic(topic);
    setProposalUrl("");
    setNote("");
    setMessage("");
  };

  const handleClose = () => {
    setSelectedTopic(null);
    setProposalUrl("");
    setNote("");
    setMessage("");
  };

  const handleSubmit = async (e) => {
    e.preventDefault();
    const trimmedUrl = proposalUrl.trim();
    if (!trimmedUrl) {
      setMessage("Please enter a valid Proposal URL (e.g. Google Drive link).");
      return;
    }
    try {
      const url = new URL(trimmedUrl);
      if (!["http:", "https:"].includes(url.protocol)) {
        setMessage("Please enter a valid HTTP or HTTPS URL.");
        return;
      }
    } catch {
      setMessage("Please enter a valid Proposal URL (including https://).");
      return;
    }
    setSubmitting(true);
    setMessage("");
    try {
      await topicApi.applyTopic(selectedTopic.id, { proposalUrl: trimmedUrl });
      setMessage("Your application has been submitted successfully to the lecturer!");
      setTimeout(() => {
        handleClose();
        fetchTopics();
      }, 1500);
    } catch (err) {
      setMessage(err.response?.data?.message || err.message || "Failed to submit application.");
    } finally {
      setSubmitting(false);
    }
  };

  const loadSupervisors = async () => {
    setLoadingSupervisors(true);
    try {
      const res = await topicApi.getSupervisors();
      const items = res.data?.data || res.data || [];
      if (Array.isArray(items)) {
        setSupervisors(items);
        if (items.length > 0 && !proposalData.supervisorId) {
          setProposalData((prev) => ({ ...prev, supervisorId: items[0].id }));
        }
      }
    } catch (err) {
      console.error("Failed to load supervisors:", err);
    } finally {
      setLoadingSupervisors(false);
    }
  };

  const handleOpenProposeModal = () => {
    setProposalData(emptyProposalForm);
    setProposalError("");
    setProposalSuccess("");
    setShowProposeModal(true);
    loadSupervisors();
  };

  const handleCloseProposeModal = () => {
    setShowProposeModal(false);
    setProposalData(emptyProposalForm);
    setProposalError("");
    setProposalSuccess("");
  };

  const handleProposalSubmit = async (e) => {
    e.preventDefault();
    setProposalError("");
    setProposalSuccess("");
    if (!proposalData.title.trim()) { setProposalError("Please enter a topic title."); return; }
    if (!proposalData.description.trim()) { setProposalError("Please enter a topic description."); return; }
    if (!proposalData.supervisorId) { setProposalError("Please select a supervisor."); return; }
    const trimmedUrl = proposalData.proposalUrl.trim();
    if (!trimmedUrl) { setProposalError("Please enter a valid Proposal URL."); return; }
    try {
      const url = new URL(trimmedUrl);
      if (!["http:", "https:"].includes(url.protocol)) { setProposalError("Please enter a valid HTTP or HTTPS URL."); return; }
    } catch { setProposalError("Please enter a valid Proposal URL (including https://)."); return; }

    setProposing(true);
    try {
      await topicApi.proposeTopic({
        title: proposalData.title.trim(),
        description: proposalData.description.trim(),
        major: proposalData.major.trim(),
        domain: proposalData.domain.trim(),
        supervisorId: proposalData.supervisorId,
        proposalUrl: trimmedUrl,
        categoryIds: proposalData.categoryIds,
      });
      setProposalSuccess("Your topic proposal has been submitted successfully to the selected supervisor!");
      setTimeout(() => {
        handleCloseProposeModal();
        fetchTopics();
      }, 1500);
    } catch (err) {
      setProposalError(err.response?.data?.message || err.message || "Failed to submit topic proposal.");
    } finally {
      setProposing(false);
    }
  };

  return (
    <div className="topics-page">
      {/* Page Heading */}
      <div className="topics-heading">
        <div>
          <h1>Browse Capstone Topics</h1>
          <p>Find the perfect topic for your graduation project.</p>
        </div>
        <button type="button" className="topics-propose-button" onClick={handleOpenProposeModal}>
          <span>＋</span> Propose Custom Topic
        </button>
      </div>

      {/* Search and Filters */}
      <div className="topics-toolbar">
        <div className="topics-search">
          <span>⌕</span>
          <input
            type="text"
            placeholder="Search topics..."
            value={search}
            onChange={(e) => setSearch(e.target.value)}
            onKeyDown={(e) => e.key === "Enter" && fetchTopics()}
          />
        </div>
        <select value={department} onChange={(e) => setDepartment(e.target.value)}>
          <option>All Departments</option>
          <option>Computer Science</option>
          <option>Electrical Engineering</option>
          <option>Software Engineering</option>
          <option>Business Administration</option>
        </select>
        <button type="button" className="topics-search-button" onClick={fetchTopics}>Search</button>
      </div>

      {/* Category multi-filter pills */}
      {categories.length > 0 && (
        <div style={{ padding: "0 0 12px", display: "flex", flexWrap: "wrap", gap: "8px", alignItems: "center" }}>
          <span style={{ fontSize: "13px", color: "#64748b", fontWeight: 500 }}>Filter by Category:</span>
          {categories.map((cat) => (
            <button
              key={cat.id}
              type="button"
              onClick={() => toggleFilterCategory(cat.id)}
              style={{
                padding: "4px 14px",
                borderRadius: "20px",
                border: "1.5px solid",
                borderColor: categoryFilter.includes(cat.id) ? "#6366f1" : "#cbd5e1",
                background: categoryFilter.includes(cat.id) ? "#6366f1" : "#fff",
                color: categoryFilter.includes(cat.id) ? "#fff" : "#475569",
                fontSize: "12px",
                cursor: "pointer",
                transition: "all 0.15s",
              }}
            >
              {cat.name}
            </button>
          ))}
          {categoryFilter.length > 0 && (
            <button
              type="button"
              onClick={() => setCategoryFilter([])}
              style={{ fontSize: "12px", color: "#ef4444", background: "none", border: "none", cursor: "pointer" }}
            >
              Clear
            </button>
          )}
        </div>
      )}

      {error && (
        <div style={{ padding: "10px 14px", background: "#fee2e2", color: "#b91c1c", borderRadius: "8px", margin: "15px 0" }}>
          {error}
        </div>
      )}

      <div className="topics-result-heading">
        <h2>Available Topics</h2>
        <span>{loading ? "Loading..." : `${filteredTopics.length} topics found`}</span>
      </div>

      {/* Topics Grid */}
      <div className="topics-grid">
        {loading ? (
          <div className="topics-empty"><p>Loading topics from backend...</p></div>
        ) : filteredTopics.length > 0 ? (
          filteredTopics.map((topic) => (
            <div className="topic-card" key={topic.id}>
              <div className="topic-card-header">
                <div style={{ display: "flex", flexWrap: "wrap", gap: "4px", flex: 1 }}>
                  {topic.categories.length > 0 ? topic.categories.map((cat) => (
                    <span key={cat.id} className="topic-category" style={{ background: "#ede9fe", color: "#6d28d9" }}>
                      {cat.name}
                    </span>
                  )) : <span className="topic-category">General</span>}
                </div>
                <span className={`topic-status ${topic.status.toLowerCase()}`}>{topic.status}</span>
              </div>

              <h3>{topic.title}</h3>

              {topic.description && (
                <p style={{ fontSize: "0.9rem", color: "#64748b", margin: "8px 0 12px", lineHeight: "1.4" }}>
                  {topic.description}
                </p>
              )}

              <div className="topic-details">
                <p><span>♙</span>{topic.lecturer}</p>
                <p><span>♧</span>{topic.members}</p>
                <p><span>◷</span>Posted: {topic.deadline}</p>
              </div>

              <div className="topic-card-footer">
                <button
                  type="button"
                  className="topic-apply-button"
                  onClick={() => handleApply(topic)}
                  disabled={topic.status !== "Open" || topic.currentSlots >= topic.maxSlots}
                >
                  {topic.currentSlots >= topic.maxSlots ? "Full" : "Apply"}
                </button>
              </div>
            </div>
          ))
        ) : (
          <div className="topics-empty">
            <h3>No topics found</h3>
            <p>Try another keyword or change your filters.</p>
          </div>
        )}
      </div>

      {/* Apply Modal */}
      {selectedTopic && (
        <div className="apply-modal-overlay" onClick={handleClose}>
          <div className="apply-modal" onClick={(e) => e.stopPropagation()}>
            <div className="apply-modal-header">
              <div>
                <h2>Apply for Project</h2>
                <p>Submit your application to the supervisor.</p>
              </div>
              <button type="button" className="apply-modal-close" onClick={handleClose}>&times;</button>
            </div>
            <form onSubmit={handleSubmit}>
              <div className="apply-selected-topic">
                <label>Selected Topic</label>
                <h3>{selectedTopic.title}</h3>
                <p>Supervisor: {selectedTopic.lecturer}</p>
              </div>
              <div className="apply-form-group">
                <label htmlFor="proposalUrl">Proposal URL *</label>
                <input
                  id="proposalUrl"
                  type="url"
                  placeholder="https://drive.google.com/..."
                  value={proposalUrl}
                  onChange={(e) => setProposalUrl(e.target.value)}
                  required
                />
                <small>Paste your Google Drive link or document link containing your project proposal.</small>
              </div>
              <div className="apply-form-group">
                <label htmlFor="applicationNote">Note to Lecturer <span>(Optional)</span></label>
                <textarea
                  id="applicationNote"
                  rows="4"
                  placeholder="Introduce yourself or leave a message to the supervisor..."
                  value={note}
                  onChange={(e) => setNote(e.target.value)}
                />
              </div>
              {message && (
                <p className="apply-message" style={{ color: message.includes("successfully") ? "green" : "red" }}>
                  {message}
                </p>
              )}
              <div className="apply-modal-actions">
                <button type="button" className="apply-cancel-button" onClick={handleClose} disabled={submitting}>Cancel</button>
                <button type="submit" className="apply-submit-button" disabled={submitting}>
                  {submitting ? "Submitting..." : "Submit Application"}
                </button>
              </div>
            </form>
          </div>
        </div>
      )}

      {/* Propose Topic Modal */}
      {showProposeModal && (
        <div className="apply-modal-overlay" onClick={handleCloseProposeModal}>
          <div className="apply-modal" style={{ maxWidth: "620px" }} onClick={(e) => e.stopPropagation()}>
            <div className="apply-modal-header">
              <div>
                <h2>Propose Custom Topic</h2>
                <p>Submit your own research topic to a supervisor.</p>
              </div>
              <button type="button" className="apply-modal-close" onClick={handleCloseProposeModal}>&times;</button>
            </div>

            <form onSubmit={handleProposalSubmit}>
              <div className="apply-form-group">
                <label>Topic Title *</label>
                <input
                  type="text"
                  placeholder="Enter your proposed topic title"
                  value={proposalData.title}
                  onChange={(e) => setProposalData({ ...proposalData, title: e.target.value })}
                  required
                />
              </div>

              <div className="apply-form-group">
                <label>Supervisor *</label>
                <select
                  value={proposalData.supervisorId}
                  onChange={(e) => setProposalData({ ...proposalData, supervisorId: e.target.value })}
                  disabled={loadingSupervisors}
                >
                  {loadingSupervisors ? (
                    <option>Loading supervisors...</option>
                  ) : (
                    supervisors.map((s) => (
                      <option key={s.id} value={s.id}>
                        {s.fullName} ({s.email}) {s.department ? `- ${s.department}` : ""}
                      </option>
                    ))
                  )}
                </select>
              </div>

              <div style={{ display: "grid", gridTemplateColumns: "1fr 1fr", gap: "12px" }}>
                <div className="apply-form-group">
                  <label>Major / Department *</label>
                  <select
                    style={{ width: "100%", height: "42px", padding: "0 10px", border: "1px solid #cbd5e1", borderRadius: "6px", background: "#ffffff", fontSize: "13px", color: "#334155" }}
                    value={proposalData.major}
                    onChange={(e) => setProposalData({ ...proposalData, major: e.target.value })}
                  >
                    <option>Computer Science</option>
                    <option>Electrical Engineering</option>
                    <option>Software Engineering</option>
                    <option>Business Administration</option>
                  </select>
                </div>
                <div className="apply-form-group">
                  <label>Domain *</label>
                  <select
                    style={{ width: "100%", height: "42px", padding: "0 10px", border: "1px solid #cbd5e1", borderRadius: "6px", background: "#ffffff", fontSize: "13px", color: "#334155" }}
                    value={proposalData.domain}
                    onChange={(e) => setProposalData({ ...proposalData, domain: e.target.value })}
                  >
                    <option>Web Development</option>
                    <option>Artificial Intelligence</option>
                    <option>Internet of Things</option>
                    <option>Cloud Computing</option>
                    <option>Data Science</option>
                    <option>Cyber Security</option>
                  </select>
                </div>
              </div>

              {/* Categories checkboxes for proposal */}
              {categories.length > 0 && (
                <div className="apply-form-group">
                  <label>Categories</label>
                  <div style={{ display: "flex", flexWrap: "wrap", gap: "8px", marginTop: "6px" }}>
                    {categories.map((cat) => (
                      <label key={cat.id} style={{
                        display: "flex",
                        alignItems: "center",
                        gap: "6px",
                        padding: "5px 12px",
                        borderRadius: "20px",
                        border: "1.5px solid",
                        borderColor: proposalData.categoryIds.includes(cat.id) ? "#6366f1" : "#cbd5e1",
                        background: proposalData.categoryIds.includes(cat.id) ? "#ede9fe" : "#f8fafc",
                        cursor: "pointer",
                        fontSize: "13px",
                        color: proposalData.categoryIds.includes(cat.id) ? "#4f46e5" : "#475569",
                        userSelect: "none",
                      }}>
                        <input
                          type="checkbox"
                          checked={proposalData.categoryIds.includes(cat.id)}
                          onChange={() => toggleProposalCategory(cat.id)}
                          style={{ display: "none" }}
                        />
                        {proposalData.categoryIds.includes(cat.id) ? "✓ " : ""}{cat.name}
                      </label>
                    ))}
                  </div>
                </div>
              )}

              <div className="apply-form-group">
                <label>Topic Description *</label>
                <textarea
                  rows="4"
                  placeholder="Describe your project goals, scope, and key technologies..."
                  value={proposalData.description}
                  onChange={(e) => setProposalData({ ...proposalData, description: e.target.value })}
                  required
                />
              </div>

              <div className="apply-form-group">
                <label>Proposal URL (Google Drive / Doc link) *</label>
                <input
                  type="url"
                  placeholder="https://drive.google.com/..."
                  value={proposalData.proposalUrl}
                  onChange={(e) => setProposalData({ ...proposalData, proposalUrl: e.target.value })}
                  required
                />
                <small>Paste the link to your proposal document for the lecturer to review.</small>
              </div>

              {proposalError && <p className="apply-message" style={{ color: "red", marginTop: "10px" }}>{proposalError}</p>}
              {proposalSuccess && <p className="apply-message" style={{ color: "green", marginTop: "10px" }}>{proposalSuccess}</p>}

              <div className="apply-modal-actions">
                <button type="button" className="apply-cancel-button" onClick={handleCloseProposeModal} disabled={proposing}>Cancel</button>
                <button type="submit" className="apply-submit-button" style={{ background: "#2563eb", borderColor: "#2563eb" }} disabled={proposing}>
                  {proposing ? "Submitting Proposal..." : "Submit Proposal"}
                </button>
              </div>
            </form>
          </div>
        </div>
      )}
    </div>
  );
}

export default Topics;
