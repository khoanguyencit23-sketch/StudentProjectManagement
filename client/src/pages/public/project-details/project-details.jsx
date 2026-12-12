import { useEffect, useState } from "react";
import { Link, useParams } from "react-router-dom";
import { topicApi } from "../../../services/api";
import "./project-details.css";

function ProjectDetails() {
    const { id } = useParams();
    const [project, setProject] = useState(null);
    const [loading, setLoading] = useState(true);
    const [error, setError] = useState("");

    useEffect(() => {
        const loadProject = async () => {
            setLoading(true);
            setError("");
            try {
                const res = await topicApi.getTopicById(id);
                const data = res.data?.data || res.data;
                if (data) {
                    setProject({
                        id: data.id,
                        title: data.title,
                        category: data.domain || "General",
                        department: data.major || "Computer Science",
                        lecturer: data.supervisorName || "Supervisor not assigned yet",
                        students: `${data.currentSlots || 0}/${data.maxSlots || 3} Students`,
                        deadline: data.createdAt ? new Date(data.createdAt).toLocaleDateString("en-GB") : "Open",
                        status: (data.status === 2 || data.status === 5 || data.status === "Published" || data.status === "OpenForRegistration" || data.status === "Open") ? "Open" : "Closed",
                        description: data.description || "No detailed description provided.",
                        objectives: [
                            "Conduct research and requirement analysis for the project domain.",
                            "Design the system architecture and implementation strategy.",
                            "Implement core features and perform testing.",
                            "Defend the capstone project before the academic committee."
                        ]
                    });
                } else {
                    setError("Project not found.");
                }
            } catch (err) {
                setError(err.response?.data?.message || err.message || "Failed to load project details.");
            } finally {
                setLoading(false);
            }
        };

        if (id) {
            loadProject();
        }
    }, [id]);

    if (loading) {
        return (
            <main className="project-details-page">
                <div style={{ textAlign: "center", padding: "60px 20px" }}>
                    <h2>Loading project details...</h2>
                </div>
            </main>
        );
    }

    if (error || !project) {
        return (
            <main className="project-details-page">
                <div className="project-not-found">
                    <h2>Project Not Found</h2>
                    <p>{error || "The project you are looking for does not exist."}</p>
                    <Link to="/projects" className="back-projects-btn">
                        Back to Projects
                    </Link>
                </div>
            </main>
        );
    }

    return (
        <main className="project-details-page">
            <div className="project-details-container">
                <Link to="/projects" className="project-back-link">
                    ← Back to Projects
                </Link>

                <section className="project-details-header">
                    <span className="project-category">
                        {project.category}
                    </span>

                    <h1>{project.title}</h1>

                    <p>
                        Explore the project information, objectives, and
                        academic details below.
                    </p>

                    <span className="project-status">
                        {project.status}
                    </span>
                </section>

                <div className="project-details-content">
                    <section className="project-description-card">
                        <h2>Project Overview</h2>
                        <p>{project.description}</p>

                        <h2>Project Objectives</h2>
                        <ul>
                            {project.objectives.map((objective, index) => (
                                <li key={index}>{objective}</li>
                            ))}
                        </ul>
                    </section>

                    <aside className="project-information-card">
                        <h2>Project Information</h2>

                        <div className="project-info-item">
                            <span>Department</span>
                            <strong>{project.department}</strong>
                        </div>

                        <div className="project-info-item">
                            <span>Supervisor</span>
                            <strong>{project.lecturer}</strong>
                        </div>

                        <div className="project-info-item">
                            <span>Team Size</span>
                            <strong>{project.students}</strong>
                        </div>

                        <div className="project-info-item">
                            <span>Posted Date</span>
                            <strong>{project.deadline}</strong>
                        </div>

                        <div className="project-info-item">
                            <span>Project Status</span>
                            <strong>{project.status}</strong>
                        </div>

                        <Link to="/login" className="project-apply-btn">
                            Login to Apply
                        </Link>
                    </aside>
                </div>
            </div>
        </main>
    );
}

export default ProjectDetails;
