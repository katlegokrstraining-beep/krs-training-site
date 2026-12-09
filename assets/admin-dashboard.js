(function () {
  "use strict";
  const apiBase = (window.KRS_API_BASE_URL || "").replace(/\/$/, "");
  const token = sessionStorage.getItem("krs_access_token");
  const roles = (sessionStorage.getItem("krs_user_roles") || "").split(",").map(x => x.trim().toLowerCase());
  const isAuthorised = roles.includes("system administrator") || roles.includes("training coordinator") || roles.includes("administrator");
  const message = document.getElementById("dashboard-message");
  const number = value => Number(value || 0).toLocaleString("en-ZA");
  const statusLabel = value => String(value || "").replace(/([a-z])([A-Z])/g, "$1 $2");
  function showMessage(text, type) {
    message.textContent = text;
    message.className = "admin-message " + (type || "");
  }
  function renderRows(items, targetId, key, emptyText) {
    const target = document.getElementById(targetId);
    target.replaceChildren();
    if (!items || !items.length) {
      const p = document.createElement("p"); p.className = "muted"; p.textContent = emptyText; target.append(p); return;
    }
    items.forEach(item => {
      const row = document.createElement("div"); row.className = "breakdown-row";
      const label = document.createElement("span"); label.textContent = statusLabel(item[key]);
      const count = document.createElement("strong"); count.textContent = number(item.count);
      row.append(label, count); target.append(row);
    });
  }
  async function loadDashboard() {
    if (!token) { showMessage("Please sign in with an authorised administrator account.", "error"); return; }
    if (!isAuthorised) { showMessage("Your account does not have permission to view learner administration.", "error"); return; }
    if (!apiBase) { showMessage("The KRS API address is not configured.", "error"); return; }
    showMessage("Loading live learner information…");
    try {
      const response = await fetch(apiBase + "/api/admin/learner-overview", {
        headers: { "Authorization": "Bearer " + token, "Accept": "application/json" },
        credentials: "omit"
      });
      if (response.status === 401) throw new Error("Your session has expired. Please sign in again.");
      if (response.status === 403) throw new Error("Your account is not authorised to view this dashboard.");
      if (!response.ok) throw new Error("The learner overview could not be loaded (HTTP " + response.status + ").");
      const data = await response.json();
      ["total-learners","active-learners","applicant-learners","completed-learners","unassigned-learners","inactive-learners"].forEach((id, i) => {
        const keys = ["totalLearners","activeLearners","applicantLearners","completedLearners","learnersWithoutApplications","inactiveLearners"];
        document.getElementById(id).textContent = number(data[keys[i]]);
      });
      renderRows(data.programmeBreakdown, "programme-breakdown", "programmeType", "No programme applications recorded.");
      renderRows(data.applicationStatuses, "application-breakdown", "status", "No applications recorded.");
      const tbody = document.getElementById("recent-learners"); tbody.replaceChildren();
      (data.recentRegistrations || []).forEach(learner => {
        const tr = document.createElement("tr");
        [learner.learnerNumber, learner.fullName, learner.emailAddress || "—", statusLabel(learner.status), learner.dateCreatedUtc ? new Date(learner.dateCreatedUtc).toLocaleDateString("en-ZA") : "—"].forEach(value => {
          const td = document.createElement("td"); td.textContent = value; tr.append(td);
        });
        tbody.append(tr);
      });
      if (!tbody.children.length) { const tr = document.createElement("tr"); const td = document.createElement("td"); td.colSpan = 5; td.textContent = "No learner registrations found."; td.className = "muted"; tr.append(td); tbody.append(tr); }
      document.getElementById("last-updated").textContent = "Last updated: " + new Date(data.generatedAtUtc || Date.now()).toLocaleString("en-ZA");
      showMessage("Learner information loaded successfully.", "success");
    } catch (error) {
      showMessage(error.message || "Unable to connect to the KRS API.", "error");
    }
  }
  document.getElementById("refresh-dashboard").addEventListener("click", loadDashboard);
  document.getElementById("admin-signout").addEventListener("click", function () {
    ["krs_access_token","krs_user_email","krs_user_roles"].forEach(key => sessionStorage.removeItem(key));
  });
  loadDashboard();
})();