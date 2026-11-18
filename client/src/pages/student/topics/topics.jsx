import { useState, useEffect } from "react";
import { topicApi } from "../../../services/api";
import "./topics.css";

function Topics() {
  const [topics, setTopics] = useState([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState("");
  const [search, setSearch] = useState("");
  const [department, setDepartment] = useState("All Departments");
  const [domain, setDomain] = useState("All Domains");

  const [selectedTopic, setSelectedTopic] = useState(null);
  const [proposalUrl, setProposalUrl] = useState("");
  const [note, setNote] = useState("");
  const [message, setMessage] = useState("");
  const [submitting, setSubmitting] = useState(false);

  const fetchTopics = async () => {
    setLoading(true);
    setError("");
    try {
      const params = {};
      if (department !== "All Departments") params.major = department;
      if (domain !== "All Domains") params.domain = domain;
      if (search.trim()) params.keyword = search.trim();

      const response = await topicApi.getTopics(params);
      const items = response.data?.data?.items || response.data?.items || response.data || [];
      if (Array.isArray(items)) {
        setTopics(
          items.map((t) => ({
            id: t.id,
            title: t.title,
            description: t.description,
            category: t.domain || "General",
            department: t.major || "Computer Science",
            lecturer: t.supervisorName || "Assigned Lecturer",
            members: `${t.currentSlots}/${t.maxSlots} Students`,
            deadline: t.createdAt ? new Date(t.createdAt).toLocaleDateString() : "Open",
            status: t.status === 0 || t.status === "OpenForRegistration" ? "Open" : "Closed",
          }))
        );
      } else {
        setTopics([]);
      }
    } catch (err) {
      setError(err.response?.data?.message || "Unable to fetch topics from Backend.");
      setTopics([]);
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    fetchTopics();
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [department, domain]);

  const filteredTopics = topics.filter((topic) => {
    const matchSearch = topic.title
      .toLowerCase()
      .includes(search.toLowerCase());

    const matchDepartment =
      department === "All Departments" ||
      topic.department === department;

    const matchDomain =
      domain === "All Domains" ||
      topic.category === domain;

    return matchSearch && matchDepartment && matchDomain;
  });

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

    if (proposalUrl.trim()) {
      try {
        const url = new URL(proposalUrl);
        if (!["http:", "https:"].includes(url.protocol)) {
          setMessage("Please enter a valid HTTP or HTTPS URL.");
          return;
        }
      } catch {
        setMessage("Please enter a valid Proposal URL.");
        return;
      }
    }

    setSubmitting(true);
    setMessage("");

    try {
      await topicApi.applyTopic(selectedTopic.id, {
        proposalUrl: proposalUrl.trim() || "https://example.com/proposal",
      });
      setMessage("Your application has been submitted successfully to the lecturer!");
      setTimeout(() => {
        handleClose();
      }, 1500);
    } catch (err) {
      const errMsg = err.response?.data?.message || err.message || "Failed to submit application.";
      setMessage(errMsg);
    } finally {
      setSubmitting(false);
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

        <select
          value={department}
          onChange={(e) => setDepartment(e.target.value)}
        >
          <option>All Departments</option>
          <option>Computer Science</option>
          <option>Electrical Engineering</option>
          <option>Software Engineering</option>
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
        </select>

        <button type="button" className="topics-search-button" onClick={fetchTopics}>
          Search
        </button>
      </div>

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

                <span className="topic-status">
                  {topic.status}
                </span>
              </div>

              <h3>{topic.title}</h3>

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
                  Due: {topic.deadline}
                </p>
              </div>

              <div className="topic-card-footer">
                <button
                  type="button"
                  className="topic-apply-button"
                  onClick={() => handleApply(topic)}
                >
                  Apply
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
                <p>Submit your application to the lecturer.</p>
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
                <p>{selectedTopic.lecturer}</p>
              </div>

              <div className="apply-form-group">
                <label htmlFor="proposalUrl">
                  Proposal URL
                  <span> (Optional)</span>
                </label>

                <input
                  id="proposalUrl"
                  type="url"
                  placeholder="https://drive.google.com/..."
                  value={proposalUrl}
                  onChange={(e) => setProposalUrl(e.target.value)}
                />

                <small>
                  Paste your Google Drive link containing your project proposal.
                </small>
              </div>

              <div className="apply-form-group">
                <label htmlFor="applicationNote">
                  Note to Lecturer
                  <span> (Optional)</span>
                </label>

                <textarea
                  id="applicationNote"
                  rows="5"
                  placeholder="Write a message to your lecturer..."
                  value={note}
                  onChange={(e) => setNote(e.target.value)}
                />
              </div>

              {message && (
                <p className="apply-message" style={{ color: message.includes("success") ? "green" : "red" }}>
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
    </div>
  );
}

export default Topics;
