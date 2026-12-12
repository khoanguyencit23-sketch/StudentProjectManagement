import axios from "axios";

const api = axios.create({
    baseURL: import.meta.env.VITE_API_BASE_URL || "",
    headers: { "Content-Type": "application/json" },
});

api.interceptors.request.use(
    (config) => {
        const token = localStorage.getItem("accessToken");
        if (token) config.headers.Authorization = `Bearer ${token}`;
        return config;
    },
    (error) => Promise.reject(error)
);

let isRefreshing = false;
let failedQueue = [];

const processQueue = (error, token = null) => {
    failedQueue.forEach((pending) => error ? pending.reject(error) : pending.resolve(token));
    failedQueue = [];
};

const clearClientSession = () => {
    localStorage.removeItem("accessToken");
    localStorage.removeItem("refreshToken");
    localStorage.removeItem("user");
    delete api.defaults.headers.common.Authorization;
    if (typeof window !== "undefined") {
        window.dispatchEvent(new Event("cpms:auth-expired"));
    }
};

const isAuthenticationEndpoint = (url = "") => [
    "/api/v1/Auth/login",
    "/api/v1/Auth/google",
    "/api/v1/Auth/refresh",
    "/api/v1/Auth/logout",
    "/api/v1/Auth/register/",
    "/api/v1/Auth/password/",
].some((fragment) => url.includes(fragment));

api.interceptors.response.use(
    (response) => response,
    async (error) => {
        const originalRequest = error.config;
        if (error.response?.status !== 401 || !originalRequest || originalRequest._retry || isAuthenticationEndpoint(originalRequest.url)) {
            return Promise.reject(error);
        }

        const refreshToken = localStorage.getItem("refreshToken");
        if (!refreshToken) {
            clearClientSession();
            return Promise.reject(error);
        }

        if (isRefreshing) {
            return new Promise((resolve, reject) => failedQueue.push({ resolve, reject }))
                .then((token) => {
                    originalRequest.headers = originalRequest.headers || {};
                    originalRequest.headers.Authorization = `Bearer ${token}`;
                    return api(originalRequest);
                });
        }

        originalRequest._retry = true;
        isRefreshing = true;
        try {
            const response = await axios.post(
                `${import.meta.env.VITE_API_BASE_URL || ""}/api/v1/Auth/refresh`,
                { refreshToken },
                { headers: { "Content-Type": "application/json" } }
            );
            const data = response.data?.data;
            const newAccessToken = data?.accessToken;
            const newRefreshToken = data?.refreshToken;
            if (!newAccessToken) {
                throw new Error("The refresh endpoint did not return a valid access token.");
            }

            localStorage.setItem("accessToken", newAccessToken);
            if (newRefreshToken) localStorage.setItem("refreshToken", newRefreshToken);
            api.defaults.headers.common.Authorization = `Bearer ${newAccessToken}`;
            processQueue(null, newAccessToken);

            originalRequest.headers = originalRequest.headers || {};
            originalRequest.headers.Authorization = `Bearer ${newAccessToken}`;
            return api(originalRequest);
        } catch (refreshError) {
            processQueue(refreshError, null);
            clearClientSession();
            return Promise.reject(refreshError);
        } finally {
            isRefreshing = false;
        }
    }
);

export const authApi = {
    login: (credentials) => api.post("/api/v1/Auth/login", credentials),
    sendRegistrationOtp: (data) => api.post("/api/v1/Auth/register/send-otp", data),
    verifyRegistrationOtp: (data) => api.post("/api/v1/Auth/register/verify", data),
    sendPasswordOtp: (data) => api.post("/api/v1/Auth/password/send-otp", data),
    resetPassword: (data) => api.post("/api/v1/Auth/password/reset", data),
    refreshToken: (data) => api.post("/api/v1/Auth/refresh", data),
    logout: () => api.post("/api/v1/Auth/logout"),
};

// ==================== TOPICS API ====================
export const topicApi = {
    getTopics: (params) => api.get("/api/v1/Topic", { params }),
    getMySupervisedTopics: () => api.get("/api/v1/Topic/my-supervised"),
    getTopicById: (id) => api.get(`/api/v1/Topic/${id}`),
    getCategories: () => api.get("/api/v1/Topic/categories"),
    createTopic: (data) => api.post("/api/v1/Topic", data),
    updateTopic: (id, data) => api.put(`/api/v1/Topic/${id}`, data),
    deleteTopic: (id) => api.delete(`/api/v1/Topic/${id}`),
    applyTopic: (id, data) => api.post(`/api/v1/Topic/${id}/registrations`, data),
    proposeTopic: (data) => api.post("/api/v1/Topic/propose", data),
    proposeLecturerTopic: (data) => api.post("/api/v1/Topic/lecturer-proposals", data),
    getMyStudentProposals: () => api.get("/api/v1/Topic/proposals/student/mine"),
    getMyLecturerProposals: () => api.get("/api/v1/Topic/proposals/mine"),
    getPendingProposals: () => api.get("/api/v1/Topic/proposals/pending"),
    reviewProposal: (id, data) => api.put(`/api/v1/Topic/proposals/${id}/review`, data),
    reviseProposal: (id, data) => api.put(`/api/v1/Topic/proposals/${id}/revision`, data),
    getAllCategories: () => api.get("/api/v1/Topic/categories/manage"),
    createCategory: (data) => api.post("/api/v1/Topic/categories", data),
    updateCategory: (id, data) => api.put(`/api/v1/Topic/categories/${id}`, data),
    getSupervisors: () => api.get("/api/v1/Topic/supervisors"),
    getRegistrations: (id) => api.get(`/api/v1/Topic/${id}/registrations`),
    getMyApplications: () => api.get("/api/v1/Topic/my-applications"),
    getAllApplications: () => api.get("/api/v1/Topic/applications"),
    reviewRegistration: (topicId, regId, data) => api.put(`/api/v1/Topic/${topicId}/registrations/${regId}/status`, data),
    assignSupervisor: (registrationId, data) => api.post(`/api/v1/SupervisorAssignments/registrations/${registrationId}/assign`, data),
    getMySupervisorAssignments: () => api.get("/api/v1/SupervisorAssignments/mine"),
    acceptSupervisorAssignment: (assignmentId) => api.post(`/api/v1/SupervisorAssignments/${assignmentId}/accept`),
};

// ==================== STUDENT GROUP API ====================
export const groupApi = {
    create: (data) => api.post("/api/v1/Groups", data),
    getMine: () => api.get("/api/v1/Groups/me"),
    getById: (id) => api.get(`/api/v1/Groups/${id}`),
    invite: (groupId, data) => api.post(`/api/v1/Groups/${groupId}/invitations`, data),
    getMyInvitations: () => api.get("/api/v1/Groups/invitations/me"),
    acceptInvitation: (id) => api.post(`/api/v1/Groups/invitations/${id}/accept`),
    declineInvitation: (id) => api.post(`/api/v1/Groups/invitations/${id}/decline`),
    removeMember: (groupId, studentId) => api.delete(`/api/v1/Groups/${groupId}/members/${studentId}`),
    transferLeadership: (groupId, studentId) => api.put(`/api/v1/Groups/${groupId}/leader`, { studentId }),
};

// ==================== MILESTONES API ====================
export const milestoneApi = {
    getMilestones: (params) => api.get("/api/v1/Milestones", { params }),
    getMilestoneById: (id) => api.get(`/api/v1/Milestones/${id}`),
    createMilestone: (data) => api.post("/api/v1/Milestones", data),
    updateMilestone: (id, data) => api.put(`/api/v1/Milestones/${id}`, data),
    deleteMilestone: (id) => api.delete(`/api/v1/Milestones/${id}`),
    getTopicProgress: (topicId) => api.get("/api/v1/Milestones/progress", { params: { topicId } }),
};

// ==================== TASK / PROJECT PROGRESS API ====================
export const progressApi = {
    getProjectProgress: (topicId) => api.get(`/api/v1/projects/${topicId}/progress`),
    getProgressHistory: (topicId) => api.get(`/api/v1/projects/${topicId}/progress-history`),
    completeMilestone: (milestoneId) => api.patch(`/api/v1/milestones/${milestoneId}/completion`),
    getTasks: (milestoneId) => api.get(`/api/v1/milestones/${milestoneId}/tasks`),
    createTask: (milestoneId, data) => api.post(`/api/v1/milestones/${milestoneId}/tasks`, data),
    updateTask: (id, data) => api.put(`/api/v1/tasks/${id}`, data),
    selectTask: (id, data) => api.post(`/api/v1/tasks/${id}/select`, data),
    reassignTask: (id, data) => api.patch(`/api/v1/tasks/${id}/assignee`, data),
    updateTaskProgress: (id, data) => api.patch(`/api/v1/tasks/${id}/progress`, data),
    completeTask: (id, data) => api.patch(`/api/v1/tasks/${id}/completion`, data),
    markTaskUncomplete: (id, data) => api.patch(`/api/v1/tasks/${id}/uncomplete`, data),
    unblockTask: (id, data) => api.patch(`/api/v1/tasks/${id}/unblock`, data),
    getMembersProgress: (topicId) => api.get(`/api/v1/projects/${topicId}/members-progress`),
    getOverdueTasks: (topicId) => api.get(`/api/v1/projects/${topicId}/overdue-tasks`),
    getContributions: (topicId) => api.get(`/api/v1/projects/${topicId}/contributions`),
    getMyContribution: (topicId) => api.get(`/api/v1/projects/${topicId}/contributions/me`),
    addFeedback: (id, data) => api.post(`/api/v1/tasks/${id}/feedback`, data),
    replyFeedback: (id, data) => api.post(`/api/v1/tasks/${id}/feedback/replies`, data),
    getFeedback: (id) => api.get(`/api/v1/tasks/${id}/feedback`),
};

// ==================== SUBMISSIONS API ====================
export const submissionApi = {
    getSubmissions: (params) => api.get("/api/v1/Submissions", { params }),
    getSubmissionById: (id) => api.get(`/api/v1/Submissions/${id}`),
    createSubmission: (data) => api.post("/api/v1/Submissions", data),
    reviewSubmission: (id, data) => api.put(`/api/v1/Submissions/${id}/review`, data),
};

// ==================== GRADING API ====================
export const gradingApi = {
    getCriteria: () => api.get("/api/v1/Grading/criteria"),
    createCriteria: (data) => api.post("/api/v1/Grading/criteria", data),
    updateCriteria: (id, data) => api.put(`/api/v1/Grading/criteria/${id}`, data),
    deleteCriteria: (id) => api.delete(`/api/v1/Grading/criteria/${id}`),
    getGradeByRegistration: (regId) => api.get(`/api/v1/Grading/registrations/${regId}`),
    getFinalGradeByRegistration: (regId) => api.get(`/api/v1/Grading/registrations/${regId}/final`),
    getFinalGradesByRegistration: (regId) => api.get(`/api/v1/Grading/registrations/${regId}/finals`),
    getFinalGradeByStudent: (regId, studentId) => api.get(`/api/v1/Grading/registrations/${regId}/students/${studentId}/final`),
    lockFinalResult: (regId, studentId) => api.put(`/api/v1/Grading/registrations/${regId}/students/${studentId}/final/lock`),
    lockGrade: (id) => api.put(`/api/v1/Grading/${id}/lock`),
    getGradesByTopic: (topicId) => api.get(`/api/v1/Grading/topics/${topicId}`),
    createGrade: (data) => api.post("/api/v1/Grading", data),
    updateGrade: (id, data) => api.put(`/api/v1/Grading/${id}`, data),
    deleteGrade: (id) => api.delete(`/api/v1/Grading/${id}`),
};

// ==================== DEFENSE SCHEDULE API ====================
export const defenseApi = {
    getEligibleLecturers: () => api.get("/api/v1/DefenseSchedule/eligible-lecturers"),
    getCommittees: () => api.get("/api/v1/DefenseSchedule/committees"),
    getCommitteeById: (id) => api.get(`/api/v1/DefenseSchedule/committees/${id}`),
    createCommittee: (data) => api.post("/api/v1/DefenseSchedule/committees", data),
    deleteCommittee: (id) => api.delete(`/api/v1/DefenseSchedule/committees/${id}`),
    addMember: (committeeId, data) => api.post(`/api/v1/DefenseSchedule/committees/${committeeId}/members`, data),
    removeMember: (committeeId, memberId) => api.delete(`/api/v1/DefenseSchedule/committees/${committeeId}/members/${memberId}`),
    assignSlot: (committeeId, data) => api.post(`/api/v1/DefenseSchedule/committees/${committeeId}/slots`, data),
    updateSlotStatus: (slotId, data) => api.put(`/api/v1/DefenseSchedule/slots/${slotId}/status`, data),
    updateAttendance: (slotId, studentId, data) => api.put(`/api/v1/DefenseSchedule/slots/${slotId}/students/${studentId}/attendance`, data),
};

// ==================== STATISTICS API ====================
export const statsApi = {
    // Academic Staff Affair-only global statistics and reporting.
    getDashboardStats: (params = {}) => api.get("/api/v1/Statistics/dashboard", { params }),
    getTopicSummaries: (params = {}) => api.get("/api/v1/Statistics/topics-summary", { params }),
    downloadPdfReport: (params = {}) => api.get("/api/v1/Statistics/report/pdf", { params, responseType: "blob" }),
    downloadExcelReport: (params = {}) => api.get("/api/v1/Statistics/report/excel", { params, responseType: "blob" }),
    downloadCsvReport: (params = {}) => api.get("/api/v1/Statistics/report/csv", { params, responseType: "blob" }),
    getReportHistory: () => api.get("/api/v1/Statistics/reports/history"),
    downloadHistoricalReport: (id) => api.get(`/api/v1/Statistics/reports/history/${id}/download`, { responseType: "blob" }),
    getAcademicPeriods: () => api.get("/api/v1/Statistics/academic-periods"),
    createAcademicPeriod: (data) => api.post("/api/v1/Statistics/academic-periods", data),
    updateAcademicPeriod: (id, data) => api.put(`/api/v1/Statistics/academic-periods/${id}`, data),
    deleteAcademicPeriod: (id) => api.delete(`/api/v1/Statistics/academic-periods/${id}`),
    // Role-scoped endpoints never accept a client-supplied user ID.
    getLecturerDashboardStats: (params = {}) => api.get("/api/v1/Statistics/lecturer/me/dashboard", { params }),
    getLecturerTopicSummaries: (params = {}) => api.get("/api/v1/Statistics/lecturer/me/topics-summary", { params }),
    getStudentDashboardStats: () => api.get("/api/v1/Statistics/students/me/dashboard"),
    downloadMyStudentReport: () => api.get("/api/v1/Statistics/students/me/report-pdf", { responseType: "blob" }),
};

// ==================== DEPARTMENT API ====================
export const departmentApi = {
    getDepartments: () => api.get("/api/v1/Department"),
    getDepartmentById: (id) => api.get(`/api/v1/Department/${id}`),
    createDepartment: (data) => api.post("/api/v1/Department", data),
    updateDepartment: (id, data) => api.put(`/api/v1/Department/${id}`, data),
    deleteDepartment: (id) => api.delete(`/api/v1/Department/${id}`),
};

// ==================== SYSTEM SETTINGS API ====================
export const systemSettingsApi = {
    get: () => api.get("/api/v1/AdminSystemSettings"),
    update: (data) => api.put("/api/v1/AdminSystemSettings", data),
};

// ==================== ADMIN API ====================
export const accountApi = {
    getMe: () => api.get("/api/v1/Account/me"),
    updateMe: (data) => api.put("/api/v1/Account/me", data),
};

export const adminAccountApi = {
    getPending: () => api.get("/api/v1/AdminAccount/pending"),
    review: (id, data) => api.patch(`/api/v1/AdminAccount/${id}/approval`, data),
};

export const adminApi = {
    getUsers: (params) => api.get("/api/v1/Admin/users", { params }),
    getUserById: (id) => api.get(`/api/v1/Admin/users/${id}`),
    updateUser: (id, data) => api.put(`/api/v1/Admin/users/${id}`, data),
};

// ==================== NOTIFICATIONS API ====================
export const notificationApi = {
    getMine: () => api.get("/api/v1/Notifications"),
    markAsRead: (id) => api.patch(`/api/v1/Notifications/${id}/read`),
    markAllAsRead: () => api.patch("/api/v1/Notifications/read-all"),
    delete: (id) => api.delete(`/api/v1/Notifications/${id}`),
};

export default api;
