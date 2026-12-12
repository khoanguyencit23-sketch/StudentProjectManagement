import { useState, useEffect, useCallback } from "react";
import { Link } from "react-router-dom";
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
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState("");
  const [search, setSearch] = useState("");
  const [department, setDepartment] = useState("All Departments");
  const [domain, setDomain] = useState("All Domains");
  const [categories, setCategories] = useState([]);
  const [categoryFilter, setCategoryFilter] = useState([]);
  const [myProposals, setMyProposals] = useState([]);
  const [loadingMyProposals, setLoadingMyProposals] = useState(false);

  const [selectedTopic, setSelectedTopic] = useState(null);
  const [proposalUrl, setProposalUrl] = useState("");
  const [note, setNote] = useState("");
  const [message, setMessage] = useState("");
  const [submitting, setSubmitting] = useState(false);

  // State cho Propose Custom Topic Modal
  const [showProposeModal, setShowProposeModal] = useState(false);
  const [proposalData, setProposalData] = useState(emptyProposalForm);
  const [revisingProposal, setRevisingProposal] = useState(null);
  const [proposalError, setProposalError] = useState("");
  const [proposalSuccess, setProposalSuccess] = useState("");
  const [proposing, setProposing] = useState(false);
  const [supervisors, setSupervisors] = useState([]);
  const [loadingSupervisors, setLoadingSupervisors] = useState(false);

  const fetchTopics = useCallback(async () => {
    setLoading(true);
    setError("");
    try {
      const params = {
        pageSize: 100,
      };
      if (department !== "All Departments") params.major = department;
      if (domain !== "All Domains") params.domain = domain;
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
            category: t.domain || "General",
            categories: Array.isArray(t.categories) ? t.categories : [],
            department: t.major || "Computer Science",
            lecturer: t.supervisorName || "Supervisor not assigned yet",
            currentSlots: t.currentSlots || 0,
            maxSlots: t.maxSlots || 3,
            members: `${t.currentSlots || 0}/${t.maxSlots || 3} Students`,
            deadline: t.createdAt ? new Date(t.createdAt).toLocaleDateString("en-GB") : "Open",
            status: ([2, 5, "OpenForRegistration", "Published", "Open"].includes(t.status)) ? "Open" : "Closed",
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
  }, [department, domain, search, categoryFilter]);

  const loadCategories = useCallback(async () => {
    try {
      const res = await topicApi.getCategories();
      const items = res.data?.data || res.data || [];
      if (Array.isArray(items)) setCategories(items);
    } catch {
      // Category loading is non-blocking; the topic list remains usable.
    }
  }, []);

  const loadMyProposals = useCallback(async () => {
    setLoadingMyProposals(true);
    try {
      const res = await topicApi.getMyStudentProposals();
      const items = res.data?.data || res.data || [];
      setMyProposals(Array.isArray(items) ? items : []);
    } catch {
      setMyProposals([]);
    } finally {
      setLoadingMyProposals(false);
    }
  }, []);

  useEffect(() => {
    fetchTopics();
  }, [fetchTopics]);

  useEffect(() => {
    loadCategories();
    loadMyProposals();
  }, [loadCategories, loadMyProposals]);

  const filteredTopics = topics.filter((topic) => {
    const matchSearch = topic.title
      .toLowerCase()
      .includes(search.toLowerCase()) ||
      topic.description.toLowerCase().includes(search.toLowerCase()) ||
      topic.lecturer.toLowerCase().includes(search.toLowerCase()) ||
      (topic.categories || []).some((category) => category.name.toLowerCase().includes(search.toLowerCase()));

    const matchDepartment =
      department === "All Departments" ||
      topic.department === department;

    const matchDomain =
      domain === "All Domains" ||
      topic.category === domain;

    const matchCategory =
      categoryFilter.length === 0 ||
      (topic.categories || []).some((category) => categoryFilter.includes(category.id));

    return matchSearch && matchDepartment && matchDomain && matchCategory;
  });

  const toggleFilterCategory = (categoryId) => {
    setCategoryFilter((previous) =>
      previous.includes(categoryId)
        ? previous.filter((id) => id !== categoryId)
        : [...previous, categoryId]
    );
  };

  const toggleProposalCategory = (categoryId) => {
    setProposalData((previous) => ({
      ...previous,
      categoryIds: previous.categoryIds.includes(categoryId)
        ? previous.categoryIds.filter((id) => id !== categoryId)
        : [...previous.categoryIds, categoryId],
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
      await topicApi.applyTopic(selectedTopic.id, {
        proposalUrl: trimmedUrl,
      });
      setMessage("Your group application has been submitted successfully!");
      setTimeout(() => {
        handleClose();
        fetchTopics();
      }, 1500);
    } catch (err) {
      const errMsg = err.response?.data?.message || err.message || "Failed to submit application.";
      setMessage(errMsg.includes("group") || errMsg.includes("Group")
        ? `${errMsg} Open My Group to create a group or check your Group Leader role.`
        : errMsg);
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
        if (items.length > 0) {
          setProposalData((prev) => prev.supervisorId ? prev : ({ ...prev, supervisorId: items[0].id }));
        }
      }
    } catch (err) {
      console.error("Failed to load supervisors:", err);
    } finally {
      setLoadingSupervisors(false);
    }
  };

  const handleOpenProposeModal = () => {
    setRevisingProposal(null);
    setProposalData(emptyProposalForm);
    setProposalError("");
    setProposalSuccess("");
    setShowProposeModal(true);
    loadSupervisors();
  };

  const handleOpenRevision = (proposal) => {
    setRevisingProposal(proposal);
    setProposalData({
      title: proposal.title || "",
      description: proposal.description || "",
      major: proposal.major || "Computer Science",
      domain: proposal.domain || "Web Development",
      supervisorId: proposal.supervisorId || "",
      proposalUrl: proposal.proposalUrl || "",
      categoryIds: (proposal.categories || []).map((category) => category.id),
    });
    setProposalError("");
    setProposalSuccess("");
    setShowProposeModal(true);
    loadSupervisors();
  };

  const handleCloseProposeModal = () => {
    setShowProposeModal(false);
    setProposalData(emptyProposalForm);
    setRevisingProposal(null);
    setProposalError("");
    setProposalSuccess("");
  };

  const handleProposalSubmit = async (e) => {
    e.preventDefault();
    setProposalError("");
    setProposalSuccess("");

    if (!proposalData.title.trim()) {
      setProposalError("Please enter a topic title.");
      return;
    }
    if (!proposalData.description.trim()) {
      setProposalError("Please enter a topic description.");
      return;
    }
    if (!proposalData.supervisorId) {
      setProposalError("Please select a supervisor.");
      return;
    }
    if (proposalData.categoryIds.length === 0) {
      setProposalError("Select at least one active category.");
      return;
    }

    const trimmedUrl = proposalData.proposalUrl.trim();
    if (!trimmedUrl) {
      setProposalError("Please enter a valid Proposal URL.");
      return;
    }

    try {
      const url = new URL(trimmedUrl);
      if (!["http:", "https:"].includes(url.protocol)) {
        setProposalError("Please enter a valid HTTP or HTTPS URL.");
        return;
      }
    } catch {
      setProposalError("Please enter a valid Proposal URL (including https://).");
      return;
    }

    setProposing(true);
    try {
      const payload = {
        title: proposalData.title.trim(),
        description: proposalData.description.trim(),
        major: proposalData.major.trim(),
        domain: proposalData.domain.trim(),
        proposalUrl: trimmedUrl,
        categoryIds: proposalData.categoryIds,
      };

      if (revisingProposal) {
        await topicApi.reviseProposal(revisingProposal.id, payload);
        setProposalSuccess("Your revised group proposal has been resubmitted to Academic Staff Affair.");
      } else {
        await topicApi.proposeTopic({ ...payload, supervisorId: proposalData.supervisorId });
        setProposalSuccess("Your group topic proposal has been submitted to Academic Staff Affair for review.");
      }
      await Promise.all([fetchTopics(), loadMyProposals()]);
      setTimeout(() => handleCloseProposeModal(), 1200);
    } catch (err) {
      const errMsg = err.response?.data?.message || err.message || "Failed to submit topic proposal.";
      setProposalError(errMsg.includes("group") || errMsg.includes("Group")
        ? `${errMsg} Open My Group to create a group or confirm you are the Group Leader.`
        : errMsg);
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
          <p style={{ marginTop: 6, fontSize: 13, color: "#64748b" }}>Topic registration and custom proposals are managed by your Student Group Leader. <Link to="/student/group">Manage your group</Link>.</p>
        </div>
        <button
          type="button"
          className="topics-propose-button"
          onClick={handleOpenProposeModal}
        >
          <span>＋</span> Propose Group Topic
        </button>
      </div>

      <section style={{ background: "#fff", border: "1px solid #e2e8f0", borderRadius: 12, padding: 18, marginBottom: 18 }}>
        <h2 style={{ margin: "0 0 12px", fontSize: 18 }}>My Group Topic Proposals</h2>
        {loadingMyProposals ? <p>Loading proposal status…</p> : myProposals.length === 0 ? (
          <p style={{ color: "#64748b", margin: 0 }}>No group proposals found. Only the Group Leader can submit and revise a proposal. <Link to="/student/group">Open My Group</Link>.</p>
        ) : (
          <div style={{ display: "grid", gap: 12 }}>
            {myProposals.map((proposal) => (
              <div key={proposal.id} style={{ borderBottom: "1px solid #e2e8f0", paddingBottom: 10 }}>
                <div style={{ display: "flex", flexWrap: "wrap", alignItems: "center", gap: 8 }}>
                  <strong>{proposal.title}</strong>
                  <span style={{ fontSize: 12, color: proposal.status === 6 ? "#c2410c" : proposal.status === 3 ? "#15803d" : "#1d4ed8" }}>
                    {({ 1: "Pending Academic Staff Affair Review", 3: "Approved / Assigned", 6: "Revision Requested", 7: "Rejected", 8: "Archived" })[proposal.status] || proposal.status}
                  </span>
                  {proposal.proposalUrl && <a href={proposal.proposalUrl} target="_blank" rel="noreferrer" style={{ fontSize: 12 }}>Open proposal</a>}
                  {proposal.status === 6 && (
                    <button type="button" onClick={() => handleOpenRevision(proposal)} style={{ marginLeft: "auto", padding: "6px 12px", border: 0, borderRadius: 6, background: "#4f46e5", color: "white", cursor: "pointer" }}>
                      Revise proposal
                    </button>
                  )}
                </div>
                {proposal.proposalReviewNotes && <p style={{ margin: "6px 0 0", color: "#b45309", fontSize: 13 }}>Academic Staff Affair feedback: {proposal.proposalReviewNotes}</p>}
              </div>
            ))}
          </div>
        )}
      </section>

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

        <select
          value={department}
          onChange={(e) => setDepartment(e.target.value)}
        >
          <option>All Departments</option>
          <option>Computer Science</option>
          <option>Electrical Engineering</option>
          <option>Software Engineering</option>
          <option>Business Administration</option>
        </select>

        <select
          value={domain}
          onChange={(e) => setDomain(e.target.value)}
        >
          <option>All Domains</option>
          <option>Artificial Intelligence</option>
          <option>Web Development</option>
          <option>Internet of Things</option>
          <option>Cloud Computing</option>
          <option>Data Science</option>
        </select>

        <button type="button" className="topics-search-button" onClick={fetchTopics}>
          Search
        </button>
      </div>

      {categories.length > 0 && (
        <div style={{ display: "flex", flexWrap: "wrap", gap: "8px", alignItems: "center", margin: "0 0 16px" }}>
          <span style={{ fontSize: "13px", color: "#64748b", fontWeight: 500 }}>Filter by Category:</span>
          {categories.map((category) => (
            <button
              key={category.id}
              type="button"
              onClick={() => toggleFilterCategory(category.id)}
              aria-pressed={categoryFilter.includes(category.id)}
              style={{
                padding: "4px 12px",
                borderRadius: "20px",
                border: "1.5px solid",
                borderColor: categoryFilter.includes(category.id) ? "#6366f1" : "#cbd5e1",
                background: categoryFilter.includes(category.id) ? "#6366f1" : "#fff",
                color: categoryFilter.includes(category.id) ? "#fff" : "#475569",
                fontSize: "12px",
                cursor: "pointer",
              }}
            >
              {category.name}
            </button>
          ))}
          {categoryFilter.length > 0 && (
            <button type="button" onClick={() => setCategoryFilter([])} style={{ fontSize: "12px", color: "#ef4444", background: "none", border: "none", cursor: "pointer" }}>
              Clear
            </button>
          )}
        </div>
      )}

      {/* Result Count */}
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
                <span className="topic-category">
                  {topic.category}
                </span>
                {(topic.categories || []).length > 0 && (
                  <div style={{ display: "flex", flexWrap: "wrap", gap: "4px" }}>
                    {topic.categories.map((category) => (
                      <span key={category.id} className="topic-category" style={{ background: "#ede9fc", color: "#6d28d9" }}>
                        {category.name}
                      </span>
                    ))}
                  </div>
                )}

                <span className={`topic-status ${topic.status.toLowerCase()}`}>
                  {topic.status}
                </span>
              </div>

              <h3>{topic.title}</h3>

              {topic.description && (
                <p style={{ fontSize: "0.9rem", color: "#64748b", margin: "8px 0 12px", lineHeight: "1.4" }}>
                  {topic.description}
                </p>
              )}

              <div className="topic-details">
                <p>
                  <span>♙</span>
                  {topic.lecturer}
                </p>

                <p>
                  <span>♧</span>
                  {topic.members}
                </p>

                <p>
                  <span>◷</span>
                  Posted: {topic.deadline}
                </p>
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
        <div
          className="apply-modal-overlay"
          onClick={handleClose}
        >
          <div
            className="apply-modal"
            onClick={(e) => e.stopPropagation()}
          >
            <div className="apply-modal-header">
              <div>
                <h2>Apply for Project</h2>
                <p>Submit your application to the supervisor.</p>
              </div>

              <button
                type="button"
                className="apply-modal-close"
                onClick={handleClose}
              >
                &times;
              </button>
            </div>

            <form onSubmit={handleSubmit}>
              <div className="apply-selected-topic">
                <label>Selected Topic</label>
                <h3>{selectedTopic.title}</h3>
                <p>Supervisor: {selectedTopic.lecturer}</p>
              </div>

              <div className="apply-form-group">
                <label htmlFor="proposalUrl">
                  Proposal URL *
                </label>

                <input
                  id="proposalUrl"
                  type="url"
                  placeholder="https://drive.google.com/..."
                  value={proposalUrl}
                  onChange={(e) => setProposalUrl(e.target.value)}
                  required
                />

                <small>
                  Paste your Google Drive link or document link containing your project proposal.
                </small>
              </div>

              <div className="apply-form-group">
                <label htmlFor="applicationNote">
                  Note to Lecturer
                  <span> (Optional)</span>
                </label>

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
                <button
                  type="button"
                  className="apply-cancel-button"
                  onClick={handleClose}
                  disabled={submitting}
                >
                  Cancel
                </button>

                <button
                  type="submit"
                  className="apply-submit-button"
                  disabled={submitting}
                >
                  {submitting ? "Submitting..." : "Submit Application"}
                </button>
              </div>
            </form>
          </div>
        </div>
      )}

      {/* Propose Custom Topic Modal */}
      {showProposeModal && (
        <div
          className="apply-modal-overlay"
          onClick={handleCloseProposeModal}
        >
          <div
            className="apply-modal"
            style={{ maxWidth: "600px" }}
            onClick={(e) => e.stopPropagation()}
          >
            <div className="apply-modal-header">
              <div>
                <h2>{revisingProposal ? "Revise Group Topic Proposal" : "Propose Group Topic"}</h2>
                <p>{revisingProposal ? "Update the proposal based on Academic Staff Affair feedback and resubmit it for review." : "Your group must exist first. Only the Group Leader can submit this proposal; Academic Staff Affair will approve, reject, or request revisions."}</p>
              </div>

              <button
                type="button"
                className="apply-modal-close"
                onClick={handleCloseProposeModal}
              >
                &times;
              </button>
            </div>

            <form onSubmit={handleProposalSubmit}>
              <div className="apply-form-group">
                <label htmlFor="propTitle">Topic Title *</label>
                <input
                  id="propTitle"
                  type="text"
                  placeholder="e.g. AI-powered Healthcare Diagnostic Assistant"
                  value={proposalData.title}
                  onChange={(e) => setProposalData({ ...proposalData, title: e.target.value })}
                  required
                />
              </div>

              <div className="apply-form-group">
                <label htmlFor="propSupervisor">Select Supervisor (Lecturer) *</label>
                <select
                  id="propSupervisor"
                  style={{
                    width: "100%",
                    height: "42px",
                    padding: "0 10px",
                    border: "1px solid #cbd5e1",
                    borderRadius: "6px",
                    background: "#ffffff",
                    fontSize: "13px",
                    color: "#334155"
                  }}
                  value={proposalData.supervisorId}
                  onChange={(e) => setProposalData({ ...proposalData, supervisorId: e.target.value })}
                  required
                >
                  <option value="" disabled>
                    {loadingSupervisors ? "Loading supervisors..." : "-- Choose a Supervisor --"}
                  </option>
                  {supervisors.map((s) => (
                    <option key={s.id} value={s.id}>
                      {s.fullName} ({s.email}) {s.department ? `- ${s.department}` : ""}
                    </option>
                  ))}
                </select>
              </div>

              <div style={{ display: "grid", gridTemplateColumns: "1fr 1fr", gap: "12px" }}>
                <div className="apply-form-group">
                  <label htmlFor="propMajor">Major / Department *</label>
                  <select
                    id="propMajor"
                    style={{
                      width: "100%",
                      height: "42px",
                      padding: "0 10px",
                      border: "1px solid #cbd5e1",
                      borderRadius: "6px",
                      background: "#ffffff",
                      fontSize: "13px",
                      color: "#334155"
                    }}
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
                  <label htmlFor="propDomain">Domain *</label>
                  <select
                    id="propDomain"
                    style={{
                      width: "100%",
                      height: "42px",
                      padding: "0 10px",
                      border: "1px solid #cbd5e1",
                      borderRadius: "6px",
                      background: "#ffffff",
                      fontSize: "13px",
                      color: "#334155"
                    }}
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

              <div className="apply-form-group">
                <label>Categories</label>
                {categories.length === 0 ? (
                  <p style={{ color: "#64748b", fontSize: "13px" }}>No categories available.</p>
                ) : (
                  <div style={{ display: "flex", flexWrap: "wrap", gap: "8px", marginTop: "6px" }}>
                    {categories.map((category) => (
                      <label key={category.id} style={{
                        display: "flex",
                        alignItems: "center",
                        gap: "6px",
                        padding: "5px 12px",
                        borderRadius: "20px",
                        border: "1.5px solid",
                        borderColor: proposalData.categoryIds.includes(category.id) ? "#6366f1" : "#cbd5e1",
                        background: proposalData.categoryIds.includes(category.id) ? "#ede9fc" : "#f8fafc",
                        cursor: "pointer",
                        fontSize: "13px",
                        color: proposalData.categoryIds.includes(category.id) ? "#4f46e5" : "#475569",
                        userSelect: "none",
                      }}>
                        <input
                          type="checkbox"
                          checked={proposalData.categoryIds.includes(category.id)}
                          onChange={() => toggleProposalCategory(category.id)}
                        />
                        {category.name}
                      </label>
                    ))}
                  </div>
                )}
              </div>

              <div className="apply-form-group">
                <label htmlFor="propDesc">Topic Description *</label>
                <textarea
                  id="propDesc"
                  rows="4"
                  placeholder="Describe your project goals, scope, and key technologies..."
                  value={proposalData.description}
                  onChange={(e) => setProposalData({ ...proposalData, description: e.target.value })}
                  required
                />
              </div>

              <div className="apply-form-group">
                <label htmlFor="propUrl">Proposal URL (Google Drive / Doc link) *</label>
                <input
                  id="propUrl"
                  type="url"
                  placeholder="https://drive.google.com/..."
                  value={proposalData.proposalUrl}
                  onChange={(e) => setProposalData({ ...proposalData, proposalUrl: e.target.value })}
                  required
                />
                <small>Paste the link to your proposal document for the lecturer to review.</small>
              </div>

              {proposalError && (
                <p className="apply-message" style={{ color: "red", marginTop: "10px" }}>
                  {proposalError}
                </p>
              )}
              {proposalSuccess && (
                <p className="apply-message" style={{ color: "green", marginTop: "10px" }}>
                  {proposalSuccess}
                </p>
              )}

              <div className="apply-modal-actions">
                <button
                  type="button"
                  className="apply-cancel-button"
                  onClick={handleCloseProposeModal}
                  disabled={proposing}
                >
                  Cancel
                </button>

                <button
                  type="submit"
                  className="apply-submit-button"
                  style={{ background: "#2563eb", borderColor: "#2563eb" }}
                  disabled={proposing}
                >
                  {proposing ? "Submitting Proposal..." : revisingProposal ? "Resubmit Proposal" : "Submit Proposal"}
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
