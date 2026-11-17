
import { Outlet } from "react-router-dom";
import Footer from "../footer/footer";
import Navbar from "../navbar/navbar";

function PublicLayout() {
    return (
        <>
            <Navbar />
            <Outlet />
            <Footer />
        </>
    );
}

export default PublicLayout;
