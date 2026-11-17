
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

            <div className="application-stats">
                <div className="application-stat-card">
                    <span>Total Applications</span>
                    <h2>{applicationData.length}</h2>
                </div>

                <div className="application-stat-card">
                    <span>Pending</span>
                    <h2>{applicationData.filter(a => a.status === "Pending").length}</h2>
                </div>

                <div className="application-stat-card">
                    <span>Approved</span>
                    <h2>{applicationData.filter(a => a.status === "Approved").length}</h2>
                </div>

                <div className="application-stat-card">
                    <span>Rejected</span>
                    <h2>{applicationData.filter(a => a.status === "Rejected").length}</h2>
                </div>
            </div>

            <div className="applications-content">
                <div className="applications-toolbar">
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
                </div>
            </div>
        </div>
    );
}

export default Applications;
