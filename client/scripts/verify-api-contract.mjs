import fs from "node:fs";
import path from "node:path";
import { fileURLToPath } from "node:url";

const clientRoot = path.resolve(path.dirname(fileURLToPath(import.meta.url)), "..");
const projectRoot = path.resolve(clientRoot, "..");
const controllerRoot = path.join(projectRoot, "src", "StudentProjectManagement", "Controller");
const apiClientPath = path.join(clientRoot, "src", "services", "api.js");
const viteConfigPath = path.join(clientRoot, "vite.config.js");
const appPath = path.join(clientRoot, "src", "App.jsx");

function normalizeRoute(value) {
    return value
        .replace(/^\/+|\/+$/g, "")
        .replace(/\$\{[^}]+\}/g, "{}")
        .replace(/\{[^}]+\}/g, "{}")
        .replace(/\/{2,}/g, "/")
        .toLowerCase();
}

function collectBackendRoutes() {
    const routes = new Set();
    const files = fs.readdirSync(controllerRoot).filter((file) => file.endsWith("Controller.cs"));
    for (const file of files) {
        const source = fs.readFileSync(path.join(controllerRoot, file), "utf8");
        const controllerName = file.replace(/Controller\.cs$/, "");
        const classRoute = source.match(/^\s*\[Route\("([^"]+)"\)\]/m)?.[1] || "api/v1/[controller]";
        const prefix = classRoute.replaceAll("[controller]", controllerName);
        const attributePattern = /\[(HttpGet|HttpPost|HttpPut|HttpDelete|HttpPatch)(?:\("([^"]*)"\))?\]/g;

        for (const match of source.matchAll(attributePattern)) {
            const method = match[1].replace("Http", "").toUpperCase();
            const suffix = match[2] || "";
            const fullRoute = suffix.startsWith("/") ? suffix : `${prefix}${suffix ? `/${suffix}` : ""}`;
            routes.add(`${method} ${normalizeRoute(fullRoute)}`);
        }
    }
    return routes;
}

function collectClientCalls() {
    const source = fs.readFileSync(apiClientPath, "utf8");
    const callPattern = /\bapi\.(get|post|put|delete|patch)\(\s*([`'"])([\s\S]*?)\2/gi;
    const calls = new Set();
    for (const match of source.matchAll(callPattern)) {
        calls.add(`${match[1].toUpperCase()} ${normalizeRoute(match[3])}`);
    }
    return calls;
}

function collectAppRoutes() {
    const source = fs.readFileSync(appPath, "utf8");
    const routes = new Set();
    for (const match of source.matchAll(/<Route\s+path="([^"]+)"([^>]*)>/g)) {
        const route = match[1];
        if (route.startsWith("/")) routes.add(route);
    }
    for (const parent of ["student", "lecturer", "admin"]) {
        const parentPattern = new RegExp(`<Route\\s+path="/${parent}"[\\s\\S]*?>([\\s\\S]*?)<\\/Route>`);
        const body = source.match(parentPattern)?.[1] || "";
        for (const child of body.matchAll(/<Route\s+path="([^"]+)"/g)) {
            routes.add(`/${parent}/${child[1]}`);
        }
    }
    return routes;
}

function collectNavigationTargets() {
    const roots = [path.join(clientRoot, "src", "components"), path.join(clientRoot, "src", "pages")];
    const files = [];
    const walk = (directory) => {
        for (const entry of fs.readdirSync(directory, { withFileTypes: true })) {
            const fullPath = path.join(directory, entry.name);
            if (entry.isDirectory()) walk(fullPath);
            else if (/\.(jsx|js)$/.test(entry.name)) files.push(fullPath);
        }
    };
    roots.forEach(walk);
    const targets = new Set();
    for (const file of files) {
        const source = fs.readFileSync(file, "utf8");
        for (const match of source.matchAll(/\bto="(\/(?:student|lecturer|admin|projects|lecturers|news|about|account)(?:\/[^"?#]*)?)"/g)) {
            targets.add(match[1]);
        }
        for (const match of source.matchAll(/\bpath:\s*"(\/(?:admin|lecturer|student)(?:\/[^"?#]*)?)"/g)) {
            targets.add(match[1]);
        }
    }
    return targets;
}

function findDuplicatePortalRoutes() {
    const source = fs.readFileSync(appPath, "utf8");
    const duplicates = [];
    for (const parent of ["student", "lecturer", "admin"]) {
        const parentPattern = new RegExp(`<Route\\s+path="/${parent}"[\\s\\S]*?>([\\s\\S]*?)<\\/Route>`);
        const body = source.match(parentPattern)?.[1] || "";
        const seen = new Set();
        for (const child of body.matchAll(/<Route\s+path="([^"]+)"/g)) {
            if (seen.has(child[1])) duplicates.push(`/${parent}/${child[1]}`);
            seen.add(child[1]);
        }
    }
    return duplicates;
}

function verifyDevelopmentApiProxy() {
    const viteSource = fs.readFileSync(viteConfigPath, "utf8");
    const apiSource = fs.readFileSync(apiClientPath, "utf8");
    const errors = [];

    if (!viteSource.includes("proxy:") || !viteSource.includes("'/api'") || !viteSource.includes("VITE_DEV_API_PROXY_TARGET")) {
        errors.push("Vite must proxy /api requests to the configured ASP.NET Core development API target.");
    }
    if (!apiSource.includes('baseURL: import.meta.env.VITE_API_BASE_URL || ""')) {
        errors.push("The API client must support relative /api requests so the Vite development proxy can handle them.");
    }
    return errors;
}

function verifyRoleSeparatedDefenseAndSessionHandling() {
    const appSource = fs.readFileSync(appPath, "utf8");
    const lecturerPagePath = path.join(clientRoot, "src", "pages", "lecturer", "defense", "defense.jsx");
    const lecturerPageSource = fs.readFileSync(lecturerPagePath, "utf8");
    const errors = [];

    if (!appSource.includes('<ProtectedRoute allowedRoles={["Lecturer"]}>')) {
        errors.push("Lecturer portal must be restricted to Lecturer accounts.");
    }
    if (!appSource.includes('<Route path="defense" element={<LecturerDefense />} />')) {
        errors.push("The Lecturer Defense page is not registered in App.jsx.");
    }
    for (const mutation of ["defenseApi.createCommittee", "defenseApi.deleteCommittee", "defenseApi.assignSlot", "defenseApi.updateSlotStatus", "defenseApi.updateAttendance"]) {
        if (lecturerPageSource.includes(mutation)) errors.push(`Lecturer Defense page must remain read-only (${mutation}).`);
    }

    const apiSource = fs.readFileSync(apiClientPath, "utf8");
    if (!apiSource.includes("processQueue(refreshError, null)") || !apiSource.includes('"cpms:auth-expired"')) {
        errors.push("401 refresh failure must reject queued requests and notify the app to clear the expired session.");
    }
    return errors;
}

const backendRoutes = collectBackendRoutes();
const clientCalls = collectClientCalls();
const missingApiRoutes = [...clientCalls].filter((route) => !backendRoutes.has(route)).sort();
const appRoutes = collectAppRoutes();
const navTargets = collectNavigationTargets();
const missingAppRoutes = [...navTargets].filter((route) => !appRoutes.has(route)).sort();
const duplicateAppRoutes = findDuplicatePortalRoutes();
const roleIntegrationErrors = verifyRoleSeparatedDefenseAndSessionHandling();
const apiProxyErrors = verifyDevelopmentApiProxy();

if (missingApiRoutes.length || missingAppRoutes.length || duplicateAppRoutes.length || roleIntegrationErrors.length || apiProxyErrors.length) {
    console.error("Frontend integration contract check failed.");
    if (missingApiRoutes.length) {
        console.error("\nClient API calls without a matching controller route:");
        missingApiRoutes.forEach((route) => console.error(`  - ${route}`));
    }
    if (missingAppRoutes.length) {
        console.error("\nNavigation links without an App route:");
        missingAppRoutes.forEach((route) => console.error(`  - ${route}`));
    }
    if (duplicateAppRoutes.length) {
        console.error("\nDuplicate nested App routes:");
        duplicateAppRoutes.forEach((route) => console.error(`  - ${route}`));
    }
    if (roleIntegrationErrors.length) {
        console.error("\nRole/session integration checks:");
        roleIntegrationErrors.forEach((message) => console.error(`  - ${message}`));
    }
    if (apiProxyErrors.length) {
        console.error("\nDevelopment API proxy checks:");
        apiProxyErrors.forEach((message) => console.error(`  - ${message}`));
    }
    process.exitCode = 1;
} else {
    console.log(`API contract check passed: ${clientCalls.size} client calls match ${backendRoutes.size} backend routes.`);
    console.log(`Navigation check passed: ${navTargets.size} internal links resolve to ${appRoutes.size} registered App routes.`);
    console.log("Portal route uniqueness check passed.");
    console.log("Role separation, read-only Lecturer Defense, and refresh-session checks passed.");
    console.log("Development API proxy check passed.");
}
