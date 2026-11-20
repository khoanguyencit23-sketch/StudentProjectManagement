
import {
    ArrowRight,
    BookOpen,
    CheckCircle2,
    ClipboardCheck,
    GraduationCap,
    Lightbulb,
    Search,
    Target,
    Users
} from "lucide-react";
import { Link } from "react-router-dom";
import "./about.css";

const features = [
    {
        icon: Search,
        title: "Project Discovery",
        description:
            "Explore available capstone topics and find projects that match your academic interests."
    },
    {
        icon: Users,
        title: "Team Collaboration",
        description:
            "Support students in organizing project teams and working together throughout the project."
    },
    {
        icon: ClipboardCheck,
        title: "Progress Tracking",
        description:
            "Monitor project milestones, submission deadlines, and academic progress."
    },
    {
        icon: BookOpen,
        title: "Academic Supervision",
        description:
            "Help students communicate with lecturers and receive guidance during project development."
    }
];

const steps = [
    {
        number: "01",
        title: "Explore Topics",
        description:
            "Browse available project topics and review their descriptions and requirements."
    },
    {
        number: "02",
        title: "Apply for a Project",
        description:
            "Choose a suitable topic and submit an application through the system."
    },
    {
        number: "03",
        title: "Develop Your Project",
        description:
            "Work with your team and supervisor while following the project milestones."
    },
    {
        number: "04",
        title: "Submit and Complete",
        description:
            "Submit project deliverables and receive feedback from your supervisor."
    }
];

function About() {
    return (
        <main className="about-page">
            {/* Hero */}
            <section className="about-hero">
                <div className="about-hero-content">
                    <span className="about-eyebrow">
                        ABOUT OUR PLATFORM
                    </span>

                    <h1>
                        Empowering Students to
                        <span> Build Better Projects</span>
                    </h1>

                    <p>
                        CPMS is designed to support the capstone project
                        management process by connecting students, lecturers,
                        and administrators through one centralized platform.
                    </p>

                    <div className="about-hero-actions">
                        <Link to="/projects" className="about-primary-btn">
                            Explore Projects
                            <ArrowRight size={18} />
                        </Link>

                        <Link to="/register" className="about-secondary-btn">
                            Get Started
                        </Link>
                    </div>
                </div>
            </section>

            {/* Introduction */}
            <section className="about-introduction">
                <div className="about-intro-icon">
                    <GraduationCap size={48} />
                </div>

                <div className="about-intro-content">
                    <span>INTRODUCTION</span>
                    <h2>What is CPMS?</h2>

                    <p>
                        The Capstone Project Management System (CPMS) is a
                        centralized platform intended to organize and support
                        the graduation project process at the university.
                        It provides a common environment where students can
                        discover project topics, submit applications, track
                        progress, and communicate with their supervisors.
                    </p>

                    <p>
                        The platform also provides lecturers and administrators
                        with tools to manage project topics, supervise students,
                        review submissions, and monitor project activities.
                    </p>
                </div>
            </section>

            {/* Mission */}
            <section className="about-mission">
                <div className="about-mission-content">
                    <span>OUR MISSION</span>
                    <h2>Making Project Management More Organized</h2>

                    <p>
                        Our goal is to provide a clear and convenient process
                        for managing academic projects, improving communication
                        between participants, and helping students stay on
                        track throughout their capstone journey.
                    </p>
                </div>

                <div className="about-mission-icon">
                    <Target size={75} strokeWidth={1.3} />
                </div>
            </section>

            {/* Features */}
            <section className="about-features">
                <div className="about-section-heading">
                    <span>WHAT WE PROVIDE</span>
                    <h2>Key Features of CPMS</h2>
                    <p>
                        Essential tools designed to support every stage of
                        the capstone project process.
                    </p>
                </div>

                <div className="about-features-grid">
                    {features.map((feature, index) => {
                        const Icon = feature.icon;

                        return (
                            <article className="about-feature-card" key={index}>
                                <div className="about-feature-icon">
                                    <Icon size={27} />
                                </div>

                                <h3>{feature.title}</h3>
                                <p>{feature.description}</p>
                            </article>
                        );
                    })}
                </div>
            </section>

            {/* Workflow */}
            <section className="about-workflow">
                <div className="about-section-heading">
                    <span>HOW IT WORKS</span>
                    <h2>Your Capstone Journey</h2>
                    <p>
                        Follow a structured process from choosing a topic
                        to completing your graduation project.
                    </p>
                </div>

                <div className="about-workflow-grid">
                    {steps.map((step, index) => (
                        <article className="about-step-card" key={step.number}>
                            <div className="about-step-number">
                                {step.number}
                            </div>

                            <h3>{step.title}</h3>
                            <p>{step.description}</p>

                            {index !== steps.length - 1 && (
                                <div className="about-step-arrow">
                                    <ArrowRight size={20} />
                                </div>
                            )}
                        </article>
                    ))}
                </div>
            </section>

            {/* Benefits */}
            <section className="about-benefits">
                <div className="about-benefits-content">
                    <span>WHY USE CPMS?</span>
                    <h2>A Better Experience for Everyone</h2>

                    <div className="about-benefit-list">
                        <div>
                            <CheckCircle2 size={20} />
                            <span>Centralized project information and activities</span>
                        </div>

                        <div>
                            <CheckCircle2 size={20} />
                            <span>Clear project milestones and deadlines</span>
                        </div>

                        <div>
                            <CheckCircle2 size={20} />
                            <span>Improved communication between students and lecturers</span>
                        </div>

                        <div>
                            <CheckCircle2 size={20} />
                            <span>Convenient project monitoring and management</span>
                        </div>
                    </div>
                </div>

                <div className="about-benefits-visual">
                    <div className="about-benefit-visual-icon">
                        <Lightbulb size={65} />
                    </div>
                    <h3>Ideas into Innovation</h3>
                    <p>
                        Supporting students as they transform academic
                        knowledge into practical project outcomes.
                    </p>
                </div>
            </section>

            {/* CTA */}
            <section className="about-cta">
                <h2>Ready to Start Your Capstone Journey?</h2>
                <p>
                    Discover available topics and take the first step toward
                    your graduation project.
                </p>

                <Link to="/projects" className="about-cta-btn">
                    Browse Projects
                    <ArrowRight size={18} />
                </Link>
            </section>
        </main>
    );
}

export default About;
