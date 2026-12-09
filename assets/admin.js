document.addEventListener("DOMContentLoaded", function () {
  "use strict";
  var token = sessionStorage.getItem("krs_access_token");
  var email = sessionStorage.getItem("krs_user_email") || "Administrator";
  var storedRoles = (sessionStorage.getItem("krs_user_roles") || "").split(",").map(function (role) { return role.trim().toLowerCase(); });
  var isSystemAdmin = storedRoles.some(function (role) { return role === "systemadministrator" || role === "system administrator"; });
  if (!token || !isSystemAdmin) { window.location.replace("login.html?returnUrl=admin"); return; }

  var apiBase = (window.KRS_API_BASE_URL || "").replace(/\/$/, "");
  var message = document.getElementById("admin-message");
  var activeDashboard = "learners";
  var loaded = {};
  var users = [];
  var roles = [];
  var number = function (value) { return Number(value || 0).toLocaleString("en-ZA"); };
  var learnerStatuses = {1:"Applicant",2:"Active",3:"Completed",4:"Withdrawn",5:"Suspended",6:"Inactive",Applicant:"Applicant",Active:"Active",Completed:"Completed",Withdrawn:"Withdrawn",Suspended:"Suspended",Inactive:"Inactive"};
  var applicationStatuses = {1:"Submitted",2:"Under review",3:"Awaiting documents",4:"Shortlisted",5:"Accepted",6:"Rejected",7:"Withdrawn",Submitted:"Submitted",UnderReview:"Under review",AwaitingDocuments:"Awaiting documents",Shortlisted:"Shortlisted",Accepted:"Accepted",Rejected:"Rejected",Withdrawn:"Withdrawn"};
  var programmes = {1:"Learnership",2:"Short course",3:"Skills programme",4:"Qualification",5:"Other",Learnership:"Learnership",ShortCourse:"Short course",SkillsProgramme:"Skills programme",Qualification:"Qualification",Other:"Other"};

  document.getElementById("admin-welcome").textContent = "Signed in as " + email + ". Choose a dashboard to view current information from the KRS API.";
  function setMessage(text, type) { message.textContent = text || ""; message.className = "admin-message visible " + (type || "info"); }
  function first(item, keys, fallback) {
    for (var i = 0; item && i < keys.length; i++) if (item[keys[i]] !== undefined && item[keys[i]] !== null) return item[keys[i]];
    return fallback === undefined ? "" : fallback;
  }
  function list(payload, keys) {
    if (Array.isArray(payload)) return payload;
    for (var i = 0; payload && i < keys.length; i++) if (Array.isArray(payload[keys[i]])) return payload[keys[i]];
    return payload && Array.isArray(payload.data) ? payload.data : [];
  }
  function display(value, map) { if (value === null || value === undefined || value === "") return "—"; return map && map[value] ? map[value] : String(value).replace(/([a-z])([A-Z])/g, "$1 $2"); }
  function setText(id, value) { var el = document.getElementById(id); if (el) el.textContent = value; }
  function date(value) { if (!value) return "—"; var d = new Date(value); return isNaN(d.getTime()) ? "—" : d.toLocaleDateString("en-ZA"); }
  function cell(row, value) { var td = document.createElement("td"); td.textContent = value === null || value === undefined || value === "" ? "—" : String(value); row.appendChild(td); }
  function emptyRow(id, columns, text) {
    var body = document.getElementById(id); body.replaceChildren();
    var tr = document.createElement("tr"), td = document.createElement("td");
    td.colSpan = columns; td.className = "admin-empty"; td.textContent = text; tr.appendChild(td); body.appendChild(tr);
  }
  function renderBreakdown(id, rows, key, map) {
    var target = document.getElementById(id); target.replaceChildren();
    if (!rows.length) { var p = document.createElement("p"); p.className = "admin-muted"; p.textContent = "No records to display."; target.appendChild(p); return; }
    rows.forEach(function (item) {
      var row = document.createElement("div"); row.className = "admin-breakdown-row";
      var name = document.createElement("span"); name.textContent = display(item[key], map);
      var count = document.createElement("strong"); count.textContent = number(item.count);
      row.append(name, count); target.appendChild(row);
    });
  }
  async function apiGet(path) {
    if (!apiBase) throw new Error("The KRS API address is not configured.");
    var response;
    try { response = await fetch(apiBase + path, {method:"GET",mode:"cors",credentials:"omit",headers:{"Accept":"application/json","Authorization":"Bearer "+token}}); }
    catch (e) { throw new Error("The KRS API could not be reached. Check that the API is deployed and accessible."); }
    var payload = await response.json().catch(function () { return {}; });
    if (response.status === 401) {
      ["krs_access_token","krs_user_email","krs_user_roles"].forEach(function (key) { sessionStorage.removeItem(key); });
      window.location.replace("login.html"); throw new Error("Your session has expired. Please sign in again.");
    }
    if (response.status === 403) throw new Error("The API denied access. Confirm that this account has the System Administrator role.");
    if (response.status === 404) throw new Error("The requested dashboard endpoint was not found on the deployed API. Deploy the matching KRS API version first.");
    if (!response.ok) throw new Error(first(payload,["message","title"],"The API request failed (HTTP "+response.status+")."));
    return payload;
  }
  async function loadLearners() {
    var data = await apiGet("/api/admin/learner-overview");
    setText("stat-learners-total",number(data.totalLearners));
    setText("stat-learners-active",number(data.activeLearners));
    setText("stat-learners-applicant",number(data.applicantLearners));
    setText("stat-learners-completed",number(data.completedLearners));
    setText("stat-learners-inactive",number(data.inactiveLearners));
    setText("stat-learners-no-apps",number(data.learnersWithoutApplications));
    renderBreakdown("learner-programme-breakdown",data.programmeBreakdown || [],"programmeType",programmes);
    renderBreakdown("learner-application-breakdown",data.applicationStatuses || [],"status",applicationStatuses);
    var body = document.getElementById("recent-learners"); body.replaceChildren();
    (data.recentRegistrations || []).forEach(function (item) {
      var tr = document.createElement("tr");
      cell(tr,item.learnerNumber); cell(tr,item.fullName); cell(tr,item.emailAddress); cell(tr,display(item.status,learnerStatuses)); cell(tr,date(item.dateCreatedUtc)); body.appendChild(tr);
    });
    if (!body.children.length) emptyRow("recent-learners",5,"No learner registrations found.");
  }
  async function loadApplications() {
    var items = list(await apiGet("/api/applications"),["applications","items","results"]);
    var counts = {};
    items.forEach(function (item) { var name = display(item.status,applicationStatuses); counts[name] = (counts[name] || 0) + 1; });
    setText("stat-apps-total",number(items.length));
    setText("stat-apps-submitted",number(counts.Submitted));
    setText("stat-apps-review",number(counts["Under review"]));
    setText("stat-apps-docs",number(counts["Awaiting documents"]));
    setText("stat-apps-accepted",number(counts.Accepted));
    var body = document.getElementById("applications-table"); body.replaceChildren();
    items.slice(0,50).forEach(function (item) {
      var tr = document.createElement("tr");
      cell(tr,item.applicationNumber); cell(tr,item.learnerName); cell(tr,item.courseTitle); cell(tr,display(item.status,applicationStatuses)); cell(tr,date(item.dateSubmittedUtc)); cell(tr,number(item.documentCount)); body.appendChild(tr);
    });
    if (!body.children.length) emptyRow("applications-table",6,"No applications found.");
  }
  async function loadCourses() {
    var items = list(await apiGet("/api/courses"),["courses","items","results"]);
    function hasType(item, numeric, name) { return String(item.programmeType).toLowerCase() === String(numeric) || String(item.programmeType).toLowerCase() === name.toLowerCase(); }
    setText("stat-courses-total",number(items.length));
    setText("stat-courses-active",number(items.filter(function (x) { return x.isActive === true; }).length));
    setText("stat-courses-learnership",number(items.filter(function (x) { return hasType(x,1,"Learnership"); }).length));
    setText("stat-courses-short",number(items.filter(function (x) { return hasType(x,2,"ShortCourse"); }).length));
    setText("stat-courses-skills",number(items.filter(function (x) { return hasType(x,3,"SkillsProgramme"); }).length));
    var body = document.getElementById("courses-table"); body.replaceChildren();
    items.slice(0,100).forEach(function (item) {
      var tr = document.createElement("tr");
      cell(tr,item.courseCode); cell(tr,item.title); cell(tr,display(item.programmeType,programmes)); cell(tr,item.categoryName); cell(tr,number(item.moduleCount)); cell(tr,item.isActive ? "Active" : "Inactive"); body.appendChild(tr);
    });
    if (!body.children.length) emptyRow("courses-table",6,"No courses found.");
  }
  function getUserRoles(user) {
    var value = first(user,["roles","Roles","roleNames","RoleNames","role"]);
    if (Array.isArray(value)) return value.map(function (x) { return typeof x === "string" ? x : first(x,["name","Name","roleName","RoleName"]); }).filter(Boolean);
    return value ? String(value).split(",").map(function (x) { return x.trim(); }).filter(Boolean) : [];
  }
  function getUserStatus(user) {
    var active = first(user,["isActive","IsActive","active","Active","enabled","Enabled"]);
    if (typeof active === "boolean") return active ? "Active" : "Inactive";
    var lockout = first(user,["lockoutEndUtc","LockoutEndUtc","lockoutEnd","LockoutEnd"]);
    if (lockout && new Date(lockout) > new Date()) return "Locked";
    return "Not supplied";
  }
  function renderUsers() {
    var tbody = document.getElementById("users-table-body");
    var search = document.getElementById("user-search").value.trim().toLowerCase();
    var filtered = users.filter(function (user) {
      return (String(first(user,["email","Email","userName","UserName"]))+" "+getUserRoles(user).join(" ")).toLowerCase().includes(search);
    });
    setText("users-result-count",filtered.length+" of "+users.length+" account(s)");
    tbody.replaceChildren();
    if (!filtered.length) { emptyRow("users-table-body",4,users.length ? "No accounts match your search." : "The API returned no user accounts."); return; }
    filtered.forEach(function (user) {
      var tr = document.createElement("tr");
      cell(tr,first(user,["email","Email","userName","UserName"])); cell(tr,getUserRoles(user).join(", ") || "No roles returned"); cell(tr,getUserStatus(user)); cell(tr,first(user,["id","Id","userId","UserId"])); tbody.appendChild(tr);
    });
  }
  async function loadUsers() {
    var result = await Promise.all([apiGet("/api/admin/users?page=1&pageSize=100"),apiGet("/api/admin/users/roles")]);
    users = list(result[0],["users","Users","items","Items","results","Results"]);
    roles = list(result[1],["roles","Roles","items","Items","results","Results"]);
    var active = users.filter(function (x) { return getUserStatus(x) === "Active"; }).length;
    var inactive = users.filter(function (x) { return getUserStatus(x) === "Inactive" || getUserStatus(x) === "Locked"; }).length;
    setText("stat-users",number(users.length)); setText("stat-roles",number(roles.length));
    setText("stat-active",number(active)); setText("stat-inactive",number(inactive));
    renderUsers();
    var container = document.getElementById("roles-list"); container.replaceChildren();
    roles.forEach(function (role) {
      var name = typeof role === "string" ? role : first(role,["name","Name","roleName","RoleName"]);
      if (!name) return; var chip = document.createElement("span"); chip.className = "admin-role-chip"; chip.textContent = name; container.appendChild(chip);
    });
    if (!container.children.length) { container.textContent = "The API did not return any roles."; container.className = "admin-roles-list admin-muted"; }
    setText("users-last-updated","Updated "+new Date().toLocaleString("en-ZA"));
  }
  var loaders = {learners:loadLearners,applications:loadApplications,courses:loadCourses,users:loadUsers};
  async function loadDashboard(force) {
    if (loaded[activeDashboard] && !force) return;
    setMessage("Retrieving "+activeDashboard+" information from the KRS API…","info");
    document.getElementById("admin-refresh").disabled = true;
    try {
      await loaders[activeDashboard](); loaded[activeDashboard] = true;
      setText("dashboard-last-updated","Last updated: "+new Date().toLocaleString("en-ZA"));
      setMessage("The "+activeDashboard+" dashboard has been loaded successfully.","success");
    } catch (error) { setMessage(error.message || "Unable to load dashboard information.","error"); }
    finally { document.getElementById("admin-refresh").disabled = false; }
  }
  function switchDashboard(name) {
    activeDashboard = name;
    document.querySelectorAll(".admin-dashboard-tab").forEach(function (button) {
      var active = button.dataset.dashboard === name; button.classList.toggle("active",active); button.setAttribute("aria-pressed",active ? "true" : "false");
    });
    document.querySelectorAll(".admin-dashboard-view").forEach(function (view) { view.hidden = view.dataset.view !== name; });
    loadDashboard(false);
  }
  document.querySelectorAll(".admin-dashboard-tab").forEach(function (button) { button.addEventListener("click",function () { switchDashboard(button.dataset.dashboard); }); });
  document.getElementById("admin-refresh").addEventListener("click",function () { loadDashboard(true); });
  document.getElementById("user-search").addEventListener("input",renderUsers);
  document.getElementById("admin-signout").addEventListener("click",function () {
    ["krs_access_token","krs_user_email","krs_user_roles"].forEach(function (key) { sessionStorage.removeItem(key); });
    window.location.replace("login.html");
  });
  document.getElementById("export-users").addEventListener("click",function () {
    var rows = [["Email","Roles","Status","User ID"]];
    users.forEach(function (user) { rows.push([first(user,["email","Email","userName","UserName"]),getUserRoles(user).join("; "),getUserStatus(user),first(user,["id","Id","userId","UserId"])]); });
    var csv = rows.map(function (row) { return row.map(function (value) { return '"'+String(value || "").replace(/"/g,'""')+'"'; }).join(","); }).join("\r\n");
    var url = URL.createObjectURL(new Blob([csv],{type:"text/csv;charset=utf-8;"}));
    var link = document.createElement("a"); link.href = url; link.download = "krs-system-users.csv"; link.click(); URL.revokeObjectURL(url);
  });
  switchDashboard("learners");
});