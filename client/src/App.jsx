import { Route, Routes, useNavigate } from "react-router-dom";
import { useEffect } from "react";

// Layouts
import AdminLayout from "./components/admin/admin-layout";
import DashboardLayout from "./components/dashboard/dashboard-layout";
import LecturerLayout from "./components/lecturer/lecturer-layout";
import PublicLayout from "./components/public/public-layout";
import ProtectedRoute from "./components/common/ProtectedRoute";
import ConfirmActionGuard from "./components/common/ConfirmActionGuard";
import ConfirmDialogHost from "./components/common/confirm-dialog";
import "./components/common/confirm-dialog.css";

// Authentication
import Login from "./pages/auth/login/login";
import Register from "./pages/auth/register/register";
import AccountStatus from "./pages/account/account-status";
import PasswordManagement from "./pages/account/password-management";

// Public pages
import Home from "./pages/home/home";
import About from "./pages/public/about/about";
import Lecturers from "./pages/public/lecturers/lecturers";
import News from "./pages/public/news/news";
import ProjectDetails from "./pages/public/project-details/project-details";
import Projects from "./pages/public/projects/projects";

// Student pages
import Applications from "./pages/student/applications/applications";
import StudentDashboard from "./pages/student/dashboard";
import Milestones from "./pages/student/milestones/milestones";
import MyProject from "./pages/student/my-project/my-project";
import Notifications from "./pages/student/notifications/notifications";
import Profile from "./pages/student/profile/profile";
import Submissions from "./pages/student/submissions/submissions";
import Topics from "./pages/student/topics/topics";
import StudentGroup from "./pages/student/group/group";
import StudentDefense from "./pages/student/defense/defense";

// Lecturer pages
import LecturerApplications from "./pages/lecturer/applications/applications";
import SupervisorAssignments from "./pages/lecturer/assignments/assignments";
import LecturerDashboard from "./pages/lecturer/dashboard/dashboard";
import LecturerMilestones from "./pages/lecturer/milestones/milestones";
import LecturerProfile from "./pages/lecturer/profile/profile";
import LecturerStudents from "./pages/lecturer/students/students";
import LecturerSubmissions from "./pages/lecturer/submissions/submissions";
import LecturerTopics from "./pages/lecturer/topics/topics";
import LecturerGrading from "./pages/lecturer/grading/grading";
import LecturerDefense from "./pages/lecturer/defense/defense";

// Admin pages
import AdminDashboard from "./pages/admin/dashboard/dashboard";
import AdminDepartments from "./pages/admin/departments/departments";
import AdminProjects from "./pages/admin/projects/projects";
import AdminSettings from "./pages/admin/settings/settings";
import AdminTopics from "./pages/admin/topics/topics";
import AdminProposals from "./pages/admin/proposals/proposals";
import AdminRegistrations from "./pages/admin/registrations/registrations";
import AdminUsers from "./pages/admin/users/users";
import AdminPendingAccounts from "./pages/admin/accounts/pending-accounts";
import AdminDefense from "./pages/admin/defense/defense";
import AdminReports from "./pages/admin/reports/reports";

function SessionExpiryHandler() {
    const navigate = useNavigate();
    useEffect(() => {
        const handleExpired = () => navigate("/login", { replace: true });
        window.addEventListener("cpms:auth-expired", handleExpired);
        return () => window.removeEventListener("cpms:auth-expired", handleExpired);
    }, [navigate]);
    return null;
}

function App() {
    return (
        <>
        <SessionExpiryHandler />
        <ConfirmActionGuard />
        <ConfirmDialogHost />
        <Routes>
            {/* Public website */}
            <Route element={<PublicLayout />}>
                <Route path="/" element={<Home />} />
                <Route path="/projects" element={<Projects />} />
                <Route path="/projects/:id" element={<ProjectDetails />} />
                <Route path="/lecturers" element={<Lecturers />} />
                <Route path="/news" element={<News />} />
                <Route path="/about" element={<About />} />
                <Route path="/account/password" element={<PasswordManagement />} />
                <Route path="/account/status" element={
                    <ProtectedRoute allowedRoles={["Pending", "Rejected"]}>
                        <AccountStatus />
                    </ProtectedRoute>
                } />
            </Route>

            {/* Authentication pages */}
            <Route path="/login" element={<Login />} />
            <Route path="/register" element={<Register />} />

            {/* Student portal */}
            <Route
                path="/student"
                element={
                    <ProtectedRoute allowedRoles={["Student"]}>
                        <DashboardLayout />
                    </ProtectedRoute>
                }
            >
                <Route path="dashboard" element={<StudentDashboard />} />
                <Route path="topics" element={<Topics />} />
                <Route path="group" element={<StudentGroup />} />
                <Route path="applications" element={<Applications />} />
                <Route path="my-project" element={<MyProject />} />
                <Route path="milestones" element={<Milestones />} />
                <Route path="submissions" element={<Submissions />} />
                <Route path="defense" element={<StudentDefense />} />
                <Route path="notifications" element={<Notifications />} />
                <Route path="profile" element={<Profile />} />
            </Route>

            {/* Lecturer portal */}
            <Route
                path="/lecturer"
                element={
                    <ProtectedRoute allowedRoles={["Lecturer"]}>
                        <LecturerLayout />
                    </ProtectedRoute>
                }
            >
                <Route path="dashboard" element={<LecturerDashboard />} />
                <Route path="topics" element={<LecturerTopics />} />
                <Route path="students" element={<LecturerStudents />} />
                <Route path="milestones" element={<LecturerMilestones />} />
                <Route path="submissions" element={<LecturerSubmissions />} />
                <Route path="grading" element={<LecturerGrading />} />
                <Route path="profile" element={<LecturerProfile />} />
                <Route path="applications" element={<LecturerApplications />} />
                <Route path="assignments" element={<SupervisorAssignments />} />
                <Route path="defense" element={<LecturerDefense />} />
            </Route>

            {/* Admin portal */}
            <Route
                path="/admin"
                element={
                    <ProtectedRoute allowedRoles={["Admin"]}>
                        <AdminLayout />
                    </ProtectedRoute>
                }
            >
                <Route path="dashboard" element={<AdminDashboard />} />
                <Route path="reports" element={<AdminReports />} />
                <Route path="users" element={<AdminUsers />} />
                <Route path="accounts/pending" element={<AdminPendingAccounts />} />
                <Route path="topics" element={<AdminTopics />} />
                <Route path="proposals" element={<AdminProposals />} />
                <Route path="registrations" element={<AdminRegistrations />} />
                <Route path="defense" element={<AdminDefense />} />
                <Route path="projects" element={<AdminProjects />} />
                <Route path="departments" element={<AdminDepartments />} />
                <Route path="settings" element={<AdminSettings />} />
            </Route>
        </Routes>
        </>
    );
}

export default App;
