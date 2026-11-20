import { useCallback, useEffect, useState } from "react";
import { gradingApi, topicApi } from "../../../services/api";
import "./grading.css";

const unwrap = (response) => response?.data?.data ?? response?.data ?? [];

export default function LecturerGrading() {
    const [topics, setTopics] = useState([]);
    const [selectedTopicId, setSelectedTopicId] = useState("");
    const [registrations, setRegistrations] = useState([]);
    const [myGrades, setMyGrades] = useState([]);
    const [loading, setLoading] = useState(false);
    const [error, setError] = useState("");
    const [successMsg, setSuccessMsg] = useState("");

    const [isGradeModalOpen, setIsGradeModalOpen] = useState(false);
    const [gradingTarget, setGradingTarget] = useState(null);
    const [manualScore, setManualScore] = useState("");
    const [gradeComment, setGradeComment] = useState("");
    const [submittingGrade, setSubmittingGrade] = useState(false);

    const loadTopics = useCallback(async () => {
        try {
            const response = await topicApi.getTopics();
            const items = unwrap(response)?.items ?? unwrap(response) ?? [];
            setTopics(Array.isArray(items) ? items : []);
            if (Array.isArray(items) && items.length > 0) {
                setSelectedTopicId((current) => current || items[0].id);
            }
        } catch (requestError) {
            setError(requestError.response?.data?.message || "Failed to load topics.");
        }
    }, []);

    const loadTopicData = useCallback(async (topicId) => {
        if (!topicId) {
            setRegistrations([]);
            setMyGrades([]);
            return;
        }

        setLoading(true);
        setError("");
        try {
            const [registrationResponse, gradesResponse] = await Promise.all([
                topicApi.getRegistrations(topicId),
                gradingApi.getMyGradesByTopic(topicId),
            ]);

            const registrationItems = unwrap(registrationResponse);
            const gradeItems = unwrap(gradesResponse);
            setRegistrations(
                (Array.isArray(registrationItems) ? registrationItems : [])
                    .filter((item) => item.status === 1 || item.status === "Approved")
            );
            setMyGrades(Array.isArray(gradeItems) ? gradeItems : []);
        } catch (requestError) {
            setError(requestError.response?.data?.message || "Failed to load the approved roster or your grades.");
            setRegistrations([]);
            setMyGrades([]);
        } finally {
            setLoading(false);
        }
    }, []);

    useEffect(() => {
        loadTopics();
    }, [loadTopics]);

    useEffect(() => {
        loadTopicData(selectedTopicId);
    }, [selectedTopicId, loadTopicData]);

    const handleOpenGradeModal = (registration) => {
        const existingGrade = myGrades.find(
            (grade) => grade.topicRegistrationId === registration.id &&
                grade.studentId === registration.studentId
        );

        setGradingTarget({ registration, grade: existingGrade ?? null });
        setManualScore(existingGrade ? String(existingGrade.totalScore) : "");
        setGradeComment(existingGrade?.comment || "");
        setIsGradeModalOpen(true);
    };

    const handleSaveGrade = async (event) => {
        event.preventDefault();
        if (!gradingTarget) return;

        const score = Number(manualScore);
        if (!Number.isFinite(score) || score < 0 || score > 100) {
            setError("Enter one total score from 0 to 100.");
            return;
        }

        setSubmittingGrade(true);
        setError("");
        setSuccessMsg("");
        try {
            const payload = {
                topicRegistrationId: gradingTarget.registration.id,
                studentId: gradingTarget.registration.studentId,
                manualTotalScore: score,
                comment: gradeComment.trim() || null,
            };

            if (gradingTarget.grade) {
                await gradingApi.updateGrade(gradingTarget.grade.id, {
                    manualTotalScore: payload.manualTotalScore,
                    comment: payload.comment,
                });
                setSuccessMsg("Your grade was updated successfully.");
            } else {
                await gradingApi.createGrade(payload);
                setSuccessMsg("Your grade was submitted successfully.");
            }

            setIsGradeModalOpen(false);
            await loadTopicData(selectedTopicId);
        } catch (requestError) {
            setError(requestError.response?.data?.message || "Failed to save your grade.");
        } finally {
            setSubmittingGrade(false);
        }
    };

    const handleDeleteGrade = async (gradeId) => {
        if (!window.confirm("Delete your unlocked grade?")) return;
        setError("");
        setSuccessMsg("");
        try {
            await gradingApi.deleteGrade(gradeId);
            setSuccessMsg("Your grade was deleted.");
            await loadTopicData(selectedTopicId);
        } catch (requestError) {
            setError(requestError.response?.data?.message || "Failed to delete your grade.");
        }
    };

    const scoreClass = (score) => {
        if (score === null || score === undefined) return "none";
        if (score > 70) return "high";
        if (score > 40) return "medium";
        return "low";
    };

    return (
        <div className="lecturer-grading-page">
            <div className="lecturer-grading-header">
                <div>
                    <h1>Grading & Evaluation</h1>
                    <p>Submit one independent total score for each assigned student (0–100).</p>
                </div>
            </div>

            {error && (
                <div role="alert" style={{ padding: "12px 16px", background: "#fee2e2", color: "#b91c1c", borderRadius: 8, marginBottom: 20 }}>
                    {error}
                </div>
            )}
            {successMsg && (
                <div role="status" style={{ padding: "12px 16px", background: "#dcfce7", color: "#15803d", borderRadius: 8, marginBottom: 20 }}>
                    {successMsg}
                </div>
            )}

            <div className="grading-card">
                <div className="topic-selector-row">
                    <label htmlFor="grading-topic-select">Select Capstone Topic:</label>
                    <select
                        id="grading-topic-select"
                        className="topic-select"
                        value={selectedTopicId}
                        onChange={(event) => setSelectedTopicId(event.target.value)}
                    >
                        {topics.map((topic) => (
                            <option key={topic.id} value={topic.id}>{topic.title}</option>
                        ))}
                    </select>
                    <button type="button" className="action-btn" onClick={() => loadTopicData(selectedTopicId)} disabled={loading}>
                        Refresh
                    </button>
                </div>

                {loading ? (
                    <p style={{ color: "#64748b" }}>Loading assigned students and your grades...</p>
                ) : registrations.length === 0 ? (
                    <p style={{ color: "#64748b", padding: "20px 0" }}>
                        No approved student registrations are available for this topic.
                    </p>
                ) : (
                    <table className="grading-table">
                        <thead>
                            <tr>
                                <th>Student</th>
                                <th>Email</th>
                                <th>Applied Date</th>
                                <th>Your Score</th>
                                <th>Evaluation</th>
                                <th>Actions</th>
                            </tr>
                        </thead>
                        <tbody>
                            {registrations.map((registration) => {
                                const grade = myGrades.find(
                                    (item) => item.topicRegistrationId === registration.id &&
                                        item.studentId === registration.studentId
                                );
                                return (
                                    <tr key={registration.id}>
                                        <td><strong>{registration.studentName || "N/A"}</strong></td>
                                        <td style={{ color: "#64748b" }}>{registration.studentEmail || "N/A"}</td>
                                        <td>{registration.createdAt ? new Date(registration.createdAt).toLocaleDateString() : "—"}</td>
                                        <td>
                                            {grade ? (
                                                <span className={`score-badge ${scoreClass(grade.totalScore)}`}>
                                                    {Number(grade.totalScore).toFixed(2)} / 100
                                                </span>
                                            ) : (
                                                <span className="score-badge none">Not Graded</span>
                                            )}
                                        </td>
                                        <td style={{ color: "#64748b", fontSize: 13 }}>
                                            {grade?.evaluationType || "—"} {grade?.isLocked ? "· Locked" : ""}
                                        </td>
                                        <td>
                                            <button
                                                className="action-btn primary"
                                                disabled={Boolean(grade?.isLocked)}
                                                onClick={() => handleOpenGradeModal(registration)}
                                            >
                                                {grade ? "Edit Your Grade" : "Grade"}
                                            </button>
                                            {grade && !grade.isLocked && (
                                                <button
                                                    className="action-btn danger"
                                                    onClick={() => handleDeleteGrade(grade.id)}
                                                >
                                                    Delete
                                                </button>
                                            )}
                                        </td>
                                    </tr>
                                );
                            })}
                        </tbody>
                    </table>
                )}
            </div>

            {isGradeModalOpen && gradingTarget && (
                <div className="modal-overlay">
                    <div className="modal-content">
                        <div className="modal-header">
                            <h2>Evaluate: {gradingTarget.registration.studentName}</h2>
                            <button className="modal-close-btn" type="button" onClick={() => setIsGradeModalOpen(false)}>✕</button>
                        </div>
                        <form onSubmit={handleSaveGrade}>
                            <p style={{ color: "#64748b", fontSize: 14, marginTop: 0 }}>
                                Topic: <strong>{gradingTarget.registration.topicTitle}</strong>
                            </p>

                            <div className="form-group" style={{ marginTop: 16 }}>
                                <label htmlFor="grading-total-score">Total Score (0–100) *</label>
                                <input
                                    id="grading-total-score"
                                    type="number"
                                    step="0.1"
                                    min="0"
                                    max="100"
                                    required
                                    value={manualScore}
                                    onChange={(event) => setManualScore(event.target.value)}
                                />
                            </div>

                            <div className="form-group" style={{ marginTop: 16 }}>
                                <label htmlFor="grading-comment">Evaluation Comment / Feedback</label>
                                <textarea
                                    id="grading-comment"
                                    value={gradeComment}
                                    maxLength={1000}
                                    placeholder="Enter feedback for the student..."
                                    onChange={(event) => setGradeComment(event.target.value)}
                                />
                            </div>

                            <div className="modal-actions">
                                <button
                                    type="button"
                                    className="action-btn"
                                    style={{ background: "#f1f5f9", color: "#475569" }}
                                    onClick={() => setIsGradeModalOpen(false)}
                                >
                                    Cancel
                                </button>
                                <button type="submit" className="action-btn primary" disabled={submittingGrade}>
                                    {submittingGrade ? "Saving..." : "Save Total Score"}
                                </button>
                            </div>
                        </form>
                    </div>
                </div>
            )}
        </div>
    );
}
