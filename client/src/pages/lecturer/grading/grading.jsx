import { useState, useEffect } from "react";
import { defenseApi, gradingApi, topicApi } from "../../../services/api";
import "./grading.css";

export default function LecturerGrading() {
    const [activeTab, setActiveTab] = useState("grades"); // "grades" or "criteria"
    const [topics, setTopics] = useState([]);
    const [selectedTopicId, setSelectedTopicId] = useState("");
    const [registrations, setRegistrations] = useState([]);
    const [topicGrades, setTopicGrades] = useState([]);
    const [criteriaList, setCriteriaList] = useState([]);
    const [loading, setLoading] = useState(false);
    const [error, setError] = useState("");
    const [successMsg, setSuccessMsg] = useState("");
    const currentUser = JSON.parse(localStorage.getItem("user") || "{}");
    const currentUserId = currentUser.userId;

    // Grading Modal State
    const [isGradeModalOpen, setIsGradeModalOpen] = useState(false);
    const [gradingTarget, setGradingTarget] = useState(null); // { registration, grade }
    const [gradingDetails, setGradingDetails] = useState({}); // { [criteriaId]: score }
    const [manualScore, setManualScore] = useState("");
    const [gradeComment, setGradeComment] = useState("");
    const [submittingGrade, setSubmittingGrade] = useState(false);

    // Criteria Modal State
    const [isCriteriaModalOpen, setIsCriteriaModalOpen] = useState(false);
    const [editingCriteria, setEditingCriteria] = useState(null);
    const [criteriaName, setCriteriaName] = useState("");
    const [criteriaDescription, setCriteriaDescription] = useState("");
    const [criteriaMaxScore, setCriteriaMaxScore] = useState(10);
    const [criteriaWeight, setCriteriaWeight] = useState(1);
    const [submittingCriteria, setSubmittingCriteria] = useState(false);

    const loadTopics = async () => {
        try {
            // Lecturer access is derived from actual committee assignments or supervision,
            // not the public topic catalogue (which intentionally excludes some defense topics).
            const res = await defenseApi.getCommittees();
            const committees = res.data?.data || res.data || [];
            const topicMap = new Map();
            committees.forEach((committee) => {
                (committee.slots || []).forEach((slot) => {
                    if (slot.topicId && slot.status?.toLowerCase() !== "cancelled") {
                        topicMap.set(slot.topicId, { id: slot.topicId, title: slot.topicTitle || "Defense topic" });
                    }
                });
            });
            const items = Array.from(topicMap.values());
            setTopics(items);
            if (items.length > 0) setSelectedTopicId(items[0].id);
            else setSelectedTopicId("");
        } catch (err) {
            setError(err.response?.data?.message || "Failed to load assigned defense topics.");
        }
    };

    const loadCriteria = async () => {
        try {
            const res = await gradingApi.getCriteria();
            const data = res.data?.data || res.data || [];
            setCriteriaList(data);
        } catch (err) {
            console.error("Failed to load criteria:", err);
        }
    };

    const loadTopicData = async (topicId) => {
        setLoading(true);
        setError("");
        try {
            const [regRes, gradesRes, committeeRes] = await Promise.all([
                topicApi.getRegistrations(topicId),
                gradingApi.getGradesByTopic(topicId).catch(() => ({ data: [] })),
                defenseApi.getCommittees()
            ]);

            const regs = regRes.data?.data || regRes.data || [];
            const approvedRegs = regs.filter(r => r.status === 1 || r.status === "Approved");
            const committees = committeeRes.data?.data || committeeRes.data || [];
            const scheduledRosterByRegistration = new Map();
            committees.forEach((committee) => {
                (committee.slots || []).forEach((slot) => {
                    if (slot.topicId !== topicId || slot.status?.toLowerCase() === "cancelled") return;
                    const roster = (slot.studentResults || []).map((result) => ({
                        studentId: result.studentId,
                        fullName: result.studentName,
                        email: "",
                        attendanceStatus: result.attendanceStatus,
                        isFinalLocked: result.isFinalLocked
                    }));
                    if (roster.length > 0) scheduledRosterByRegistration.set(slot.topicRegistrationId, roster);
                });
            });

            // Use the frozen defense roster instead of live GroupMember rows so former
            // members who were scheduled remain gradeable, and late additions are excluded.
            const registrationsWithRoster = approvedRegs.map((registration) => ({
                ...registration,
                studentMembers: scheduledRosterByRegistration.get(registration.id) || []
            })).filter((registration) => registration.studentMembers.length > 0);
            setRegistrations(registrationsWithRoster);

            const grades = gradesRes.data?.data || gradesRes.data || [];
            setTopicGrades(grades);
        } catch (err) {
            setError(err.response?.data?.message || "Failed to load registrations or grades.");
        } finally {
            setLoading(false);
        }
    };

    useEffect(() => {
        loadTopics();
        loadCriteria();
    }, []);

    useEffect(() => {
        if (selectedTopicId) {
            loadTopicData(selectedTopicId);
        } else {
            setRegistrations([]);
            setTopicGrades([]);
        }
    }, [selectedTopicId]);

    // Open Grade Modal
    const handleOpenGradeModal = (reg, student) => {
        const existingGrade = topicGrades.find(g => g.topicRegistrationId === reg.id && g.studentId === student.studentId && g.gradedBy === currentUserId);
        setGradingTarget({ registration: reg, student, grade: existingGrade });
        setGradeComment(existingGrade?.comment || "");

        if (existingGrade && existingGrade.details?.length > 0) {
            const detailsMap = {};
            existingGrade.details.forEach(d => {
                detailsMap[d.criteriaId] = d.score;
            });
            setGradingDetails(detailsMap);
            setManualScore("");
        } else if (existingGrade) {
            setManualScore(existingGrade.totalScore);
            setGradingDetails({});
        } else {
            setManualScore("");
            setGradingDetails({});
        }

        setIsGradeModalOpen(true);
    };

    const handleSaveGrade = async (e) => {
        e.preventDefault();
        setSubmittingGrade(true);
        setError("");
        setSuccessMsg("");

        try {
            const detailsArray = Object.keys(gradingDetails)
                .filter(cId => gradingDetails[cId] !== "" && !isNaN(gradingDetails[cId]))
                .map(cId => ({
                    criteriaId: cId,
                    score: parseFloat(gradingDetails[cId]),
                    comment: ""
                }));

            const payload = {
                topicRegistrationId: gradingTarget.registration.id,
                studentId: gradingTarget.student.studentId,
                details: detailsArray,
                manualTotalScore: detailsArray.length === 0 && manualScore !== "" ? parseFloat(manualScore) : null,
                comment: gradeComment
            };

            if (gradingTarget.grade) {
                // Update
                await gradingApi.updateGrade(gradingTarget.grade.id, {
                    details: payload.details,
                    manualTotalScore: payload.manualTotalScore,
                    comment: payload.comment
                });
                setSuccessMsg("Grade updated successfully.");
            } else {
                // Create
                await gradingApi.createGrade(payload);
                setSuccessMsg("Grade created successfully.");
            }

            setIsGradeModalOpen(false);
            loadTopicData(selectedTopicId);
        } catch (err) {
            setError(err.response?.data?.message || "Failed to save grade.");
        } finally {
            setSubmittingGrade(false);
        }
    };

    const handleLockGrade = async (gradeId) => {
        try {
            await gradingApi.lockGrade(gradeId);
            setSuccessMsg("Your evaluation has been locked.");
            await loadTopicData(selectedTopicId);
        } catch (err) {
            setError(err.response?.data?.message || "Unable to lock your evaluation.");
        }
    };

    const handleDeleteGrade = async (gradeId) => {
        try {
            await gradingApi.deleteGrade(gradeId);
            setSuccessMsg("Grade deleted successfully.");
            loadTopicData(selectedTopicId);
        } catch (err) {
            setError(err.response?.data?.message || "Failed to delete grade.");
        }
    };

    // Criteria handlers
    const handleOpenCriteriaModal = (criteria = null) => {
        setEditingCriteria(criteria);
        if (criteria) {
            setCriteriaName(criteria.name);
            setCriteriaDescription(criteria.description || "");
            setCriteriaMaxScore(criteria.maxScore);
            setCriteriaWeight(criteria.weight);
        } else {
            setCriteriaName("");
            setCriteriaDescription("");
            setCriteriaMaxScore(10);
            setCriteriaWeight(1);
        }
        setIsCriteriaModalOpen(true);
    };

    const handleSaveCriteria = async (e) => {
        e.preventDefault();
        setSubmittingCriteria(true);
        setError("");
        setSuccessMsg("");

        try {
            const payload = {
                name: criteriaName,
                description: criteriaDescription,
                maxScore: parseFloat(criteriaMaxScore),
                weight: parseFloat(criteriaWeight)
            };

            if (editingCriteria) {
                await gradingApi.updateCriteria(editingCriteria.id, payload);
                setSuccessMsg("Criteria updated successfully.");
            } else {
                await gradingApi.createCriteria(payload);
                setSuccessMsg("Criteria created successfully.");
            }

            setIsCriteriaModalOpen(false);
            loadCriteria();
        } catch (err) {
            setError(err.response?.data?.message || "Failed to save criteria.");
        } finally {
            setSubmittingCriteria(false);
        }
    };

    const handleDeleteCriteria = async (id) => {
        try {
            await gradingApi.deleteCriteria(id);
            setSuccessMsg("Criteria deleted successfully.");
            loadCriteria();
        } catch (err) {
            setError(err.response?.data?.message || "Failed to delete criteria.");
        }
    };

    const getScoreBadgeClass = (score) => {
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
                    <p>Evaluate approved student project registrations and manage scoring criteria.</p>
                </div>
            </div>

            {error && (
                <div style={{ padding: "12px 16px", background: "#fee2e2", color: "#b91c1c", borderRadius: "8px", marginBottom: "20px" }}>
                    {error}
                </div>
            )}
            {successMsg && (
                <div style={{ padding: "12px 16px", background: "#dcfce7", color: "#15803d", borderRadius: "8px", marginBottom: "20px" }}>
                    {successMsg}
                </div>
            )}

            <div className="grading-tabs">
                <button
                    className={`grading-tab-btn ${activeTab === "grades" ? "active" : ""}`}
                    onClick={() => setActiveTab("grades")}
                >
                    Grade Students
                </button>
                <button
                    className={`grading-tab-btn ${activeTab === "criteria" ? "active" : ""}`}
                    onClick={() => setActiveTab("criteria")}
                >
                    Evaluation Criteria ({criteriaList.length})
                </button>
            </div>

            {activeTab === "grades" && (
                <div className="grading-card">
                    <div className="topic-selector-row">
                        <label>Select Capstone Topic:</label>
                        <select
                            className="topic-select"
                            value={selectedTopicId}
                            onChange={(e) => setSelectedTopicId(e.target.value)}
                        >
                            {topics.map(t => (
                                <option key={t.id} value={t.id}>
                                    {t.title}
                                </option>
                            ))}
                        </select>
                    </div>

                    {loading ? (
                        <p style={{ color: "#64748b" }}>Loading students and grades...</p>
                    ) : registrations.length === 0 ? (
                        <p style={{ color: "#64748b", padding: "20px 0" }}>
                            No approved student registrations found for this topic.
                        </p>
                    ) : (
                        <table className="grading-table">
                            <thead>
                                <tr>
                                    <th>Student</th>
                                    <th>Group / Registration</th>
                                    <th>Evaluation scores (0–100)</th>
                                    <th>My evaluation</th>
                                    <th>Actions</th>
                                </tr>
                            </thead>
                            <tbody>
                                {registrations.flatMap((reg) => {
                                    const students = reg.studentMembers?.length
                                        ? reg.studentMembers
                                        : [{ studentId: reg.studentId, fullName: reg.studentName, email: reg.studentEmail }];
                                    return students.map((student) => {
                                        const gradesForStudent = topicGrades.filter((g) => g.topicRegistrationId === reg.id && g.studentId === student.studentId);
                                        const myGrade = gradesForStudent.find((g) => g.gradedBy === currentUserId);
                                        return (
                                            <tr key={`${reg.id}-${student.studentId}`}>
                                                <td><strong>{student.fullName || reg.studentName || "N/A"}</strong><div style={{ color: "#64748b", fontSize: 12 }}>{student.email || ""}</div></td>
                                                <td>{reg.groupName || "Individual"}<div style={{ color: "#64748b", fontSize: 12 }}>{reg.topicTitle || ""}</div></td>
                                                <td>
                                                    {gradesForStudent.length === 0 ? <span className="score-badge none">No grades yet</span> : (
                                                        <div style={{ display: "grid", gap: 3, fontSize: 12 }}>
                                                            {["Supervisor", "Chairman", "Reviewer"].map((role) => {
                                                                const grade = gradesForStudent.find((item) => item.evaluationType === role);
                                                                return <span key={role} style={{ color: grade ? "#334155" : "#94a3b8" }}>{role}: {grade ? `${Number(grade.totalScore).toFixed(2)}${grade.isLocked ? " · Locked" : ""}` : "Pending"}</span>;
                                                            })}
                                                        </div>
                                                    )}
                                                </td>
                                                <td>
                                                    {myGrade ? <span className={`score-badge ${getScoreBadgeClass(myGrade.totalScore)}`}>{Number(myGrade.totalScore).toFixed(2)} / 100</span> : <span className="score-badge none">Not entered</span>}
                                                </td>
                                                <td>
                                                    {!myGrade ? (
                                                        <button className="action-btn primary" onClick={() => handleOpenGradeModal(reg, student)}>Enter grade</button>
                                                    ) : (
                                                        <div style={{ display: "flex", gap: 6, flexWrap: "wrap" }}>
                                                            {!myGrade.isLocked && !myGrade.isSystemGenerated && <button className="action-btn primary" onClick={() => handleOpenGradeModal(reg, student)}>Edit</button>}
                                                            {!myGrade.isLocked && !myGrade.isSystemGenerated && <button className="action-btn" onClick={() => handleLockGrade(myGrade.id)}>Lock</button>}
                                                            {myGrade.isLocked && <span className="score-badge">Locked</span>}
                                                            {!myGrade.isLocked && !myGrade.isSystemGenerated && <button className="action-btn danger" onClick={() => handleDeleteGrade(myGrade.id)}>Delete</button>}
                                                        </div>
                                                    )}
                                                </td>
                                            </tr>
                                        );
                                    });
                                })}
                            </tbody>
                        </table>
                    )}
                </div>
            )}

            {activeTab === "criteria" && (
                <div className="grading-card">
                    <div style={{ display: "flex", justifyContent: "space-between", alignItems: "center", marginBottom: "20px" }}>
                        <h3 style={{ margin: 0, color: "#1e293b" }}>Standard Evaluation Criteria</h3>
                        <button
                            className="action-btn primary"
                            style={{ padding: "8px 16px" }}
                            onClick={() => handleOpenCriteriaModal(null)}
                        >
                            + Add Criterion
                        </button>
                    </div>

                    {criteriaList.length === 0 ? (
                        <p style={{ color: "#64748b" }}>No evaluation criteria created yet.</p>
                    ) : (
                        <table className="grading-table">
                            <thead>
                                <tr>
                                    <th>Name</th>
                                    <th>Description</th>
                                    <th>Max Score</th>
                                    <th>Weight</th>
                                    <th>Actions</th>
                                </tr>
                            </thead>
                            <tbody>
                                {criteriaList.map(c => (
                                    <tr key={c.id}>
                                        <td><strong>{c.name}</strong></td>
                                        <td style={{ color: "#64748b" }}>{c.description || "—"}</td>
                                        <td>{c.maxScore}</td>
                                        <td>{c.weight}</td>
                                        <td>
                                            <button
                                                className="action-btn primary"
                                                onClick={() => handleOpenCriteriaModal(c)}
                                            >
                                                Edit
                                            </button>
                                            <button
                                                className="action-btn danger"
                                                onClick={() => handleDeleteCriteria(c.id)}
                                            >
                                                Delete
                                            </button>
                                        </td>
                                    </tr>
                                ))}
                            </tbody>
                        </table>
                    )}
                </div>
            )}

            {/* Modal Grade Student */}
            {isGradeModalOpen && gradingTarget && (
                <div className="modal-overlay">
                    <div className="modal-content">
                        <div className="modal-header">
                            <h2>Evaluate: {gradingTarget.student.fullName}</h2>
                            <button className="modal-close-btn" onClick={() => setIsGradeModalOpen(false)}>✕</button>
                        </div>
                        <form onSubmit={handleSaveGrade}>
                            <p style={{ color: "#64748b", fontSize: "14px", marginTop: 0 }}>
                                Topic: <strong>{gradingTarget.registration.topicTitle}</strong> · Student ID: {gradingTarget.student.studentId}
                            </p>

                            {criteriaList.length > 0 ? (
                                <>
                                    <h4 style={{ color: "#1e293b", margin: "16px 0 8px 0" }}>Score by Criteria:</h4>
                                    {criteriaList.map(c => (
                                        <div key={c.id} className="criteria-score-row">
                                            <div>
                                                <strong>{c.name}</strong> (Weight: {c.weight})
                                                <div style={{ fontSize: "12px", color: "#64748b" }}>{c.description}</div>
                                            </div>
                                            <div style={{ display: "flex", alignItems: "center", gap: "6px" }}>
                                                <input
                                                    type="number"
                                                    step="0.1"
                                                    min="0"
                                                    max={c.maxScore}
                                                    style={{ width: "80px", padding: "6px", textAlign: "right" }}
                                                    value={gradingDetails[c.id] ?? ""}
                                                    onChange={(e) => setGradingDetails({ ...gradingDetails, [c.id]: e.target.value })}
                                                />
                                                <span style={{ fontSize: "13px", color: "#64748b" }}>/ {c.maxScore}</span>
                                            </div>
                                        </div>
                                    ))}
                                </>
                            ) : (
                                <div className="form-group" style={{ marginTop: "16px" }}>
                                    <label>Total Score (0–100) *</label>
                                    <input
                                        type="number"
                                        step="0.1"
                                        min="0"
                                        max="100"
                                        required
                                        value={manualScore}
                                        onChange={(e) => setManualScore(e.target.value)}
                                    />
                                </div>
                            )}

                            <div className="form-group" style={{ marginTop: "16px" }}>
                                <label>Evaluation Comment / Feedback</label>
                                <textarea
                                    value={gradeComment}
                                    placeholder="Enter detailed feedback for the student..."
                                    onChange={(e) => setGradeComment(e.target.value)}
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
                                <button
                                    type="submit"
                                    className="action-btn primary"
                                    disabled={submittingGrade}
                                >
                                    {submittingGrade ? "Saving..." : "Save Grade"}
                                </button>
                            </div>
                        </form>
                    </div>
                </div>
            )}

            {/* Modal Add/Edit Criteria */}
            {isCriteriaModalOpen && (
                <div className="modal-overlay">
                    <div className="modal-content">
                        <div className="modal-header">
                            <h2>{editingCriteria ? "Edit Criteria" : "New Evaluation Criteria"}</h2>
                            <button className="modal-close-btn" onClick={() => setIsCriteriaModalOpen(false)}>✕</button>
                        </div>
                        <form onSubmit={handleSaveCriteria}>
                            <div className="form-group">
                                <label>Criterion Name *</label>
                                <input
                                    type="text"
                                    required
                                    value={criteriaName}
                                    onChange={(e) => setCriteriaName(e.target.value)}
                                    placeholder="e.g. System Design, Final Presentation"
                                />
                            </div>
                            <div className="form-group">
                                <label>Description</label>
                                <textarea
                                    value={criteriaDescription}
                                    onChange={(e) => setCriteriaDescription(e.target.value)}
                                    placeholder="Guidelines for evaluating this criterion..."
                                />
                            </div>
                            <div style={{ display: "grid", gridTemplateColumns: "1fr 1fr", gap: "15px" }}>
                                <div className="form-group">
                                    <label>Max Score *</label>
                                    <input
                                        type="number"
                                        min="1"
                                        step="1"
                                        required
                                        value={criteriaMaxScore}
                                        onChange={(e) => setCriteriaMaxScore(e.target.value)}
                                    />
                                </div>
                                <div className="form-group">
                                    <label>Weight (Trọng số) *</label>
                                    <input
                                        type="number"
                                        min="0.1"
                                        step="0.1"
                                        required
                                        value={criteriaWeight}
                                        onChange={(e) => setCriteriaWeight(e.target.value)}
                                    />
                                </div>
                            </div>
                            <div className="modal-actions">
                                <button
                                    type="button"
                                    className="action-btn"
                                    style={{ background: "#f1f5f9", color: "#475569" }}
                                    onClick={() => setIsCriteriaModalOpen(false)}
                                >
                                    Cancel
                                </button>
                                <button
                                    type="submit"
                                    className="action-btn primary"
                                    disabled={submittingCriteria}
                                >
                                    {submittingCriteria ? "Saving..." : "Save Criterion"}
                                </button>
                            </div>
                        </form>
                    </div>
                </div>
            )}
        </div>
    );
}
