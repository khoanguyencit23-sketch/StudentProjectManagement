import { Navigate, useLocation } from "react-router-dom";

export default function ProtectedRoute({ children, allowedRoles }) {
    const location = useLocation();
    const token = localStorage.getItem("accessToken");
    const userStr = localStorage.getItem("user");

    if (!token || !userStr) {
        return <Navigate to="/login" state={{ from: location }} replace />;
    }

    let user = null;
    let parseError = false;
    try {
        user = JSON.parse(userStr);
    } catch {
        parseError = true;
    }

    if (parseError || !user) {
        localStorage.removeItem("accessToken");
        localStorage.removeItem("refreshToken");
        localStorage.removeItem("user");
        return <Navigate to="/login" replace />;
    }

    if (allowedRoles && allowedRoles.length > 0) {
        const userRole = (user.role || "").toLowerCase();
        const hasRole = allowedRoles.some(
            (r) => r.toLowerCase() === userRole
        );
        if (!hasRole) {
            if (userRole === "admin") return <Navigate to="/admin/dashboard" replace />;
            if (userRole === "lecturer") return <Navigate to="/lecturer/dashboard" replace />;
            if (userRole === "student") return <Navigate to="/student/dashboard" replace />;
            if (userRole === "pending" || userRole === "rejected") {
                return <Navigate to="/account/status" replace />;
            }
            return <Navigate to="/" replace />;
        }
    }

    return children;
}
