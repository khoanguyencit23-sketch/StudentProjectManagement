import { useState, useEffect } from "react";
import { gradingApi, topicApi } from "../../../services/api";
import "./grading.css";

export default function LecturerGrading() {
    const [topics, setTopics] = useState([]);
    const [selectedTopicId, setSelectedTopicId] = useState("");
    const [registrations, setRegistrations] = useState([]);
    const [topicGrades, setTopicGrades] = useState([]);
    const [loading, setLoading] = useState(false);
    const [error, setError] = useState("");
    const [successMsg, setSuccessMsg] = useState("");
    const [isGradeModalOpen, setIsGradeModalOpen] = useState(false);
    const [gradingTarget, setGradingTarget] = useState(null);
    const [manualScore, setManualScore] = useState("");
    const [gradeComment, setGradeComment] = useState("");
    const [submittingGrade, setSubmittingGrade] = useState(false);

    const loadTopics = async () => {
        try {
            const response = await topicApi.getTopics();
            const items = response.data?.data?.items || response.data?.items || response.data || [];
            setTopics(items);
            if (items.length > 0) setSelectedTopicId(items[0].id);
        } catch (err) {
            setError(err.response?.data?.message || "Failed to load topics.");
        }
    };

    const loadTopicData = async (topicId) => {
        setLoading(true);
        setError("");
        try {
            const [registrationsResponse, gradesResponse] = await Promise.all([
                topicApi.getRegistrations(topicId),
                gradingApi.getGradesByTopic(topicId)
            ]);
            const registrationsData = registrationsResponse.data?.data || registrationsResponse.data || [];
            const gradesData = gradesResponse.data?.data || gradesResponse.data || [];
            setRegistrations(registrationsData.filter(item => item.status === 1 || item.status === "Approved"));
            setTopicGrades(Array.isArray(gradesData) ? gradesData : []);
        } catch (err) {
            setError(err.response?.data?.message || "Failed to load registrations or grades.");
        } finally {
            setLoading(false);
        }
    };

    useEffect(() => {
        loadTopics();
    }, []);

    useEffect(() => {
        if (selectedTopicId) loadTopicData(selectedTopicId);
        else { setRegistrations([]); setTopicGrades([]); }
    }, [selectedTopicId]);

    const handleOpenGradeModal = (registration) => {
        const existingGrade = topicGrades.find(item => item.topicRegistrationId === registration.id);
        setGradingTarget({ registration, grade: existingGrade || null });
        setManualScore(existingGrade ? String(existingGrade.totalScore) : "");
        setGradeComment(existingGrade?.comment || "");
        setIsGradeModalOpen(true);
    };

    const handleSaveGrade = async (event) => {
        event.preventDefault();
        const score = Number(manualScore);
        if (manualScore === "" || !Number.isFinite(score) || score < 0 || score > 100) {
            setError("Enter one total score between 0 and 100.");
            return;
        }
        setSubmittingGrade(true);
        setError("");
        setSuccessMsg("");
        try {
            const payload = {
                topicRegistrationId: gradingTarget.registration.id,
                manualTotalScore: score,
                comment: gradeComment
            };
            if (gradingTarget.grade) {
                await gradingApi.updateGrade(gradingTarget.grade.id, { manualTotalScore: score, comment: gradeComment });
                setSuccessMsg("Grade updated successfully.");
            } else {
                await gradingApi.createGrade(payload);
                setSuccessMsg("Grade submitted successfully.");
            }
            setIsGradeModalOpen(false);
            await loadTopicData(selectedTopicId);
        } catch (err) {
            setError(err.response?.data?.message || "Failed to save grade.");
        } finally {
            setSubmittingGrade(false);
        }
    };

    const handleDeleteGrade = async (gradeId) => {
        if (!window.confirm("Delete your own unlocked evaluation?")) return;
        try {
            await gradingApi.deleteGrade(gradeId);
            setSuccessMsg("Grade deleted successfully.");
            await loadTopicData(selectedTopicId);
        } catch (err) {
            setError(err.response?.data?.message || "Failed to delete grade.");
        }
    };

    const getScoreBadgeClass = (score) => {
        if (score === null || score === undefined) return "none";
        if (score > 40) return "high";
        return "low";
    };

    return (
        <div className="lecturer-grading-page">
            <div className="lecturer-grading-header">
                <div>
                    <h1>Grading & Evaluation</h1>
                    <p>Submit one independent total score from 0 to 100 for each approved topic registration. Average above 40 is Pass.</p>
                </div>
            </div>
            {error && <div role="alert" style={{ padding: "12px 16px", background: "#fee2e2", color: "#b91c1c", borderRadius: "8px", marginBottom: "20px" }}>{error}</div>}
            {successMsg && <div role="status" style={{ padding: "12px 16px", background: "#dcfce7", color: "#15803d", borderRadius: "8px", marginBottom: "20px" }}>{successMsg}</div>}
            <div className="grading-card">
                <div className="topic-selector-row">
                    <label htmlFor="grading-topic-select">Select Capstone Topic:</label>
                    <select id="grading-topic-select" className="topic-select" value={selectedTopicId} onChange={(event) => setSelectedTopicId(event.target.value)}>
                        {topics.map(topic => <option key={topic.id} value={topic.id}>{topic.title}</option>)}
                    </select>
                </div>
                {loading ? <p style={{ color: "#64748b" }}>Loading students and grades...</p> : registrations.length === 0 ? (
                    <p style={{ color: "#64748b", padding: "20px 0" }}>No approved student registrations found for this topic.</p>
                ) : (
                    <table className="grading-table">
                        <thead><tr><th>Student</th><th>Email</th><th>Applied Date</th><th>Score</th><th>Evaluator</th><th>Actions</th></tr></thead>
                        <tbody>
                            {registrations.map(registration => {
                                const grade = topicGrades.find(item => item.topicRegistrationId === registration.id);
                                return (
                                    <tr key={registration.id}>
                                        <td><strong>{registration.studentName || "N/A"}</strong></td>
                                        <td style={{ color: "#64748b" }}>{registration.studentEmail || "N/A"}</td>
                                        <td>{new Date(registration.createdAt).toLocaleDateString()}</td>
                                        <td>{grade ? (
                                            <span className={`score-badge ${getScoreBadgeClass(grade.totalScore)}`}>
                                                {grade.totalScore.toFixed(2)} / 100 — {grade.totalScore > 40 ? "Pass threshold met" : "Below pass threshold"}
                                            </span>
                                        ) : <span className="score-badge none">Not Graded</span>}</td>
                                        <td style={{ color: "#64748b", fontSize: "13px" }}>{grade?.graderName || "—"}</td>
                                        <td>
                                            <button className="action-btn primary" onClick={() => handleOpenGradeModal(registration)}>{grade ? "Edit Grade" : "Grade"}</button>
                                            {grade && !grade.isLocked && <button className="action-btn danger" onClick={() => handleDeleteGrade(grade.id)}>Delete</button>}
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
                            <button className="modal-close-btn" onClick={() => setIsGradeModalOpen(false)}>✕</button>
                        </div>
                        <form onSubmit={handleSaveGrade}>
                            <p style={{ color: "#64748b", fontSize: "14px", marginTop: 0 }}>Topic: <strong>{gradingTarget.registration.topicTitle}</strong></p>
                            <div className="form-group" style={{ marginTop: "16px" }}>
                                <label htmlFor="grading-total-score">Total Score (0–100) *</label>
                                <input id="grading-total-score" type="number" step="0.01" min="0" max="100" required value={manualScore} onChange={(event) => setManualScore(event.target.value)} />
                            </div>
                            <div className="form-group" style={{ marginTop: "16px" }}>
                                <label htmlFor="grading-comment">Evaluation Comment / Feedback</label>
                                <textarea id="grading-comment" value={gradeComment} placeholder="Enter detailed feedback for the student..." onChange={(event) => setGradeComment(event.target.value)} />
                            </div>
                            <div className="modal-actions">
                                <button type="button" className="action-btn" style={{ background: "#f1f5f9", color: "#475569" }} onClick={() => setIsGradeModalOpen(false)}>Cancel</button>
                                <button type="submit" className="action-btn primary" disabled={submittingGrade}>{submittingGrade ? "Saving..." : "Save Grade"}</button>
                            </div>
                        </form>
                    </div>
                </div>
            )}
        </div>
    );
}