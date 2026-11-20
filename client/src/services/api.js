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
    failedQueue.forEach((prom) => error ? prom.reject(error) : prom.resolve(token));
    failedQueue = [];
};

api.interceptors.response.use(
    (response) => response,
    async (error) => {
        const originalRequest = error.config;
        if (error.response?.status === 401 && originalRequest && !originalRequest._retry) {
            if (originalRequest.url?.includes("/api/v1/Auth/login") ||
                originalRequest.url?.includes("/api/v1/Auth/google") ||
                originalRequest.url?.includes("/api/v1/Auth/refresh") ||
                originalRequest.url?.includes("/api/v1/Auth/register/") ||
                originalRequest.url?.includes("/api/v1/Auth/password/")) {
                return Promise.reject(error);
            }
            const refreshToken = localStorage.getItem("refreshToken");
            if (!refreshToken) {
                localStorage.removeItem("accessToken");
                localStorage.removeItem("user");
                return Promise.reject(error);
            }
            if (isRefreshing) {
                return new Promise((resolve, reject) => failedQueue.push({ resolve, reject }))
                    .then((token) => {
                        originalRequest.headers.Authorization = `Bearer ${token}`;
                        return api(originalRequest);
                    }).catch((err) => Promise.reject(err));
            }
            originalRequest._retry = true;
            isRefreshing = true;
            try {
                const res = await axios.post(
                    (import.meta.env.VITE_API_BASE_URL || "") + "/api/v1/Auth/refresh",
                    { refreshToken }
                );
                const data = res.data?.data;
                const newAccessToken = data?.accessToken;
                const newRefreshToken = data?.refreshToken;
                if (newAccessToken) {
                    localStorage.setItem("accessToken", newAccessToken);
                    if (newRefreshToken) localStorage.setItem("refreshToken", newRefreshToken);
                    api.defaults.headers.common.Authorization = `Bearer ${newAccessToken}`;
                    originalRequest.headers.Authorization = `Bearer ${newAccessToken}`;
                    processQueue(null, newAccessToken);
                    return api(originalRequest);
                }
            } catch (refreshErr) {
                processQueue(refreshErr, null);
                localStorage.removeItem("accessToken");
                localStorage.removeItem("refreshToken");
                localStorage.removeItem("user");
                return Promise.reject(refreshErr);
            } finally {
                isRefreshing = false;
            }
        }
        return Promise.reject(error);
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

export const universityApi = {
    getActive: () => api.get("/api/v1/Universities"),
};

export const universityAdminApi = {
    getAll: () => api.get("/api/v1/Universities/manage"),
    create: (data) => api.post("/api/v1/Universities", data),
    update: (id, data) => api.put(`/api/v1/Universities/${id}`, data),
};

// ==================== TOPICS API ====================
export const topicApi = {
    getTopics: (params) => api.get("/api/v1/Topic", { params }),
    getTopicById: (id) => api.get(`/api/v1/Topic/${id}`),
    getCategories: () => api.get("/api/v1/Topic/categories"),
    updateCategoryStatus: (id, isActive) => api.patch(`/api/v1/Topic/categories/${id}/status`, { isActive }),
    createTopic: (data) => api.post("/api/v1/Topic", data),
    updateTopic: (id, data) => api.put(`/api/v1/Topic/${id}`, data),
    deleteTopic: (id) => api.delete(`/api/v1/Topic/${id}`),
    applyTopic: (id, data) => api.post(`/api/v1/Topic/${id}/registrations`, data),
    proposeTopic: (data) => api.post("/api/v1/Topic/propose", data),
    getSupervisors: () => api.get("/api/v1/Topic/supervisors"),
    getRegistrations: (id) => api.get(`/api/v1/Topic/${id}/registrations`),
    getMyApplications: () => api.get("/api/v1/Topic/my-applications"),
    getAllApplications: () => api.get("/api/v1/Topic/applications"),
    reviewRegistration: (topicId, regId, data) => api.put(`/api/v1/Topic/${topicId}/registrations/${regId}/status`, data),
};

// ==================== STUDENT GROUPS API ====================
export const groupApi = {
    createGroup: (data) => api.post("/api/v1/Groups", data),
    getMyGroups: () => api.get("/api/v1/Groups/my"),
    getMyInvitations: () => api.get("/api/v1/Groups/invitations"),
    inviteMember: (groupId, data) => api.post(`/api/v1/Groups/${groupId}/invitations`, data),
    respondToInvitation: (memberId, accept) => api.post(`/api/v1/Groups/invitations/${memberId}/respond`, { accept }),
    removeMember: (groupId, studentId) => api.delete(`/api/v1/Groups/${groupId}/members/${studentId}`),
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
    createTask: (milestoneId, data) => api.post(`/api/v1/milestones/${milestoneId}/tasks`, data),
    updateTask: (id, data) => api.put(`/api/v1/tasks/${id}`, data),
    updateTaskProgress: (id, data) => api.patch(`/api/v1/tasks/${id}/progress`, data),
    unblockTask: (id) => api.patch(`/api/v1/tasks/${id}/unblock`),
    submitTaskForReview: (id) => api.post(`/api/v1/tasks/${id}/submit-review`),
    reviewTask: (id, data) => api.patch(`/api/v1/tasks/${id}/review`, data),
    markTaskUncomplete: (id, reason) => api.patch(`/api/v1/tasks/${id}/uncomplete`, { reason }),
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
    getGradesByTopic: (topicId) => api.get(`/api/v1/Grading/topics/${topicId}`),
    createGrade: (data) => api.post("/api/v1/Grading", data),
    updateGrade: (id, data) => api.put(`/api/v1/Grading/${id}`, data),
    deleteGrade: (id) => api.delete(`/api/v1/Grading/${id}`),
    lockGrade: (id) => api.put(`/api/v1/Grading/${id}/lock`),
};

// ==================== DEFENSE SCHEDULE API ====================
export const defenseApi = {
    getMySchedule: () => api.get("/api/v1/DefenseSchedule/my"),
    getCommittees: () => api.get("/api/v1/DefenseSchedule/committees"),
    getCommitteeById: (id) => api.get(`/api/v1/DefenseSchedule/committees/${id}`),
    createCommittee: (data) => api.post("/api/v1/DefenseSchedule/committees", data),
    deleteCommittee: (id) => api.delete(`/api/v1/DefenseSchedule/committees/${id}`),
    addMember: (committeeId, data) => api.post(`/api/v1/DefenseSchedule/committees/${committeeId}/members`, data),
    removeMember: (committeeId, memberId) => api.delete(`/api/v1/DefenseSchedule/committees/${committeeId}/members/${memberId}`),
    assignSlot: (committeeId, data) => api.post(`/api/v1/DefenseSchedule/committees/${committeeId}/slots`, data),
    updateSlotStatus: (slotId, data) => api.put(`/api/v1/DefenseSchedule/slots/${slotId}/status`, data),
};

// ==================== STATISTICS API ====================
export const statsApi = {
    getDashboardStats: (params) => api.get("/api/v1/Statistics/dashboard", { params }),
    getTopicSummaries: (params) => api.get("/api/v1/Statistics/topics-summary", { params }),
    downloadPdfReport: (params) => api.get("/api/v1/Statistics/report/pdf", { params, responseType: "blob" }),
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
    getMyHistory: () => api.get("/api/v1/Account/me/history"),
};

export const adminAccountApi = {
    getPending: () => api.get("/api/v1/AdminAccount/pending"),
    review: (id, data) => api.patch(`/api/v1/AdminAccount/${id}/approval`, data),
    updateStatus: (id, data) => api.patch(`/api/v1/AdminAccount/${id}/status`, data),
    getHistory: (id) => api.get(`/api/v1/AdminAccount/${id}/history`),
};

export const adminApi = {
    getUsers: (params) => api.get("/api/v1/Admin/users", { params }),
    getUserById: (id) => api.get(`/api/v1/Admin/users/${id}`),
    createUser: (data) => api.post("/api/v1/Admin/users", data),
    updateUser: (id, data) => api.put(`/api/v1/Admin/users/${id}`, data),
    toggleUserStatus: (id, isActive, reason) => api.patch(`/api/v1/AdminAccount/${id}/status`, { isActive, reason }),
    deleteUser: (id) => api.delete(`/api/v1/Admin/users/${id}`),
};

export default api;
