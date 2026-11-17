
import {
    ArrowRight,
    BookOpen,
    GraduationCap,
    Mail,
    Search
} from "lucide-react";
import { useState } from "react";
import { Link } from "react-router-dom";
import "./lecturers.css";

const lecturerData = [
    {
        id: 1,
        name: "Dr. Nguyen Thi B",
        department: "Computer Science",
        specialization: "Artificial Intelligence",
        email: "nguyen.thib@eiu.edu.vn",
        projects: 4,
        description:
            "Research interests include artificial intelligence, machine learning, and intelligent recommendation systems."
    },
    {
        id: 2,
        name: "Dr. Tran Van C",
        department: "Computer Science",
        specialization: "Web Development",
        email: "tran.vanc@eiu.edu.vn",
        projects: 5,
        description:
            "Focuses on modern web technologies, software engineering, and scalable application development."
    },
    {
        id: 3,
        name: "Dr. Pham Van K",
        department: "Electrical Engineering",
        specialization: "Internet of Things",
        email: "pham.vank@eiu.edu.vn",
        projects: 3,
        description:
            "Interested in embedded systems, smart devices, and Internet of Things applications."
    },
    {
        id: 4,
        name: "Dr. Le Thi N",
        department: "Computer Science",
        specialization: "Cloud Computing",
        email: "le.thin@eiu.edu.vn",
        projects: 4,
        description:
            "Researches cloud infrastructure, distributed systems, and cloud-based learning platforms."
    },
    {
        id: 5,
        name: "Dr. Hoang Minh T",
        department: "Information Technology",
        specialization: "Software Engineering",
        email: "hoang.minht@eiu.edu.vn",
        projects: 2,
        description:
            "Focuses on software design, system analysis, and application development."
    },
    {
        id: 6,
        name: "Dr. Vo Thanh P",
        department: "Electrical Engineering",
        specialization: "Data Science",
        email: "vo.thanhp@eiu.edu.vn",
        projects: 3,
        description:
            "Interested in data analytics, data processing, and applied research projects."
    }
];

function Lecturers() {
    const [searchTerm, setSearchTerm] = useState("");
    const [selectedDepartment, setSelectedDepartment] = useState("All");

    const departments = [
        "All",
        ...new Set(lecturerData.map((lecturer) => lecturer.department))
    ];

    const filteredLecturers = lecturerData.filter((lecturer) => {
        const matchesSearch =
            lecturer.name.toLowerCase().includes(searchTerm.toLowerCase()) ||
            lecturer.specialization.toLowerCase().includes(searchTerm.toLowerCase());

        const matchesDepartment =
            selectedDepartment === "All" ||
            lecturer.department === selectedDepartment;

        return matchesSearch && matchesDepartment;
    });

    return (
        <main className="lecturers-page">
            <section className="lecturers-hero">
                <div className="lecturers-hero-content">
                    <span className="lecturers-eyebrow">
                        OUR ACADEMIC TEAM
                    </span>

                    <h1>Meet Our Lecturers</h1>

                    <p>
                        Discover experienced lecturers and explore their
                        academic interests, expertise, and research areas.
                    </p>
                </div>
            </section>

            <section className="lecturers-container">
                <div className="lecturers-section-heading">
                    <div>
                        <span>ACADEMIC DIRECTORY</span>
                        <h2>Find Your Supervisor</h2>
                        <p>
                            Explore lecturers by name, specialization, or
                            academic department.
                        </p>
                    </div>

                    <div className="lecturer-total">
                        <GraduationCap size={22} />
                        <strong>{filteredLecturers.length}</strong>
                        <span>Lecturers</span>
                    </div>
                </div>

                <div className="lecturers-filters">
                    <div className="lecturers-search">
                        <Search size={19} />
                        <input
                            type="text"
                            placeholder="Search lecturer or specialization..."
                            value={searchTerm}
                            onChange={(event) => setSearchTerm(event.target.value)}
                        />
                    </div>

                    <select
                        value={selectedDepartment}
                        onChange={(event) =>
                            setSelectedDepartment(event.target.value)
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
                </div>

                {filteredLecturers.length > 0 ? (
                    <div className="lecturers-grid">
                        {filteredLecturers.map((lecturer) => (
                            <article
                                className="lecturer-card"
                                key={lecturer.id}
                            >
                                <div className="lecturer-card-top">
                                    <div className="lecturer-avatar">
                                        {lecturer.name
                                            .split(" ")
                                            .slice(-1)[0]
                                            .charAt(0)}
                                    </div>

                                    <span className="lecturer-department">
                                        {lecturer.department}
                                    </span>
                                </div>

                                <h3>{lecturer.name}</h3>

                                <p className="lecturer-specialization">
                                    {lecturer.specialization}
                                </p>

                                <p className="lecturer-description">
                                    {lecturer.description}
                                </p>

                                <div className="lecturer-card-info">
                                    <div>
                                        <BookOpen size={17} />
                                        <span>
                                            {lecturer.projects} Sample Projects
                                        </span>
                                    </div>

                                    <div>
                                        <Mail size={17} />
                                        <span>{lecturer.email}</span>
                                    </div>
                                </div>

                                <Link
                                    to="/login"
                                    className="lecturer-contact-link"
                                >
                                    Contact Lecturer
                                    <ArrowRight size={17} />
                                </Link>
                            </article>
                        ))}
                    </div>
                ) : (
                    <div className="lecturers-empty">
                        <h3>No lecturers found</h3>
                        <p>Try another name or department.</p>
                    </div>
                )}
            </section>
        </main>
    );
}

export default Lecturers;
