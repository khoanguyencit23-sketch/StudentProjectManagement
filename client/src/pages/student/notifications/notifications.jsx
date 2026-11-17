
import { useState } from "react";
import "./notifications.css";

const initialNotifications = [
    {
        id: 1,
        title: "Project Application Approved",
        message: "Your application for E-commerce Platform has been approved by Dr. Tran Van C.",
        time: "10 minutes ago",
        category: "Project",
        read: false
    },
    {
        id: 2,
        title: "Upcoming Submission Deadline",
        message: "Your System Design Document is due on 15/01/2027. Please prepare your submission.",
        time: "2 hours ago",
        category: "Deadline",
        read: false
    },
    {
        id: 3,
        title: "New Feedback from Supervisor",
        message: "Dr. Tran Van C has provided feedback on your Requirement Analysis Document.",
        time: "Yesterday",
        category: "Feedback",
        read: false
    },
    {
        id: 4,
        title: "Submission Approved",
        message: "Your Project Proposal has been reviewed and approved.",
        time: "2 days ago",
        category: "Submission",
        read: true
    },
    {
        id: 5,
        title: "Milestone Updated",
        message: "The Requirement Analysis milestone has been marked as completed.",
        time: "3 days ago",
        category: "Project",
        read: true
    },
    {
        id: 6,
        title: "Welcome to CPMS",
        message: "Welcome to the Capstone Project Management System. Start exploring your project workspace.",
        time: "1 week ago",
        category: "System",
        read: true
    }
];

function Notifications() {
    const [notifications, setNotifications] = useState(initialNotifications);
    const [activeFilter, setActiveFilter] = useState("All");

    const unreadCount = notifications.filter(item => !item.read).length;

    const filteredNotifications = notifications.filter((item) => {
        if (activeFilter === "Unread") return !item.read;
        return true;
    });

    const markAsRead = (id) => {
        setNotifications(previous =>
            previous.map(item =>
                item.id === id ? { ...item, read: true } : item
            )
        );
    };

    const markAllAsRead = () => {
        setNotifications(previous =>
            previous.map(item => ({ ...item, read: true }))
        );
    };

    const deleteNotification = (id) => {
        setNotifications(previous =>
            previous.filter(item => item.id !== id)
        );
    };

    return (
        <div className="notifications-page">
            <div className="notifications-header">
                <div>
                    <h1>Notifications</h1>
                    <p>Stay updated with your project activities and announcements.</p>
                </div>

                <button
                    className="mark-all-btn"
                    onClick={markAllAsRead}
                    disabled={unreadCount === 0}
                >
                    Mark all as read
                </button>
            </div>

            <div className="notification-summary">
                <div className="notification-summary-card">
                    <span>Total Notifications</span>
                    <h2>{notifications.length}</h2>
                </div>

                <div className="notification-summary-card">
                    <span>Unread Notifications</span>
                    <h2>{unreadCount}</h2>
                </div>

                <div className="notification-summary-card">
                    <span>Read Notifications</span>
                    <h2>{notifications.length - unreadCount}</h2>
                </div>
            </div>

            <section className="notifications-panel">
                <div className="notifications-toolbar">
                    <div>
                        <h2>Recent Notifications</h2>
                        <p>You have {unreadCount} unread notifications.</p>
                    </div>

                    <div className="notification-filters">
                        {["All", "Unread"].map(filter => (
                            <button
                                key={filter}
                                className={activeFilter === filter ? "active" : ""}
                                onClick={() => setActiveFilter(filter)}
                            >
                                {filter}
                                {filter === "Unread" && unreadCount > 0 && (
                                    <span>{unreadCount}</span>
                                )}
                            </button>
                        ))}
                    </div>
                </div>

                <div className="notification-list">
                    {filteredNotifications.length > 0 ? (
                        filteredNotifications.map(item => (
                            <div
                                className={`notification-item ${!item.read ? "unread" : ""}`}
                                key={item.id}
                            >
                                <div className={`notification-icon ${item.category.toLowerCase()}`}>
                                    {item.category === "Project" && "P"}
                                    {item.category === "Deadline" && "D"}
                                    {item.category === "Feedback" && "F"}
                                    {item.category === "Submission" && "S"}
                                    {item.category === "System" && "!"}
                                </div>

                                <div className="notification-content">
                                    <div className="notification-title-row">
                                        <h3>{item.title}</h3>
                                        {!item.read && <span className="unread-dot"></span>}
                                    </div>

                                    <p>{item.message}</p>

                                    <div className="notification-meta">
                                        <span>{item.category}</span>
                                        <span>{item.time}</span>
                                    </div>
                                </div>

                                <div className="notification-actions">
                                    {!item.read && (
                                        <button onClick={() => markAsRead(item.id)}>
                                            Mark as read
                                        </button>
                                    )}

                                    <button
                                        className="delete-notification-btn"
                                        onClick={() => deleteNotification(item.id)}
                                    >
                                        Delete
                                    </button>
                                </div>
                            </div>
                        ))
                    ) : (
                        <div className="notification-empty">
                            <h3>No notifications found</h3>
                            <p>You are all caught up!</p>
                        </div>
                    )}
                </div>
            </section>
        </div>
    );
}

export default Notifications;
