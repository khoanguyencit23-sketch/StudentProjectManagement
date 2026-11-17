
import {
    ArrowRight,
    CalendarDays,
    Megaphone,
    Newspaper,
    Search
} from "lucide-react";
import { useState } from "react";
import { Link } from "react-router-dom";
import "./news.css";

const newsData = [
    {
        id: 1,
        category: "Announcement",
        date: "10/11/2026",
        title: "Capstone Project Registration Is Now Open",
        description:
            "Students can now explore available project topics and prepare their applications for the upcoming capstone project semester.",
        author: "CPMS Academic Office",
        featured: true
    },
    {
        id: 2,
        category: "Academic",
        date: "05/11/2026",
        title: "Guidelines for Selecting a Capstone Project",
        description:
            "Learn about the important factors students should consider when choosing a suitable graduation project topic and supervisor.",
        author: "Academic Department",
        featured: false
    },
    {
        id: 3,
        category: "Event",
        date: "01/11/2026",
        title: "Capstone Project Orientation Session",
        description:
            "An orientation session introducing the capstone project process, academic requirements, milestones, and evaluation criteria.",
        author: "CPMS Academic Office",
        featured: false
    },
    {
        id: 4,
        category: "Announcement",
        date: "25/10/2026",
        title: "Important Milestone Submission Reminders",
        description:
            "Students are reminded to follow the project schedule and submit required documents before their respective deadlines.",
        author: "Project Coordination Team",
        featured: false
    },
    {
        id: 5,
        category: "Academic",
        date: "20/10/2026",
        title: "Tips for Working Effectively with Your Supervisor",
        description:
            "Discover useful practices for communicating with supervisors, reporting progress, and managing project activities.",
        author: "Academic Department",
        featured: false
    },
    {
        id: 6,
        category: "Event",
        date: "15/10/2026",
        title: "Student Research and Innovation Showcase",
        description:
            "An opportunity for students to present their ideas, demonstrate project outcomes, and exchange knowledge with the academic community.",
        author: "CPMS Academic Office",
        featured: false
    }
];

function News() {
    const [searchTerm, setSearchTerm] = useState("");
    const [selectedCategory, setSelectedCategory] = useState("All");

    const categories = [
        "All",
        "Announcement",
        "Academic",
        "Event"
    ];

    const filteredNews = newsData.filter((news) => {
        const matchesSearch =
            news.title.toLowerCase().includes(searchTerm.toLowerCase()) ||
            news.description.toLowerCase().includes(searchTerm.toLowerCase());

        const matchesCategory =
            selectedCategory === "All" ||
            news.category === selectedCategory;

        return matchesSearch && matchesCategory;
    });

    const featuredNews = newsData.find((news) => news.featured);

    return (
        <main className="news-page">
            <section className="news-hero">
                <div className="news-hero-content">
                    <span className="news-eyebrow">CPMS INFORMATION CENTER</span>
                    <h1>News & Announcements</h1>
                    <p>
                        Stay updated with the latest announcements, academic
                        information, and activities related to capstone projects.
                    </p>
                </div>
            </section>

            <section className="news-container">
                {featuredNews && (
                    <article className="featured-news">
                        <div className="featured-news-content">
                            <span className="featured-news-label">
                                <Megaphone size={16} />
                                FEATURED ANNOUNCEMENT
                            </span>

                            <span className="news-category">
                                {featuredNews.category}
                            </span>

                            <h2>{featuredNews.title}</h2>

                            <p>{featuredNews.description}</p>

                            <div className="news-meta">
                                <span>
                                    <CalendarDays size={16} />
                                    {featuredNews.date}
                                </span>
                                <span>{featuredNews.author}</span>
                            </div>
                        </div>

                        <div className="featured-news-visual">
                            <Newspaper size={90} strokeWidth={1.2} />
                            <span>CPMS NEWS</span>
                        </div>
                    </article>
                )}

                <div className="news-section-heading">
                    <div>
                        <span>STAY INFORMED</span>
                        <h2>Latest News</h2>
                        <p>
                            Browse the latest updates from the CPMS community.
                        </p>
                    </div>

                    <div className="news-total">
                        {filteredNews.length} Articles
                    </div>
                </div>

                <div className="news-filters">
                    <div className="news-search">
                        <Search size={19} />
                        <input
                            type="text"
                            placeholder="Search news and announcements..."
                            value={searchTerm}
                            onChange={(event) => setSearchTerm(event.target.value)}
                        />
                    </div>

                    <div className="news-category-filters">
                        {categories.map((category) => (
                            <button
                                key={category}
                                className={
                                    selectedCategory === category
                                        ? "news-filter-btn active"
                                        : "news-filter-btn"
                                }
                                onClick={() => setSelectedCategory(category)}
                            >
                                {category}
                            </button>
                        ))}
                    </div>
                </div>

                {filteredNews.length > 0 ? (
                    <div className="news-grid">
                        {filteredNews.map((news) => (
                            <article className="news-card" key={news.id}>
                                <div className="news-card-visual">
                                    <Newspaper size={45} strokeWidth={1.3} />
                                    <span>{news.category}</span>
                                </div>

                                <div className="news-card-content">
                                    <div className="news-card-date">
                                        <CalendarDays size={15} />
                                        {news.date}
                                    </div>

                                    <h3>{news.title}</h3>

                                    <p>{news.description}</p>

                                    <div className="news-card-footer">
                                        <span>{news.author}</span>
                                        <Link to={`/news/${news.id}`}>
                                            Read More
                                            <ArrowRight size={16} />
                                        </Link>
                                    </div>
                                </div>
                            </article>
                        ))}
                    </div>
                ) : (
                    <div className="news-empty">
                        <h3>No articles found</h3>
                        <p>Try changing your search keyword or category.</p>
                    </div>
                )}
            </section>
        </main>
    );
}

export default News;
