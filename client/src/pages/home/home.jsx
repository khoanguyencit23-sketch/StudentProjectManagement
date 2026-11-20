
import { useState } from "react";
import { Link, useNavigate } from "react-router-dom";
import "./home.css";

const features = [
    {
        icon: "⌕",
        title: "Find Lecturers",
        description: "Search by expertise, department, and research domain."
    },
    {
        icon: "▤",
        title: "Explore Projects",
        description: "Discover capstone topics and check available slots."
    },
    {
        icon: "▣",
        title: "Track Milestones",
        description: "Stay on schedule with clear deadlines."
    },
    {
        icon: "◇",
        title: "Transparent & Reliable",
        description: "Secure, organized, and academic-focused platform."
    }
];

const featuredProjects = [
    {
        id: 1,
        number: "01",
        category: "Artificial Intelligence",
        title: "AI-based Student Recommendation System",
        description:
            "An intelligent system that recommends learning paths and academic resources based on student interests.",
        lecturer: "Dr. Nguyen Thi B",
        students: "2-3 Students",
        deadline: "15/12/2026"
    },
    {
        id: 2,
        number: "02",
        category: "Web Development",
        title: "E-commerce Platform",
        description:
            "A modern online shopping platform with product management and secure payment features.",
        lecturer: "Dr. Tran Van C",
        students: "3-4 Students",
        deadline: "20/12/2026"
    },
    {
        id: 3,
        number: "03",
        category: "Internet of Things",
        title: "Smart Home IoT System",
        description:
            "An IoT-based solution for monitoring and controlling smart home devices.",
        lecturer: "Dr. Pham Van K",
        students: "2-3 Students",
        deadline: "15/01/2027"
    },
    {
        id: 4,
        number: "04",
        category: "Cloud Computing",
        title: "Cloud-based Learning Management System",
        description:
            "A cloud-based platform for managing courses, learning materials and academic activities.",
        lecturer: "Dr. Le Thi N",
        students: "3-4 Students",
        deadline: "20/01/2027"
    }
];

function Home() {
    const [searchTerm, setSearchTerm] = useState("");
    const navigate = useNavigate();

    const handleSearch = (event) => {
        event.preventDefault();

        const keyword = searchTerm.trim();

        if (!keyword) {
            navigate("/projects");
            return;
        }

        navigate(`/projects?search=${encodeURIComponent(keyword)}`);
    };

    return (
        <main className="home-page">

            {/* HERO SECTION */}
            <section className="hero-section">
                <div className="hero-container">

                    <span className="hero-label">
                        CAPSTONE PROJECT MANAGEMENT SYSTEM
                    </span>

                    <h1>
                        Your Capstone Journey
                        <br />
                        Starts Here
                    </h1>

                    <p>
                        Connect with lecturers, find the right project,
                        and manage your capstone from start to finish —
                        all in one place.
                    </p>

                    <form className="hero-search" onSubmit={handleSearch}>
                        <span>⌕</span>

                        <input
                            type="text"
                            placeholder="Search projects, lecturers, or keywords..."
                            value={searchTerm}
                            onChange={(event) =>
                                setSearchTerm(event.target.value)
                            }
                        />

                        <button type="submit">Search</button>
                    </form>

                    <div className="hero-actions">
                        <Link to="/projects" className="hero-primary-btn">
                            Explore Projects →
                        </Link>

                        <Link to="/lecturers" className="hero-secondary-btn">
                            Find Lecturers
                        </Link>
                    </div>

                </div>
            </section>

            {/* FEATURES SECTION */}
            <section className="features-section">
                <div className="features-container">

                    {features.map((feature, index) => (
                        <div className="feature-item" key={index}>
                            <div className="feature-icon">
                                {feature.icon}
                            </div>

                            <div>
                                <h3>{feature.title}</h3>
                                <p>{feature.description}</p>
                            </div>
                        </div>
                    ))}

                </div>
            </section>

            {/* WHY CHOOSE CPMS */}
            <section className="about-section">
                <div className="about-container">

                    <div className="about-text">
                        <span className="section-label">
                            WHY CHOOSE CPMS?
                        </span>

                        <h2>
                            A Smarter Way to Manage Your Capstone
                        </h2>

                        <p>
                            CPMS helps EIU students, lecturers and
                            administrators work together more efficiently,
                            replacing scattered tools with a centralized
                            project management platform.
                        </p>

                        <Link to="/about" className="about-button">
                            Learn More →
                        </Link>
                    </div>

                    <div className="statistics-grid">
                        <div className="stat-item">
                            <span className="stat-icon">♟</span>
                            <h3>320+</h3>
                            <p>Students</p>
                        </div>

                        <div className="stat-item">
                            <span className="stat-icon">♙</span>
                            <h3>42+</h3>
                            <p>Lecturers</p>
                        </div>

                        <div className="stat-item">
                            <span className="stat-icon">▤</span>
                            <h3>85+</h3>
                            <p>Active Projects</p>
                        </div>

                        <div className="stat-item">
                            <span className="stat-icon">▣</span>
                            <h3>1,200+</h3>
                            <p>Archived Projects</p>
                        </div>
                    </div>

                </div>
            </section>

            {/* FEATURED PROJECTS */}
            <section className="projects-section">
                <div className="projects-container">

                    <div className="home-section-heading">
                        <div>
                            <h2>Featured Projects</h2>
                            <p>
                                Explore some of our latest and most popular
                                capstone projects.
                            </p>
                        </div>

                        <Link to="/projects" className="section-view-all">
                            View All →
                        </Link>
                    </div>

                    <div className="projects-grid">

                        {featuredProjects.map((project) => (
                            <article className="project-card" key={project.id}>

                                <div className="project-card-top">
                                    <span className="project-number">
                                        {project.number}
                                    </span>

                                    <span className="project-category">
                                        {project.category}
                                    </span>
                                </div>

                                <div className="project-content">

                                    <h3>{project.title}</h3>

                                    <p className="project-description">
                                        {project.description}
                                    </p>

                                    <div className="project-lecturer">
                                        <span>Lecturer</span>
                                        <strong>{project.lecturer}</strong>
                                    </div>

                                    <div className="project-meta">
                                        <span>{project.students}</span>
                                        <span>{project.deadline}</span>
                                    </div>

                                    <Link
                                        to={`/projects/${project.id}`}
                                        className="project-detail-link"
                                    >
                                        View Details →
                                    </Link>

                                </div>

                            </article>
                        ))}

                    </div>

                </div>
            </section>

        </main>
    );
}

export default Home;
