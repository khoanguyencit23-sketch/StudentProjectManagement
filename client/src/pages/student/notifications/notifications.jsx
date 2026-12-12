import { useCallback, useEffect, useMemo, useState } from "react";
import { useNavigate } from "react-router-dom";
import { notificationApi } from "../../../services/api";
import "./notifications.css";

const categoryIcons = {
    group: "G",
    topic: "T",
    milestone: "M",
    submission: "S",
    defense: "D",
    project: "P",
    deadline: "!",
    feedback: "F",
    system: "!",
};

const getErrorMessage = (error) =>
    error?.response?.data?.message ||
    error?.response?.data?.Message ||
    error?.message ||
    "Unable to complete the notification request. Please try again.";

const formatDate = (value) => {
    if (!value) return "";
    const date = new Date(value);
    return Number.isNaN(date.getTime()) ? "" : date.toLocaleString();
};

function Notifications() {
    const navigate = useNavigate();
    const [notifications, setNotifications] = useState([]);
    const [inboxCounts, setInboxCounts] = useState({ totalCount: 0, unreadCount: 0 });
    const [activeFilter, setActiveFilter] = useState("All");
    const [isLoading, setIsLoading] = useState(true);
    const [errorMessage, setErrorMessage] = useState("");
    const [busyId, setBusyId] = useState(null);
    const [isMarkingAll, setIsMarkingAll] = useState(false);

    const loadNotifications = useCallback(async () => {
        setIsLoading(true);
        setErrorMessage("");
        try {
            const response = await notificationApi.getMine();
            const inbox = response.data?.data ?? response.data?.Data ?? {};
            const items = Array.isArray(inbox.items ?? inbox.Items)
                ? (inbox.items ?? inbox.Items)
                : [];
            setNotifications(items);
            setInboxCounts({
                totalCount: Number(inbox.totalCount ?? inbox.TotalCount ?? items.length),
                unreadCount: Number(inbox.unreadCount ?? inbox.UnreadCount ?? items.filter((item) => !item.isRead).length),
            });
        } catch (error) {
            setErrorMessage(getErrorMessage(error));
        } finally {
            setIsLoading(false);
        }
    }, []);

    useEffect(() => {
        loadNotifications();
    }, [loadNotifications]);

    const unreadCount = inboxCounts.unreadCount;
    const totalCount = inboxCounts.totalCount;
    const readCount = Math.max(0, totalCount - unreadCount);
    const filteredNotifications = useMemo(() => notifications.filter((item) =>
        activeFilter === "Unread" ? !item.isRead : true
    ), [activeFilter, notifications]);

    const markAsRead = async (id) => {
        setBusyId(id);
        setErrorMessage("");
        try {
            await notificationApi.markAsRead(id);
            setNotifications((previous) => previous.map((item) =>
                item.id === id ? { ...item, isRead: true, readAt: new Date().toISOString() } : item
            ));
            setInboxCounts((previous) => ({
                ...previous,
                unreadCount: Math.max(0, previous.unreadCount - 1),
            }));
        } catch (error) {
            setErrorMessage(getErrorMessage(error));
            throw error;
        } finally {
            setBusyId(null);
        }
    };

    const handleOpenNotification = async (item) => {
        if (!item.isRead) {
            try {
                await markAsRead(item.id);
            } catch {
                // Keep navigation available even if the read receipt request fails.
            }
        }

        // Routes are authored by the backend. Restrict navigation to local app paths.
        if (typeof item.targetUrl === "string" &&
            item.targetUrl.startsWith("/") &&
            !item.targetUrl.startsWith("//")) {
            navigate(item.targetUrl);
        }
    };

    const markAllAsRead = async () => {
        setIsMarkingAll(true);
        setErrorMessage("");
        try {
            await notificationApi.markAllAsRead();
            const readAt = new Date().toISOString();
            setNotifications((previous) => previous.map((item) => ({
                ...item,
                isRead: true,
                readAt: item.readAt || readAt,
            })));
            setInboxCounts((previous) => ({ ...previous, unreadCount: 0 }));
        } catch (error) {
            setErrorMessage(getErrorMessage(error));
        } finally {
            setIsMarkingAll(false);
        }
    };

    const deleteNotification = async (id) => {
        setBusyId(id);
        setErrorMessage("");
        try {
            const deletedItem = notifications.find((item) => item.id === id);
            await notificationApi.delete(id);
            setNotifications((previous) => previous.filter((item) => item.id !== id));
            setInboxCounts((previous) => ({
                totalCount: Math.max(0, previous.totalCount - 1),
                unreadCount: Math.max(0, previous.unreadCount - (deletedItem && !deletedItem.isRead ? 1 : 0)),
            }));
        } catch (error) {
            setErrorMessage(getErrorMessage(error));
        } finally {
            setBusyId(null);
        }
    };

    return (
        <div className="notifications-page">
            <div className="notifications-header">
                <div>
                    <h1>Notifications</h1>
                    <p>Stay updated with your project activities and announcements.</p>
                </div>
                <div className="notifications-header-actions">
                    <button className="notification-refresh-btn" onClick={loadNotifications} disabled={isLoading}>
                        Refresh
                    </button>
                    <button
                        className="mark-all-btn"
                        onClick={markAllAsRead}
                        disabled={unreadCount === 0 || isMarkingAll || isLoading}
                    >
                        {isMarkingAll ? "Updating..." : "Mark all as read"}
                    </button>
                </div>
            </div>

            {errorMessage && (
                <div className="notification-error" role="alert">
                    <span>{errorMessage}</span>
                    <button type="button" onClick={loadNotifications}>Try again</button>
                </div>
            )}

            <div className="notification-summary">
                <div className="notification-summary-card">
                    <span>Total Notifications</span>
                    <h2>{totalCount}</h2>
                </div>
                <div className="notification-summary-card">
                    <span>Unread Notifications</span>
                    <h2>{unreadCount}</h2>
                </div>
                <div className="notification-summary-card">
                    <span>Read Notifications</span>
                    <h2>{readCount}</h2>
                </div>
            </div>

            <section className="notifications-panel">
                <div className="notifications-toolbar">
                    <div>
                        <h2>Recent Notifications</h2>
                        <p>You have {unreadCount} unread notifications.</p>
                    </div>
                    <div className="notification-filters">
                        { ["All", "Unread"].map((filter) => (
                            <button
                                key={filter}
                                className={activeFilter === filter ? "active" : ""}
                                onClick={() => setActiveFilter(filter)}
                                type="button"
                            >
                                {filter}
                                {filter === "Unread" && unreadCount > 0 && <span>{unreadCount}</span>}
                            </button>
                        )) }
                    </div>
                </div>

                <div className="notification-list" aria-live="polite">
                    {isLoading ? (
                        <div className="notification-empty">
                            <p>Loading notifications...</p>
                        </div>
                    ) : filteredNotifications.length > 0 ? (
                        filteredNotifications.map((item) => {
                            const category = (item.category || "System").toLowerCase();
                            return (
                                <div
                                    className={`notification-item ${!item.isRead ? "unread" : ""}`}
                                    key={item.id}
                                >
                                    <div className={`notification-icon ${category}`}>
                                        {categoryIcons[category] || "!"}
                                    </div>

                                    <button
                                        className="notification-content-button"
                                        type="button"
                                        onClick={() => handleOpenNotification(item)}
                                        disabled={busyId === item.id}
                                    >
                                        <span className="notification-title-row">
                                            <strong>{item.title}</strong>
                                            {!item.isRead && <span className="unread-dot" aria-label="Unread" />}
                                        </span>
                                        <span className="notification-message">{item.message}</span>
                                        <span className="notification-meta">
                                            <span>{item.category || "System"}</span>
                                            <span>{formatDate(item.createdAt)}</span>
                                        </span>
                                    </button>

                                    <div className="notification-actions">
                                        {!item.isRead && (
                                            <button
                                                type="button"
                                                onClick={() => markAsRead(item.id).catch(() => {})}
                                                disabled={busyId === item.id}
                                            >
                                                Mark as read
                                            </button>
                                        )}
                                        <button
                                            className="delete-notification-btn"
                                            type="button"
                                            onClick={() => deleteNotification(item.id)}
                                            disabled={busyId === item.id}
                                        >
                                            Delete
                                        </button>
                                    </div>
                                </div>
                            );
                        })
                    ) : (
                        <div className="notification-empty">
                            <h3>{activeFilter === "Unread" ? "No unread notifications" : "No notifications yet"}</h3>
                            <p>{activeFilter === "Unread" ? "You are all caught up!" : "Updates about your group, topics, milestones and defense schedule will appear here."}</p>
                        </div>
                    )}
                </div>
            </section>
        </div>
    );
}

export default Notifications;
