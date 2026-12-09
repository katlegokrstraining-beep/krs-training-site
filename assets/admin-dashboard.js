(function () {
  "use strict";
  const apiBase = (window.KRS_API_BASE_URL || "").replace(/\/$/, "");
  const token = sessionStorage.getItem("krs_access_token");
  const roles = (sessionStorage.getItem("krs_user_roles") || "").split(",").map(x => x.trim().toLowerCase());
  const isSystemAdmin = roles.includes("system administrator");
  const isAuthorised = isSystemAdmin || roles.includes("training coordinator") || roles.includes("administrator");
  const message = document.getElementById("dashboard-message");
  const number = value => Number(value || 0).toLocaleString("en-ZA");
  const statusNames = {1:"Submitted",2:"Under review",3:"Awaiting documents",4:"Shortlisted",5:"Accepted",6:"Rejected",7:"Withdrawn",Submitted:"Submitted",UnderReview:"Under review",AwaitingDocuments:"Awaiting documents",Shortlisted:"Shortlisted",Accepted:"Accepted",Rejected:"Rejected",Withdrawn:"Withdrawn"};
  const programmeNames = {1:"Learnership",2:"Short course",3:"Skills programme",4:"Qualification",5:"Other"};
  const learnerStatusNames = {1:"Applicant",2:"Active",3:"Completed",4:"Withdrawn",5:"Suspended",6:"Inactive"};
  let activeView = "learners";
  const loaded = new Set();

  function label(value, map) {
    if (value === null || value === undefined || value === "") return "—";
    return map[value] || String(value).replace(/([a-z])([A-Z])/g, "$1 $2");
  }
  function showMessage(text, type) {
    message.textContent = text;
    message.className = "admin-message " + (type || "");
  }
  function setText(id, value) {
    const element = document.getElementById(id);
    if (element) element.textContent = value;
  }
  function renderEmptyRow(targetId, columns, text) {
    const target = document.getElementById(targetId);
    target.replaceChildren();
    const tr = document.createElement("tr");
    const td = document.createElement("td");
    td.colSpan = columns;
    td.className = "muted";
    td.textContent = text;
    tr.append(td);
    target.append(tr);
  }
  function renderRows(items, targetId, key, emptyText, map) {
    const target = document.getElementById(targetId);
    target.replaceChildren();
    if (!items || !items.length) {
      const p = document.createElement("p"); p.className = "muted"; p.textContent = emptyText; target.append(p); return;
    }
    items.forEach(item => {
      const row = document.createElement("div"); row.className = "breakdown-row";
      const name = document.createElement("span"); name.textContent = label(item[key], map);
      const count = document.createElement("strong"); count.textContent = number(item.count);
      row.append(name, count); target.append(row);
    });
  }
  async function apiGet(path) {
    const response = await fetch(apiBase + path, {
      headers: { "Authorization": "Bearer " + token, "Accept": "application/json" },
      credentials: "omit"
    });
    if (response.status === 401) throw new Error("Your session has expired. Please sign in again.");
    if (response.status === 403) throw new Error("Your account is not authorised to view this dashboard.");
    if (!response.ok) throw new Error("Request failed for " + path + " (HTTP " + response.status + ").");
    return response.status === 204 ? null : response.json();
  }
  async function loadLearners() {
    const data = await apiGet("/api/admin/learner-overview");
    ["total-learners","active-learners","applicant-learners","completed-learners","unassigned-learners","inactive-learners"].forEach((id, i) => {
      const keys = ["totalLearners","activeLearners","applicantLearners","completedLearners","learnersWithoutApplications","inactiveLearners"];
      setText(id, number(data[keys[i]]));
    });
    renderRows(data.programmeBreakdown, "programme-breakdown", "programmeType", "No programme applications recorded.", programmeNames);
    renderRows(data.applicationStatuses, "application-breakdown", "status", "No applications recorded.", statusNames);
    const tbody = document.getElementById("recent-learners"); tbody.replaceChildren();
    (data.recentRegistrations || []).forEach(learner => {
      const tr = document.createElement("tr");
      [learner.learnerNumber, learner.fullName, learner.emailAddress || "—", label(learner.status, learnerStatusNames), learner.dateCreatedUtc ? new Date(learner.dateCreatedUtc).toLocaleDateString("en-ZA") : "—"].forEach(value => {
        const td = document.createElement("td"); td.textContent = value; tr.append(td);
      });
      tbody.append(tr);
    });
    if (!tbody.children.length) renderEmptyRow("recent-learners", 5, "No learner registrations found.");
  }
  async function loadApplications() {
    const items = await apiGet("/api/applications");
    const counts = {};
    items.forEach(x => { const key = label(x.status, statusNames); counts[key] = (counts[key] || 0) + 1; });
    setText("total-applications", number(items.length));
    setText("submitted-applications", number(counts.Submitted || 0));
    setText("review-applications", number(counts["Under review"] || 0));
    setText("documents-applications", number(counts["Awaiting documents"] || 0));
    setText("accepted-applications", number(counts.Accepted || 0));
    const tbody = document.getElementById("application-rows"); tbody.replaceChildren();
    items.slice(0, 25).forEach(item => {
      const tr = document.createElement("tr");
      [item.applicationNumber, item.learnerName || "—", item.courseTitle || "—", label(item.status, statusNames),
        item.dateSubmittedUtc ? new Date(item.dateSubmittedUtc).toLocaleDateString("en-ZA") : "—", number(item.documentCount)].forEach(value => {
        const td = document.createElement("td"); td.textContent = value; tr.append(td);
      });
      tbody.append(tr);
    });
    if (!tbody.children.length) renderEmptyRow("application-rows", 6, "No applications found.");
  }
  async function loadCourses() {
    const items = await apiGet("/api/courses");
    const active = items.filter(x => x.isActive);
    setText("total-courses", number(items.length));
    setText("active-courses", number(active.length));
    setText("learnership-courses", number(items.filter(x => Number(x.programmeType) === 1 || x.programmeType === "Learnership").length));
    setText("short-courses", number(items.filter(x => Number(x.programmeType) === 2 || x.programmeType === "ShortCourse").length));
    setText("skills-courses", number(items.filter(x => Number(x.programmeType) === 3 || x.programmeType === "SkillsProgramme").length));
    const tbody = document.getElementById("course-rows"); tbody.replaceChildren();
    items.slice(0, 50).forEach(item => {
      const tr = document.createElement("tr");
      [item.courseCode, item.title, label(item.programmeType, programmeNames), item.categoryName || "—", number(item.moduleCount), item.isActive ? "Active" : "Inactive"].forEach(value => {
        const td = document.createElement("td"); td.textContent = value; tr.append(td);
      });
      tbody.append(tr);
    });
    if (!tbody.children.length) renderEmptyRow("course-rows", 6, "No courses found.");
  }
  async function loadUsers() {
    const items = await apiGet("/api/admin/users?page=1&pageSize=100");
    setText("total-users", number(items.length));
    setText("active-users", number(items.filter(x => x.isActive).length));
    setText("locked-users", number(items.filter(x => !x.isActive).length));
    setText("system-admin-users", number(items.filter(x => (x.roles || []).includes("System Administrator")).length));
    setText("coordinator-users", number(items.filter(x => (x.roles || []).includes("Training Coordinator")).length));
    const tbody = document.getElementById("user-rows"); tbody.replaceChildren();
    items.forEach(item => {
      const tr = document.createElement("tr");
      [item.email, (item.roles || []).join(", ") || "—", item.isActive ? "Active" : "Locked", number(item.accessFailedCount)].forEach(value => {
        const td = document.createElement("td"); td.textContent = value; tr.append(td);
      });
      tbody.append(tr);
    });
    if (!tbody.children.length) renderEmptyRow("user-rows", 4, "No user accounts found.");
  }
  const loaders = { learners: loadLearners, applications: loadApplications, courses: loadCourses, users: loadUsers };
  async function loadView(view, force) {
    if (!token) { showMessage("Please sign in with an authorised administrator account.", "error"); return; }
    if (!isAuthorised) { showMessage("Your account does not have permission to view administration dashboards.", "error"); return; }
    if (view === "users" && !isSystemAdmin) { showMessage("User account dashboards are restricted to System Administrators.", "error"); return; }
    if (!apiBase) { showMessage("The KRS API address is not configured.", "error"); return; }
    showMessage("Loading live " + view + " information…");
    try {
      await loaders[view]();
      loaded.add(view);
      setText("last-updated", "Last updated: " + new Date().toLocaleString("en-ZA"));
      showMessage("Live " + view + " information loaded successfully.", "success");
    } catch (error) {
      showMessage(error.message || "Unable to connect to the KRS API.", "error");
    }
  }
  function switchView(view) {
    if (view === "users" && !isSystemAdmin) return;
    activeView = view;
    document.querySelectorAll(".dashboard-tab").forEach(button => {
      const selected = button.dataset.dashboard === view;
      button.classList.toggle("active", selected);
      button.setAttribute("aria-pressed", selected ? "true" : "false");
    });
    document.querySelectorAll(".dashboard-view").forEach(section => {
      section.hidden = section.dataset.view !== view;
    });
    loadView(view, false);
  }
  document.querySelectorAll(".dashboard-tab").forEach(button => {
    if (button.dataset.adminOnly === "true" && !isSystemAdmin) button.hidden = true;
    button.addEventListener("click", () => switchView(button.dataset.dashboard));
  });
  document.getElementById("refresh-dashboard").addEventListener("click", () => loadView(activeView, true));
  document.getElementById("admin-signout").addEventListener("click", function () {
    ["krs_access_token","krs_user_email","krs_user_roles"].forEach(key => sessionStorage.removeItem(key));
  });
  switchView("learners");
})();