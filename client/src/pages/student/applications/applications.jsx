<<<<<<< HEAD
import { useState, useEffect } from "react";
import { topicApi } from "../../../services/api";
import "./applications.css";

function Applications() {
    const [applications, setApplications] = useState([]);
    const [loading, setLoading] = useState(true);
    const [error, setError] = useState("");
    const [activeFilter, setActiveFilter] = useState("All");

    const loadApplications = async () => {
        setLoading(true);
        setError("");
        try {
            const res = await topicApi.getMyApplications();
            const items = res.data?.data || res.data || [];
            if (Array.isArray(items)) {
                setApplications(
                    items.map((app) => ({
                        id: app.id,
                        title: app.topicTitle,
                        lecturer: "Supervisor",
                        department: "Computer Science",
                        date: app.createdAt ? new Date(app.createdAt).toLocaleDateString() : "N/A",
                        status: app.status === 1 || app.status === "Approved" ? "Approved"
                              : app.status === 2 || app.status === "Rejected" ? "Rejected" : "Pending",
                        reviewNotes: app.reviewNotes
                    }))
                );
            } else {
                setApplications([]);
            }
        } catch (err) {
            setError(err.response?.data?.message || "Failed to load applications.");
            setApplications([]);
        } finally {
            setLoading(false);
        }
    };

    useEffect(() => {
        loadApplications();
    }, []);

    const filteredApplications = applications.filter((application) => {
=======

import { useState } from "react";
import "./applications.css";

const applicationData = [
    {
        id: 1,
        title: "AI-based Student Recommendation System",
        lecturer: "Dr. Nguyen Thi B",
        department: "Computer Science",
        date: "10/11/2026",
        status: "Pending"
    },
    {
        id: 2,
        title: "E-commerce Platform",
        lecturer: "Dr. Tran Van C",
        department: "Computer Science",
        date: "08/11/2026",
        status: "Approved"
    },
    {
        id: 3,
        title: "Smart Home IoT System",
        lecturer: "Dr. Pham Van K",
        department: "Electrical Engineering",
        date: "05/11/2026",
        status: "Rejected"
    }
];

function Applications() {
    const [activeFilter, setActiveFilter] = useState("All");

    const filteredApplications = applicationData.filter((application) => {
>>>>>>> afe8e1ea225358afa79b48ab017aa68fe5c97ce9
        return activeFilter === "All" || application.status === activeFilter;
    });

    return (
        <div className="applications-page">
            <div className="applications-header">
                <div>
                    <h1>My Applications</h1>
                    <p>Track and manage your project topic applications.</p>
                </div>
            </div>

<<<<<<< HEAD
            {error && (
                <div style={{ padding: "10px 14px", background: "#fee2e2", color: "#b91c1c", borderRadius: "8px", marginBottom: "15px" }}>
                    {error}
                </div>
            )}

            <div className="application-stats">
                <div className="application-stat-card">
                    <span>Total Applications</span>
                    <h2>{loading ? "..." : applications.length}</h2>
=======
            <div className="application-stats">
                <div className="application-stat-card">
                    <span>Total Applications</span>
                    <h2>{applicationData.length}</h2>
>>>>>>> afe8e1ea225358afa79b48ab017aa68fe5c97ce9
                </div>

                <div className="application-stat-card">
                    <span>Pending</span>
<<<<<<< HEAD
                    <h2>{applications.filter(a => a.status === "Pending").length}</h2>
=======
                    <h2>{applicationData.filter(a => a.status === "Pending").length}</h2>
>>>>>>> afe8e1ea225358afa79b48ab017aa68fe5c97ce9
                </div>

                <div className="application-stat-card">
                    <span>Approved</span>
<<<<<<< HEAD
                    <h2>{applications.filter(a => a.status === "Approved").length}</h2>
=======
                    <h2>{applicationData.filter(a => a.status === "Approved").length}</h2>
>>>>>>> afe8e1ea225358afa79b48ab017aa68fe5c97ce9
                </div>

                <div className="application-stat-card">
                    <span>Rejected</span>
<<<<<<< HEAD
                    <h2>{applications.filter(a => a.status === "Rejected").length}</h2>
                </div>
            </div>

            <div className="application-table-card">
                <div className="application-toolbar">
=======
                    <h2>{applicationData.filter(a => a.status === "Rejected").length}</h2>
                </div>
            </div>

            <div className="applications-content">
                <div className="applications-toolbar">
>>>>>>> afe8e1ea225358afa79b48ab017aa68fe5c97ce9
                    <h2>Application History</h2>

                    <div className="application-filters">
                        {["All", "Pending", "Approved", "Rejected"].map((filter) => (
                            <button
                                key={filter}
                                className={activeFilter === filter ? "active" : ""}
                                onClick={() => setActiveFilter(filter)}
                            >
                                {filter}
                            </button>
                        ))}
                    </div>
                </div>

<<<<<<< HEAD
                <div className="application-table-wrapper">
                    <table className="application-table">
                        <thead>
                            <tr>
                                <th>Topic Title</th>
                                <th>Department</th>
                                <th>Submitted Date</th>
                                <th>Status</th>
                            </tr>
                        </thead>

                        <tbody>
                            {loading ? (
                                <tr>
                                    <td colSpan="4" style={{ textAlign: "center", padding: "20px" }}>
                                        Loading applications from backend...
                                    </td>
                                </tr>
                            ) : filteredApplications.length > 0 ? (
                                filteredApplications.map((application) => (
                                    <tr key={application.id}>
                                        <td>
                                            <strong>{application.title}</strong>
                                            {application.reviewNotes && (
                                                <div style={{ fontSize: "0.85rem", color: "#666" }}>
                                                    Note: {application.reviewNotes}
                                                </div>
                                            )}
                                        </td>
                                        <td>{application.department}</td>
                                        <td>{application.date}</td>
                                        <td>
                                            <span className={`status-pill ${application.status.toLowerCase()}`}>
                                                {application.status}
                                            </span>
                                        </td>
                                    </tr>
                                ))
                            ) : (
                                <tr>
                                    <td colSpan="4" style={{ textAlign: "center", padding: "20px" }}>
                                        No applications found.
                                    </td>
                                </tr>
                            )}
                        </tbody>
                    </table>
=======
                <div className="applications-list">
                    {filteredApplications.length > 0 ? (
                        filteredApplications.map((application) => (
                            <div className="application-card" key={application.id}>
                                <div className="application-info">
                                    <h3>{application.title}</h3>
                                    <p>{application.lecturer}</p>
                                    <span>{application.department}</span>
                                    <small>Applied on: {application.date}</small>
                                </div>

                                <div className="application-actions">
                                    <span className={`application-status ${application.status.toLowerCase()}`}>
                                        {application.status}
                                    </span>

                                    {application.status === "Pending" && (
                                        <button className="withdraw-btn">
                                            Withdraw
                                        </button>
                                    )}
                                </div>
                            </div>
                        ))
                    ) : (
                        <p className="no-applications">No applications found.</p>
                    )}
>>>>>>> afe8e1ea225358afa79b48ab017aa68fe5c97ce9
                </div>
            </div>
        </div>
    );
}

export default Applications;
