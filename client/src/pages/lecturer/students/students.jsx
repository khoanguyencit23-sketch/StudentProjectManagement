import { useState, useEffect } from "react";
import { topicApi } from "../../../services/api";
import "./students.css";

export default function LecturerStudents() {
    const [students, setStudents] = useState([]);
    const [loading, setLoading] = useState(true);
    const [error, setError] = useState("");
    const [searchTerm, setSearchTerm] = useState("");
    const [statusFilter, setStatusFilter] = useState("All");

    const loadSupervisedStudents = async () => {
        setLoading(true);
        setError("");
        try {
            const res = await topicApi.getAllApplications();
            const items = res.data?.data || res.data || [];
            // Lọc các sinh viên thuộc đề tài của giảng viên
            setStudents(items);
        } catch (err) {
            setError(err.response?.data?.message || "Failed to load supervised students.");
        } finally {
            setLoading(false);
        }
    };

    useEffect(() => {
        loadSupervisedStudents();
    }, []);

    const getStatusText = (status) => {
        if (status === 1 || status === "Approved") return "Approved";
        if (status === 2 || status === "Rejected") return "Rejected";
        return "Pending";
    };

    const filteredStudents = students.filter((item) => {
        const keyword = searchTerm.toLowerCase();
        const matchesSearch =
            (item.studentName && item.studentName.toLowerCase().includes(keyword)) ||
            (item.studentEmail && item.studentEmail.toLowerCase().includes(keyword)) ||
            (item.topicTitle && item.topicTitle.toLowerCase().includes(keyword));

        const statusStr = getStatusText(item.status);
        const matchesStatus = statusFilter === "All" || statusStr === statusFilter;

        return matchesSearch && matchesStatus;
    });

    const approvedCount = students.filter(s => getStatusText(s.status) === "Approved").length;
    const pendingCount = students.filter(s => getStatusText(s.status) === "Pending").length;
    const uniqueTopics = new Set(students.map(s => s.topicId)).size;

    return (
        <div className="lecturer-students-page">
            <div className="lecturer-students-header">
                <div>
                    <h1>Supervise Students</h1>
                    <p>Monitor students registered in your capstone topics and their application status.</p>
                </div>
            </div>

            {error && (
                <div style={{ padding: "12px 16px", background: "#fee2e2", color: "#b91c1c", borderRadius: "8px", marginBottom: "20px" }}>
                    {error}
                </div>
            )}

            <div className="lecturer-student-stats">
                <div className="lecturer-student-stat">
                    <span>Supervised Topics</span>
                    <strong>{uniqueTopics}</strong>
                </div>

                <div className="lecturer-student-stat">
                    <span>Active Supervised Students</span>
                    <strong style={{ color: "#16a34a" }}>{approvedCount}</strong>
                </div>

                <div className="lecturer-student-stat">
                    <span>Pending Applications</span>
                    <strong style={{ color: "#ea580c" }}>{pendingCount}</strong>
                </div>

                <div className="lecturer-student-stat">
                    <span>Total Applicants</span>
                    <strong>{students.length}</strong>
                </div>
            </div>

            <div style={{ background: "white", border: "1px solid #e2e8f0", borderRadius: "12px", padding: "24px" }}>
                <div style={{ display: "flex", justifyContent: "space-between", alignItems: "center", marginBottom: "20px", flexWrap: "wrap", gap: "15px" }}>
                    <div style={{ display: "flex", gap: "10px" }}>
                        {["All", "Approved", "Pending", "Rejected"].map(f => (
                            <button
                                key={f}
                                onClick={() => setStatusFilter(f)}
                                style={{
                                    padding: "6px 14px",
                                    borderRadius: "6px",
                                    fontSize: "13px",
                                    fontWeight: "600",
                                    border: "1px solid",
                                    cursor: "pointer",
                                    background: statusFilter === f ? "#2563eb" : "#f8fafc",
                                    color: statusFilter === f ? "white" : "#475569",
                                    borderColor: statusFilter === f ? "#2563eb" : "#cbd5e1"
                                }}
                            >
                                {f}
                            </button>
                        ))}
                    </div>

                    <input
                        type="text"
                        placeholder="Search student or topic..."
                        value={searchTerm}
                        onChange={(e) => setSearchTerm(e.target.value)}
                        style={{ padding: "8px 12px", border: "1px solid #cbd5e1", borderRadius: "6px", width: "260px" }}
                    />
                </div>

                {loading ? (
                    <p style={{ color: "#64748b" }}>Loading students...</p>
                ) : filteredStudents.length === 0 ? (
                    <p style={{ color: "#64748b", padding: "20px 0", textAlign: "center" }}>
                        No supervised student records found.
                    </p>
                ) : (
                    <table style={{ width: "100%", borderCollapse: "collapse" }}>
                        <thead>
                            <tr style={{ background: "#f8fafc", color: "#475569", fontSize: "13px", textAlign: "left" }}>
                                <th style={{ padding: "12px 14px", borderBottom: "1px solid #e2e8f0" }}>Student</th>
                                <th style={{ padding: "12px 14px", borderBottom: "1px solid #e2e8f0" }}>Email</th>
                                <th style={{ padding: "12px 14px", borderBottom: "1px solid #e2e8f0" }}>Applied Topic</th>
                                <th style={{ padding: "12px 14px", borderBottom: "1px solid #e2e8f0" }}>Registered Date</th>
                                <th style={{ padding: "12px 14px", borderBottom: "1px solid #e2e8f0" }}>Status</th>
                            </tr>
                        </thead>
                        <tbody>
                            {filteredStudents.map((s) => {
                                const statusStr = getStatusText(s.status);
                                return (
                                    <tr key={s.id} style={{ borderBottom: "1px solid #f1f5f9", fontSize: "14px" }}>
                                        <td style={{ padding: "12px 14px" }}><strong>{s.studentName}</strong></td>
                                        <td style={{ padding: "12px 14px", color: "#64748b" }}>{s.studentEmail}</td>
                                        <td style={{ padding: "12px 14px" }}>{s.topicTitle}</td>
                                        <td style={{ padding: "12px 14px", color: "#64748b" }}>
                                            {new Date(s.createdAt).toLocaleDateString()}
                                        </td>
                                        <td style={{ padding: "12px 14px" }}>
                                            <span style={{
                                                padding: "3px 8px",
                                                borderRadius: "4px",
                                                fontSize: "12px",
                                                fontWeight: "600",
                                                background: statusStr === "Approved" ? "#dcfce7" : statusStr === "Rejected" ? "#fee2e2" : "#fef9c3",
                                                color: statusStr === "Approved" ? "#15803d" : statusStr === "Rejected" ? "#b91c1c" : "#854d0e"
                                            }}>
                                                {statusStr}
                                            </span>
                                        </td>
                                    </tr>
                                );
                            })}
                        </tbody>
                    </table>
                )}
            </div>
        </div>
    );
}
