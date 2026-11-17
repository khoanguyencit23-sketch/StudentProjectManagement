
import { useState } from "react";
import "./topics.css";

const topicsData = [
  {
    id: 1,
    title: "AI-based Student Recommendation System",
    category: "Artificial Intelligence",
    department: "Computer Science",
    lecturer: "Dr. Nguyen Thi B",
    members: "2–3 Students",
    deadline: "15/12/2026",
    status: "Open",
  },
  {
    id: 2,
    title: "E-commerce Platform",
    category: "Web Development",
    department: "Computer Science",
    lecturer: "Dr. Tran Van C",
    members: "3–4 Students",
    deadline: "20/12/2026",
    status: "Open",
  },
  {
    id: 3,
    title: "Smart Home IoT System",
    category: "Internet of Things",
    department: "Electrical Engineering",
    lecturer: "Dr. Pham Van K",
    members: "2–3 Students",
    deadline: "10/01/2027",
    status: "Open",
  },
  {
    id: 4,
    title: "Cloud-based Learning Management System",
    category: "Cloud Computing",
    department: "Computer Science",
    lecturer: "Dr. Le Thi N",
    members: "3–4 Students",
    deadline: "15/01/2027",
    status: "Open",
  },
];

function Topics() {
  const [search, setSearch] = useState("");
  const [department, setDepartment] = useState("All Departments");
  const [domain, setDomain] = useState("All Domains");

  const [selectedTopic, setSelectedTopic] = useState(null);
  const [proposalUrl, setProposalUrl] = useState("");
  const [note, setNote] = useState("");
  const [message, setMessage] = useState("");

  const filteredTopics = topicsData.filter((topic) => {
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

  const handleSubmit = (e) => {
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

    // Temporary frontend submission
    const applicationData = {
      topicId: selectedTopic.id,
      topicTitle: selectedTopic.title,
      lecturer: selectedTopic.lecturer,
      proposalUrl: proposalUrl.trim(),
      note: note.trim(),
    };

    console.log("Application submitted:", applicationData);

    setMessage("Your application has been submitted successfully!");

    setTimeout(() => {
      handleClose();
    }, 1500);
  };

  return (
    <div className="topics-page">

      {/* Page Heading */}
      <div className="topics-heading">
        <div>
          <h1>Browse Capstone Topics</h1>
          <p>
            Find the perfect topic for your graduation project.
          </p>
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
          />
        </div>

        <select
          value={department}
          onChange={(e) => setDepartment(e.target.value)}
        >
          <option>All Departments</option>
          <option>Computer Science</option>
          <option>Electrical Engineering</option>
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

        <button type="button" className="topics-search-button">
          Search
        </button>

      </div>

      {/* Result Count */}
      <div className="topics-result-heading">
        <h2>Available Topics</h2>
        <span>{filteredTopics.length} topics found</span>
      </div>

      {/* Topics Grid */}
      <div className="topics-grid">

        {filteredTopics.length > 0 ? (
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
                <p>
                  Submit your application to the lecturer.
                </p>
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

              {/* Selected Topic */}
              <div className="apply-selected-topic">
                <label>Selected Topic</label>
                <h3>{selectedTopic.title}</h3>
                <p>{selectedTopic.lecturer}</p>
              </div>

              {/* Proposal URL */}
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

              {/* Note */}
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

              {/* Message */}
              {message && (
                <p className="apply-message">
                  {message}
                </p>
              )}

              {/* Actions */}
              <div className="apply-modal-actions">

                <button
                  type="button"
                  className="apply-cancel-button"
                  onClick={handleClose}
                >
                  Cancel
                </button>

                <button
                  type="submit"
                  className="apply-submit-button"
                >
                  Submit Application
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
