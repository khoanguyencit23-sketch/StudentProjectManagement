<<<<<<< HEAD
import axios from "axios";

const api = axios.create({
    baseURL: import.meta.env.VITE_API_BASE_URL || "",
paramsSerializer:{
indexes:null,},
=======

import axios from "axios";

const api = axios.create({
    baseURL: import.meta.env.VITE_API_BASE_URL,
>>>>>>> afe8e1ea225358afa79b48ab017aa68fe5c97ce9
    headers: {
        "Content-Type": "application/json",
    },
});

<<<<<<< HEAD
// Tự động đính kèm JWT vào request cần xác thực
api.interceptors.request.use(
    (config) => {
        const token = localStorage.getItem("accessToken");

        if (token) {
            config.headers.Authorization = `Bearer ${token}`;
        }

        return config;
    },
    (error) => Promise.reject(error)
);

// Quản lý refresh token tự động, không để người dùng bị đăng xuất đột ngột
let isRefreshing = false;
let failedQueue = [];

const processQueue = (error, token = null) => {
    failedQueue.forEach((prom) => {
        if (error) {
            prom.reject(error);
        } else {
            prom.resolve(token);
        }
    });
    failedQueue = [];
};

api.interceptors.response.use(
    (response) => response,
    async (error) => {
        const originalRequest = error.config;

        if (error.response?.status === 401 && !originalRequest._retry) {
            // Không refresh nếu chính request login hoặc refresh bị lỗi
            if (
                originalRequest.url?.includes("/api/v1/Auth/login") ||
                originalRequest.url?.includes("/api/v1/Auth/refresh")
            ) {
                return Promise.reject(error);
            }

            const refreshToken = localStorage.getItem("refreshToken");
            if (!refreshToken) {
                // Không có refresh token mới đăng xuất
                localStorage.removeItem("accessToken");
                localStorage.removeItem("user");
                return Promise.reject(error);
            }

            if (isRefreshing) {
                return new Promise((resolve, reject) => {
                    failedQueue.push({ resolve, reject });
                })
                    .then((token) => {
                        originalRequest.headers.Authorization = "Bearer " + token;
                        return api(originalRequest);
                    })
                    .catch((err) => Promise.reject(err));
            }

            originalRequest._retry = true;
            isRefreshing = true;

            try {
                const res = await axios.post(
                    (import.meta.env.VITE_API_BASE_URL || "") + "/api/v1/Auth/refresh",
                    { refreshToken: refreshToken }
                );

                const data = res.data?.data;
                const newAccessToken = data?.accessToken;
                const newRefreshToken = data?.refreshToken;

                if (newAccessToken) {
                    localStorage.setItem("accessToken", newAccessToken);
                    if (newRefreshToken) {
                        localStorage.setItem("refreshToken", newRefreshToken);
                    }
                    api.defaults.headers.common["Authorization"] = "Bearer " + newAccessToken;
                    originalRequest.headers.Authorization = "Bearer " + newAccessToken;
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

// ==================== AUTH API ====================
export const authApi = {
    login: (credentials) => api.post("/api/v1/Auth/login", credentials),
    register: (data) => api.post("/api/v1/Auth/register", data),
    refreshToken: (data) => api.post("/api/v1/Auth/refresh", data),
    logout: () => api.post("/api/v1/Auth/logout"),
};

// ==================== TOPICS API ====================
export const topicApi = {
    getTopics: (params) => api.get("/api/v1/Topic", { params }),
    getTopicById: (id) => api.get(`/api/v1/Topic/${id}`),
    createTopic: (data) => api.post("/api/v1/Topic", data),
    updateTopic: (id, data) => api.put(`/api/v1/Topic/${id}`, data),
    deleteTopic: (id) => api.delete(`/api/v1/Topic/${id}`),
    applyTopic: (id, data) => api.post(`/api/v1/Topic/${id}/registrations`, data),
    proposeTopic: (data) => api.post("/api/v1/Topic/propose", data),
    getSupervisors: () => api.get("/api/v1/Topic/supervisors"),
    getRegistrations: (id) => api.get(`/api/v1/Topic/${id}/registrations`),
    getMyApplications: () => api.get("/api/v1/Topic/my-applications"),
    getAllApplications: () => api.get("/api/v1/Topic/applications"),
    reviewRegistration: (topicId, regId, data) =>
        api.put(`/api/v1/Topic/${topicId}/registrations/${regId}/status`, data),
    getCategories: () => api.get("/api/v1/Topic/categories"),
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
};

// ==================== DEFENSE SCHEDULE API ====================
export const defenseApi = {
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
    getDashboardStats: () => api.get("/api/v1/Statistics/dashboard"),
    getTopicSummaries: () => api.get("/api/v1/Statistics/topics-summary"),
    downloadPdfReport: () => api.get("/api/v1/Statistics/report/pdf", { responseType: "blob" }),
};

// ==================== DEPARTMENT API ====================
export const departmentApi = {
    getDepartments: () => api.get("/api/v1/Department"),
    getDepartmentById: (id) => api.get(`/api/v1/Department/${id}`),
    createDepartment: (data) => api.post("/api/v1/Department", data),
    updateDepartment: (id, data) => api.put(`/api/v1/Department/${id}`, data),
    deleteDepartment: (id) => api.delete(`/api/v1/Department/${id}`),
};

// ==================== ADMIN API ====================
export const adminApi = {
    getUsers: (params) => api.get("/api/v1/Admin/users", { params }),
    getUserById: (id) => api.get(`/api/v1/Admin/users/${id}`),
    createUser: (data) => api.post("/api/v1/Admin/users", data),
    updateUser: (id, data) => api.put(`/api/v1/Admin/users/${id}`, data),
    toggleUserStatus: (id) => api.patch(`/api/v1/Admin/users/${id}/toggle-status`),
    deleteUser: (id) => api.delete(`/api/v1/Admin/users/${id}`),
};

=======
>>>>>>> afe8e1ea225358afa79b48ab017aa68fe5c97ce9
export default api;
