<<<<<<< HEAD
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
                        lecturer: data.supervisorName || "Assigned Lecturer",
                        students: `${data.currentSlots || 0}/${data.maxSlots || 3} Students`,
                        deadline: data.createdAt ? new Date(data.createdAt).toLocaleDateString("en-GB") : "Open",
                        status: (data.status === 2 || data.status === "OpenForRegistration" || data.status === "Open") ? "Open" : "Closed",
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
=======

import { Link, useParams } from "react-router-dom";
import "./project-details.css";

const projects = [
    {
        id: 1,
        title: "AI-based Student Recommendation System",
        category: "Artificial Intelligence",
        department: "Computer Science",
        lecturer: "Dr. Nguyen Thi B",
        students: "2–3 Students",
        deadline: "15/12/2026",
        status: "Open",
        description:
            "This project focuses on developing an AI-based system that recommends suitable learning resources and academic paths for students based on their interests, academic performance, and learning behavior.",
        objectives: [
            "Analyze student academic data and learning preferences.",
            "Apply machine learning techniques to generate recommendations.",
            "Develop a user-friendly recommendation interface.",
            "Evaluate the accuracy and effectiveness of recommendations."
        ]
    },
    {
        id: 2,
        title: "E-commerce Platform",
        category: "Web Development",
        department: "Computer Science",
        lecturer: "Dr. Tran Van C",
        students: "3–4 Students",
        deadline: "20/12/2026",
        status: "Open",
        description:
            "This project aims to build a modern e-commerce platform that allows customers to browse products, manage shopping carts, place orders, and track their purchases.",
        objectives: [
            "Design a responsive e-commerce website.",
            "Implement product browsing and searching.",
            "Develop shopping cart and order management interfaces.",
            "Provide an intuitive user experience."
        ]
    },
    {
        id: 3,
        title: "Smart Home IoT System",
        category: "Internet of Things",
        department: "Electrical Engineering",
        lecturer: "Dr. Pham Van K",
        students: "2–3 Students",
        deadline: "15/01/2027",
        status: "Open",
        description:
            "This project explores an IoT-based smart home solution that allows users to monitor and control connected household devices through a centralized interface.",
        objectives: [
            "Connect and monitor smart home devices.",
            "Design a centralized device control interface.",
            "Display sensor data and device status.",
            "Explore automation scenarios for smart homes."
        ]
    },
    {
        id: 4,
        title: "Cloud-based Learning Management System",
        category: "Cloud Computing",
        department: "Computer Science",
        lecturer: "Dr. Le Thi N",
        students: "3–4 Students",
        deadline: "20/01/2027",
        status: "Open",
        description:
            "This project focuses on developing a cloud-based learning management system that supports course organization, learning materials, assignments, and student progress tracking.",
        objectives: [
            "Design course and learning material management.",
            "Build assignment and submission interfaces.",
            "Provide student progress tracking.",
            "Create a responsive learning platform."
        ]
    }
];

function ProjectDetails() {
    const { id } = useParams();
    const project = projects.find((item) => item.id === Number(id));

    if (!project) {
>>>>>>> afe8e1ea225358afa79b48ab017aa68fe5c97ce9
        return (
            <main className="project-details-page">
                <div className="project-not-found">
                    <h2>Project Not Found</h2>
<<<<<<< HEAD
                    <p>{error || "The project you are looking for does not exist."}</p>
=======
                    <p>The project you are looking for does not exist.</p>
>>>>>>> afe8e1ea225358afa79b48ab017aa68fe5c97ce9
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
<<<<<<< HEAD
                            <span>Posted Date</span>
=======
                            <span>Application Deadline</span>
>>>>>>> afe8e1ea225358afa79b48ab017aa68fe5c97ce9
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
