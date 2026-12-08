document.addEventListener("DOMContentLoaded", function () {
  var token = sessionStorage.getItem("krs_access_token");
  var email = sessionStorage.getItem("krs_user_email") || "Administrator";
  var storedRoles = (sessionStorage.getItem("krs_user_roles") || "")
    .split(",").map(function (role) { return role.trim().toLowerCase(); }).filter(Boolean);

  var isSystemAdmin = storedRoles.some(function (role) {
    return role === "systemadministrator" || role === "system administrator";
  });

  if (!token || !isSystemAdmin) {
    window.location.replace("login.html?returnUrl=admin");
    return;
  }

  var apiBase = (window.KRS_API_BASE_URL || "").replace(/\/$/, "");
  var users = [];
  var roles = [];

  document.getElementById("admin-welcome").textContent = "Signed in as " + email + ". System information is loaded directly from the API.";
  var message = document.getElementById("admin-message");

  function setMessage(text, type) {
    message.textContent = text || "";
    message.className = "admin-message" + (text ? " visible " + (type || "info") : "");
  }

  function normaliseList(payload, keys) {
    if (Array.isArray(payload)) return payload;
    if (!payload || typeof payload !== "object") return [];
    for (var i = 0; i < keys.length; i++) {
      if (Array.isArray(payload[keys[i]])) return payload[keys[i]];
    }
    if (payload.data && Array.isArray(payload.data)) return payload.data;
    if (payload.items && Array.isArray(payload.items)) return payload.items;
    return [];
  }

  function valueOf(item, names) {
    for (var i = 0; i < names.length; i++) {
      if (item && item[names[i]] !== undefined && item[names[i]] !== null) return item[names[i]];
    }
    return "";
  }

  function getUserRoles(user) {
    var value = valueOf(user, ["roles", "Roles", "roleNames", "RoleNames", "role"]);
    if (Array.isArray(value)) return value.map(function (x) {
      return typeof x === "string" ? x : valueOf(x, ["name", "Name", "roleName", "RoleName"]);
    }).filter(Boolean);
    return value ? String(value).split(",").map(function (x) { return x.trim(); }).filter(Boolean) : [];
  }

  function getStatus(user) {
    var active = valueOf(user, ["isActive", "IsActive", "active", "Active", "enabled", "Enabled"]);
    if (typeof active === "boolean") return active ? "Active" : "Inactive";
    if (typeof active === "string" && /^(true|false)$/i.test(active)) return active.toLowerCase() === "true" ? "Active" : "Inactive";
    var lockout = valueOf(user, ["lockoutEnd", "LockoutEnd"]);
    if (lockout) {
      var lockoutDate = new Date(lockout);
      if (!isNaN(lockoutDate.getTime()) && lockoutDate > new Date()) return "Locked";
    }
    return "Not supplied";
  }

  function safeText(value) {
    return String(value === undefined || value === null || value === "" ? "—" : value);
  }

  function renderUsers() {
    var tbody = document.getElementById("users-table-body");
    var search = document.getElementById("user-search").value.trim().toLowerCase();
    var filtered = users.filter(function (user) {
      var userEmail = valueOf(user, ["email", "Email", "userName", "UserName"]);
      var userRoles = getUserRoles(user).join(" ");
      return (String(userEmail) + " " + userRoles).toLowerCase().includes(search);
    });

    document.getElementById("users-result-count").textContent =
      filtered.length + " of " + users.length + " account(s)";

    if (!filtered.length) {
      tbody.innerHTML = '<tr><td colspan="4" class="admin-empty">' +
        (users.length ? "No accounts match your search." : "The API returned no user accounts.") +
        "</td></tr>";
      return;
    }

    tbody.replaceChildren();
    filtered.forEach(function (user) {
      var tr = document.createElement("tr");
      var userId = valueOf(user, ["id", "Id", "userId", "UserId"]);
      var userEmail = valueOf(user, ["email", "Email", "userName", "UserName"]);
      var userRoles = getUserRoles(user);
      var status = getStatus(user);

      [safeText(userEmail), userRoles.length ? userRoles.join(", ") : "No roles returned", status, safeText(userId)]
        .forEach(function (value, index) {
          var td = document.createElement("td");
          td.textContent = value;
          if (index === 2) {
            var state = document.createElement("span");
            state.className = "admin-status " + status.toLowerCase().replace(/[^a-z]+/g, "-");
            state.textContent = value;
            td.replaceChildren(state);
          }
          tr.appendChild(td);
        });
      tbody.appendChild(tr);
    });
  }

  function renderStats() {
    var active = users.filter(function (user) { return getStatus(user) === "Active"; }).length;
    var inactive = users.filter(function (user) { return getStatus(user) === "Inactive"; }).length;
    var statusProvided = users.some(function (user) {
      return getStatus(user) === "Active" || getStatus(user) === "Inactive";
    });

    document.getElementById("stat-users").textContent = users.length.toLocaleString();
    document.getElementById("stat-roles").textContent = roles.length.toLocaleString();
    document.getElementById("stat-active").textContent = statusProvided ? active.toLocaleString() : "—";
    document.getElementById("stat-inactive").textContent = statusProvided ? inactive.toLocaleString() : "—";
  }

  function renderRoles() {
    var container = document.getElementById("roles-list");
    container.replaceChildren();
    if (!roles.length) {
      container.textContent = "The API did not return any roles.";
      container.className = "admin-roles-list admin-muted";
      return;
    }
    roles.forEach(function (role) {
      var name = typeof role === "string" ? role : valueOf(role, ["name", "Name", "roleName", "RoleName"]);
      if (!name) return;
      var chip = document.createElement("span");
      chip.className = "admin-role-chip";
      chip.textContent = name;
      container.appendChild(chip);
    });
  }

  async function apiGet(path) {
    var response = await fetch(apiBase + path, {
      method: "GET",
      mode: "cors",
      credentials: "omit",
      headers: { "Accept": "application/json", "Authorization": "Bearer " + token }
    });
    var payload = await response.json().catch(function () { return {}; });
    if (response.status === 401) {
      sessionStorage.removeItem("krs_access_token");
      sessionStorage.removeItem("krs_user_email");
      sessionStorage.removeItem("krs_user_roles");
      window.location.replace("login.html");
      throw new Error("Your session has expired. Please sign in again.");
    }
    if (response.status === 403) throw new Error("The API denied administrator access. Confirm this account has the SystemAdministrator role.");
    if (!response.ok) throw new Error(payload.message || payload.title || "The API request failed (" + response.status + ").");
    return payload;
  }

  async function loadDashboard() {
    if (!apiBase) {
      setMessage("The API address is not configured.", "error");
      return;
    }
    setMessage("Retrieving the latest information from the KRS API…", "info");
    document.getElementById("admin-refresh").disabled = true;
    try {
      var results = await Promise.all([
        apiGet("/api/admin/users"),
        apiGet("/api/admin/users/roles")
      ]);
      users = normaliseList(results[0], ["users", "Users", "items", "Items", "results", "Results"]);
      roles = normaliseList(results[1], ["roles", "Roles", "items", "Items", "results", "Results"]);
      renderStats();
      renderUsers();
      renderRoles();
      document.getElementById("users-last-updated").textContent = "Updated " + new Date().toLocaleString();
      setMessage("Dashboard data loaded successfully from the KRS API.", "success");
    } catch (error) {
      setMessage(error.message || "Unable to load dashboard information.", "error");
      document.getElementById("users-table-body").innerHTML =
        '<tr><td colspan="4" class="admin-empty">User data could not be loaded. Check the API response and try again.</td></tr>';
    } finally {
      document.getElementById("admin-refresh").disabled = false;
    }
  }

  document.getElementById("admin-refresh").addEventListener("click", loadDashboard);
  document.getElementById("user-search").addEventListener("input", renderUsers);
  document.getElementById("admin-signout").addEventListener("click", function () {
    sessionStorage.removeItem("krs_access_token");
    sessionStorage.removeItem("krs_user_email");
    sessionStorage.removeItem("krs_user_roles");
    window.location.replace("login.html");
  });
  document.getElementById("export-users").addEventListener("click", function () {
    var rows = [["Email", "Roles", "Status", "User ID"]];
    users.forEach(function (user) {
      rows.push([
        valueOf(user, ["email", "Email", "userName", "UserName"]),
        getUserRoles(user).join("; "),
        getStatus(user),
        valueOf(user, ["id", "Id", "userId", "UserId"])
      ]);
    });
    var csv = rows.map(function (row) {
      return row.map(function (cell) { return '"' + String(cell || "").replace(/"/g, '""') + '"'; }).join(",");
    }).join("\r\n");
    var blob = new Blob([csv], { type: "text/csv;charset=utf-8;" });
    var url = URL.createObjectURL(blob);
    var link = document.createElement("a");
    link.href = url;
    link.download = "krs-system-users.csv";
    link.click();
    URL.revokeObjectURL(url);
  });

  loadDashboard();
});
