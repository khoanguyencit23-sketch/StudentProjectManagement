
<<<<<<< HEAD
import { Navigate, Outlet, Route, Routes } from "react-router-dom";
=======
import { Route, Routes } from "react-router-dom";
>>>>>>> origin/dev

// Layouts
import AdminLayout from "./components/admin/admin-layout";
import DashboardLayout from "./components/dashboard/dashboard-layout";
import LecturerLayout from "./components/lecturer/lecturer-layout";
import PublicLayout from "./components/public/public-layout";

// Authentication
import Login from "./pages/auth/login/login";
import Register from "./pages/auth/register/register";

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

// Lecturer pages
import LecturerApplications from "./pages/lecturer/applications/applications";
import LecturerDashboard from "./pages/lecturer/dashboard/dashboard";
import LecturerMilestones from "./pages/lecturer/milestones/milestones";
import LecturerProfile from "./pages/lecturer/profile/profile";
import LecturerStudents from "./pages/lecturer/students/students";
import LecturerSubmissions from "./pages/lecturer/submissions/submissions";
import LecturerTopics from "./pages/lecturer/topics/topics";

// Admin pages
import AdminDashboard from "./pages/admin/dashboard/dashboard";
import AdminDepartments from "./pages/admin/departments/departments";
import AdminProjects from "./pages/admin/projects/projects";
import AdminSettings from "./pages/admin/settings/settings";
import AdminTopics from "./pages/admin/topics/topics";
import AdminUsers from "./pages/admin/users/users";


<<<<<<< HEAD
// PROTECTED ROUTE
function ProtectedRoute({ allowedRoles }) {
    const user = JSON.parse(localStorage.getItem("user"));

    // Check login
    if (!user) {
        return <Navigate to="/login" replace />;
    }

    // Check role
    if (!allowedRoles.includes(user.role)) {
        // Redirect to the correct dashboard
        if (user.role === "Student") {
            return <Navigate to="/student/dashboard" replace />;
        }

        if (user.role === "Lecturer") {
            return <Navigate to="/lecturer/dashboard" replace />;
        }

        if (user.role === "Admin") {
            return <Navigate to="/admin/dashboard" replace />;
        }

        return <Navigate to="/login" replace />;
    }

    return <Outlet />;
}

=======
>>>>>>> origin/dev

function App() {
    return (
        <Routes>

            {/* PUBLIC WEBSITE */}
            <Route element={<PublicLayout />}>
                <Route path="/" element={<Home />} />
                <Route path="/projects" element={<Projects />} />
<<<<<<< HEAD
                <Route path="/projects/:id" element={<ProjectDetails />} />
                <Route path="/lecturers" element={<Lecturers />} />
                <Route path="/news" element={<News />} />
                <Route path="/about" element={<About />} />
            </Route>


=======
                {<Route path="/projects/:id" element={<ProjectDetails />} /> }
                {<Route path="/lecturers" element={<Lecturers />} /> }
                {<Route path="/news" element={<News />} /> }
                {<Route path="/about" element={<About />} /> }
            </Route>

>>>>>>> origin/dev
            {/* AUTHENTICATION */}
            <Route path="/login" element={<Login />} />
            <Route path="/register" element={<Register />} />

<<<<<<< HEAD

            {/* STUDENT PORTAL */}
            <Route element={<ProtectedRoute allowedRoles={["Student"]} />}>
                <Route path="/student" element={<DashboardLayout />}>
                    <Route path="dashboard" element={<StudentDashboard />} />
                    <Route path="topics" element={<Topics />} />
                    <Route path="applications" element={<Applications />} />
                    <Route path="my-project" element={<MyProject />} />
                    <Route path="milestones" element={<Milestones />} />
                    <Route path="submissions" element={<Submissions />} />
                    <Route path="notifications" element={<Notifications />} />
                    <Route path="profile" element={<Profile />} />
                </Route>
            </Route>


            {/* LECTURER PORTAL */}
            <Route element={<ProtectedRoute allowedRoles={["Lecturer"]} />}>
                <Route path="/lecturer" element={<LecturerLayout />}>
                    <Route path="dashboard" element={<LecturerDashboard />} />
                    <Route path="topics" element={<LecturerTopics />} />
                    <Route path="students" element={<LecturerStudents />} />
                    <Route path="milestones" element={<LecturerMilestones />} />
                    <Route path="submissions" element={<LecturerSubmissions />} />
                    <Route path="profile" element={<LecturerProfile />} />
                    <Route path="applications" element={<LecturerApplications />} />
                </Route>
            </Route>


            {/* ADMIN PORTAL */}
            <Route element={<ProtectedRoute allowedRoles={["Admin"]} />}>
                <Route path="/admin" element={<AdminLayout />}>
                    <Route path="dashboard" element={<AdminDashboard />} />
                    <Route path="users" element={<AdminUsers />} />
                    <Route path="topics" element={<AdminTopics />} />
                    <Route path="projects" element={<AdminProjects />} />
                    <Route path="departments" element={<AdminDepartments />} />
                    <Route path="settings" element={<AdminSettings />} />
                </Route>
=======
            {/* STUDENT PORTAL */}
            <Route path="/student" element={<DashboardLayout />}>
                <Route path="dashboard" element={<StudentDashboard />} />
                <Route path="topics" element={<Topics />} />
                <Route path="applications" element={<Applications />} />
                <Route path="my-project" element={<MyProject />} />
                <Route path="milestones" element={<Milestones />} />
                <Route path="submissions" element={<Submissions />} />
                <Route path="notifications" element={<Notifications />} />
                <Route path="profile" element={<Profile />} />
            </Route>

            {/* LECTURER PORTAL */}
            <Route path="/lecturer" element={<LecturerLayout />}>
                <Route path="dashboard" element={<LecturerDashboard />} />
                <Route path="topics" element={<LecturerTopics />} />
                <Route path="students" element={<LecturerStudents />} />
                <Route path="milestones" element={<LecturerMilestones />} />
                <Route path="submissions" element={<LecturerSubmissions />} />
                <Route path="profile" element={<LecturerProfile />} />
                <Route path="applications" element={<LecturerApplications />} />
            </Route>

            {/* ADMIN PORTAL */}
            <Route path="/admin" element={<AdminLayout />}>
                <Route path="dashboard" element={<AdminDashboard />} />
                <Route path="users" element={<AdminUsers />} />
                <Route path="topics" element={<AdminTopics />} />
                <Route path="projects" element={<AdminProjects />} />
                <Route path="departments" element={<AdminDepartments />} />
                <Route path="settings" element={<AdminSettings />} />
>>>>>>> origin/dev
            </Route>

        </Routes>
    );
}

export default App;
