<<<<<<< HEAD
import { useEffect, useMemo, useState, useCallback } from "react";
import { Link, useSearchParams } from "react-router-dom";
import { topicApi } from "../../../services/api";
import "./projects.css";

=======

import { useEffect, useMemo, useState } from "react";
import { Link, useSearchParams } from "react-router-dom";
import "./projects.css";

const projectData = [
    {
        id: 1,
        number: "01",
        category: "Artificial Intelligence",
        title: "AI-based Student Recommendation System",
        description:
            "An intelligent system that recommends learning paths and academic resources based on student interests.",
        lecturer: "Dr. Nguyen Thi B",
        students: "2-3 Students",
        deadline: "15/12/2026",
        department: "Computer Science",
        status: "Open",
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
        deadline: "20/12/2026",
        department: "Computer Science",
        status: "Open",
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
        deadline: "15/01/2027",
        department: "Electrical Engineering",
        status: "Open",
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
        deadline: "20/01/2027",
        department: "Computer Science",
        status: "Open",
    },
];

>>>>>>> afe8e1ea225358afa79b48ab017aa68fe5c97ce9
function Projects() {
    const [searchParams, setSearchParams] = useSearchParams();

    const [search, setSearch] = useState(
        searchParams.get("search") || ""
    );

    const [categoryFilter, setCategoryFilter] = useState("All");
    const [departmentFilter, setDepartmentFilter] = useState("All");
<<<<<<< HEAD
    const [projects, setProjects] = useState([]);
    const [loading, setLoading] = useState(true);
    const [error, setError] = useState("");
=======
>>>>>>> afe8e1ea225358afa79b48ab017aa68fe5c97ce9

    // Update search when the URL query changes
    useEffect(() => {
        setSearch(searchParams.get("search") || "");
    }, [searchParams]);

<<<<<<< HEAD
    const loadProjects = useCallback(async () => {
        setLoading(true);
        setError("");
        try {
            const res = await topicApi.getTopics({ pageSize: 100 });
            const items = res.data?.data?.items || res.data?.items || res.data || [];
            if (Array.isArray(items)) {
                setProjects(
                    items.map((t, index) => ({
                        id: t.id,
                        number: String(index + 1).padStart(2, "0"),
                        category: t.domain || "General",
                        title: t.title,
                        description: t.description || "No description provided.",
                        lecturer: t.supervisorName || "Assigned Lecturer",
                        students: `${t.currentSlots || 0}/${t.maxSlots || 3} Students`,
                        deadline: t.createdAt ? new Date(t.createdAt).toLocaleDateString("en-GB") : "Open",
                        department: t.major || "Computer Science",
                        status: (t.status === 2 || t.status === "OpenForRegistration" || t.status === "Open") ? "Open" : "Closed",
                    }))
                );
            } else {
                setProjects([]);
            }
        } catch (err) {
            setError(err.response?.data?.message || err.message || "Failed to load projects from server.");
            setProjects([]);
        } finally {
            setLoading(false);
        }
    }, []);

    useEffect(() => {
        loadProjects();
    }, [loadProjects]);

    const categories = useMemo(() => {
        return [
            "All",
            ...new Set(projects.map((project) => project.category).filter(Boolean)),
        ];
    }, [projects]);

    const departments = useMemo(() => {
        return [
            "All",
            ...new Set(projects.map((project) => project.department).filter(Boolean)),
        ];
    }, [projects]);
=======
    const categories = [
        "All",
        ...new Set(projectData.map((project) => project.category)),
    ];

    const departments = [
        "All",
        ...new Set(projectData.map((project) => project.department)),
    ];
>>>>>>> afe8e1ea225358afa79b48ab017aa68fe5c97ce9

    // Filter projects
    const filteredProjects = useMemo(() => {
        const keyword = search.toLowerCase().trim();

<<<<<<< HEAD
        return projects.filter((project) => {
=======
        return projectData.filter((project) => {
>>>>>>> afe8e1ea225358afa79b48ab017aa68fe5c97ce9
            const matchesSearch =
                project.title.toLowerCase().includes(keyword) ||
                project.description.toLowerCase().includes(keyword) ||
                project.lecturer.toLowerCase().includes(keyword) ||
                project.category.toLowerCase().includes(keyword) ||
                project.department.toLowerCase().includes(keyword);

            const matchesCategory =
                categoryFilter === "All" ||
                project.category === categoryFilter;

            const matchesDepartment =
                departmentFilter === "All" ||
                project.department === departmentFilter;

            return (
                matchesSearch &&
                matchesCategory &&
                matchesDepartment
            );
        });
<<<<<<< HEAD
    }, [projects, search, categoryFilter, departmentFilter]);
=======
    }, [search, categoryFilter, departmentFilter]);
>>>>>>> afe8e1ea225358afa79b48ab017aa68fe5c97ce9

    // Clear all filters
    const clearFilters = () => {
        setSearch("");
        setCategoryFilter("All");
        setDepartmentFilter("All");
        setSearchParams({});
    };

    return (
        <main className="projects-page">

            {/* HERO SECTION */}
            <section className="projects-page-hero">
                <div className="projects-page-hero-content">

                    <span className="projects-page-label">
                        CAPSTONE PROJECT MANAGEMENT SYSTEM
                    </span>

                    <h1>Explore Capstone Projects</h1>

                    <p>
                        Discover interesting capstone topics, explore research
                        areas and find the right project for your academic journey.
                    </p>

                    <div className="projects-breadcrumb">
                        <Link to="/">Home</Link>
                        <span>/</span>
                        <span>Projects</span>
                    </div>

                </div>
            </section>

            {/* PROJECT CONTENT */}
            <section className="projects-page-content">

                <div className="projects-page-heading">

                    <div>
                        <span className="projects-section-label">
                            PROJECT CATALOG
                        </span>

                        <h2>Available Projects</h2>

                        <p>
                            Browse project topics proposed by our lecturers.
                        </p>
                    </div>

                    <div className="projects-total">
<<<<<<< HEAD
                        <strong>{loading ? "..." : filteredProjects.length}</strong>
=======
                        <strong>{filteredProjects.length}</strong>
>>>>>>> afe8e1ea225358afa79b48ab017aa68fe5c97ce9
                        <span>Projects Found</span>
                    </div>

                </div>

<<<<<<< HEAD
                {error && (
                    <div style={{ padding: "12px 16px", background: "#fee2e2", color: "#b91c1c", borderRadius: "8px", marginBottom: "20px" }}>
                        {error}
                    </div>
                )}

=======
>>>>>>> afe8e1ea225358afa79b48ab017aa68fe5c97ce9
                {/* FILTER PANEL */}
                <div className="projects-filter-panel">

                    <div className="projects-search">
                        <span>⌕</span>

                        <input
                            type="text"
                            placeholder="Search project, lecturer or keyword..."
                            value={search}
                            onChange={(event) =>
                                setSearch(event.target.value)
                            }
                        />
                    </div>

                    <select
                        value={categoryFilter}
                        onChange={(event) =>
                            setCategoryFilter(event.target.value)
                        }
                    >
                        {categories.map((category) => (
                            <option key={category} value={category}>
                                {category === "All"
                                    ? "All Domains"
                                    : category}
                            </option>
                        ))}
                    </select>

                    <select
                        value={departmentFilter}
                        onChange={(event) =>
                            setDepartmentFilter(event.target.value)
                        }
                    >
                        {departments.map((department) => (
                            <option key={department} value={department}>
                                {department === "All"
                                    ? "All Departments"
                                    : department}
                            </option>
                        ))}
                    </select>

                    <button
                        className="projects-clear-btn"
                        onClick={clearFilters}
                        type="button"
                    >
                        Clear Filters
                    </button>

                </div>

                {/* RESULT INFORMATION */}
                <div className="projects-result-info">
<<<<<<< HEAD
                    {loading ? "Loading topics from server..." : `Showing ${filteredProjects.length} of ${projects.length} projects`}
=======
                    Showing {filteredProjects.length} of {projectData.length} projects
>>>>>>> afe8e1ea225358afa79b48ab017aa68fe5c97ce9
                </div>

                {/* PROJECT LIST */}
                <div className="projects-list-grid">

                    {filteredProjects.map((project) => (
                        <article
                            className="projects-list-card"
                            key={project.id}
                        >

                            <div className="projects-list-card-top">

                                <span className="projects-list-number">
                                    {project.number}
                                </span>

                                <span className="projects-list-status">
                                    {project.status}
                                </span>

                            </div>

                            <span className="projects-list-category">
                                {project.category}
                            </span>

                            <h3>{project.title}</h3>

                            <p className="projects-list-description">
                                {project.description}
                            </p>

                            <div className="projects-list-information">

                                <div>
                                    <span>Lecturer</span>
                                    <strong>{project.lecturer}</strong>
                                </div>

                                <div>
                                    <span>Department</span>
                                    <strong>{project.department}</strong>
                                </div>

                            </div>

                            <div className="projects-list-meta">
                                <span>{project.students}</span>
<<<<<<< HEAD
                                <span>Created: {project.deadline}</span>
=======
                                <span>Deadline: {project.deadline}</span>
>>>>>>> afe8e1ea225358afa79b48ab017aa68fe5c97ce9
                            </div>

                            <Link
                                to={`/projects/${project.id}`}
                                className="projects-list-detail-btn"
                            >
                                View Project Details →
                            </Link>

                        </article>
                    ))}

                </div>

                {/* NO RESULTS */}
<<<<<<< HEAD
                {!loading && filteredProjects.length === 0 && (
=======
                {filteredProjects.length === 0 && (
>>>>>>> afe8e1ea225358afa79b48ab017aa68fe5c97ce9
                    <div className="projects-empty">

                        <span>⌕</span>

                        <h3>No Projects Found</h3>

                        <p>
                            We couldn't find any projects matching your search.
                            Try another keyword or clear the filters.
                        </p>

                        <button
                            onClick={clearFilters}
                            type="button"
                        >
                            Clear Filters
                        </button>

                    </div>
                )}

            </section>

        </main>
    );
}

export default Projects;
