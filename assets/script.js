document.addEventListener("DOMContentLoaded", function () {
  // Remove any query string immediately. Credentials must never be kept in the page URL.
  if (window.location.search) {
    window.history.replaceState(null, document.title, window.location.pathname + window.location.hash);
  }

  var toggle = document.querySelector(".nav-toggle");
  var nav = document.querySelector(".primary-nav");
  if (toggle && nav) {
    toggle.addEventListener("click", function () {
      nav.classList.toggle("open");
      toggle.setAttribute("aria-expanded", nav.classList.contains("open"));
    });
  }

  var enquiryForm = document.querySelector("form.enquiry");
  if (enquiryForm) {
    enquiryForm.addEventListener("submit", function () {
      var status = document.getElementById("form-status");
      if (status) status.textContent = "Sending your enquiry…";
    });
  }

  // KRS portal login. Always send credentials as JSON in an HTTPS POST body.
  var loginForm = document.getElementById("krs-login-form");
  if (!loginForm) return;

  var loginStatus = document.getElementById("login-status");
  var loginButton = document.getElementById("login-submit");
  var accountPanel = document.getElementById("login-account");
  var accountDetails = document.getElementById("login-account-details");
  var logoutButton = document.getElementById("login-logout");

  function showLoginStatus(message, type) {
    if (!loginStatus) return;
    loginStatus.textContent = message;
    loginStatus.className = "login-status visible " + type;
  }

  var existingToken = sessionStorage.getItem("krs_access_token");
  if (existingToken && accountDetails && accountPanel) {
    var existingEmail = sessionStorage.getItem("krs_user_email") || "Signed-in user";
    var existingRoles = sessionStorage.getItem("krs_user_roles") || "";
    accountDetails.textContent = existingEmail + (existingRoles ? " · " + existingRoles : "");
    accountPanel.classList.add("visible");
    showLoginStatus("You already have an active sign-in session in this browser tab.", "success");
  }

  loginForm.addEventListener("submit", async function (event) {
    event.preventDefault();

    var apiBase = (window.KRS_API_BASE_URL || "").replace(/\/$/, "");
    if (!apiBase) {
      showLoginStatus("The KRS API address is not configured. Please contact the site administrator.", "error");
      return;
    }

    var emailInput = document.getElementById("login-email");
    var passwordInput = document.getElementById("login-password");
    var email = emailInput ? emailInput.value.trim() : "";
    var password = passwordInput ? passwordInput.value : "";

    if (!email || !password) {
      showLoginStatus("Enter your email address and password.", "error");
      return;
    }

    if (apiBase.indexOf("https://") !== 0 && window.location.protocol === "https:") {
      showLoginStatus("The login service must use HTTPS. Please contact the site administrator.", "error");
      return;
    }

    if (loginButton) {
      loginButton.disabled = true;
      loginButton.textContent = "Signing in…";
    }

    try {
      var response = await fetch(apiBase + "/api/auth/login", {
        method: "POST",
        mode: "cors",
        credentials: "omit",
        headers: { "Content-Type": "application/json", "Accept": "application/json" },
        body: JSON.stringify({ email: email, password: password })
      });

      var data = await response.json().catch(function () { return {}; });
      if (!response.ok) {
        if (response.status === 401) {
          throw new Error("The email address or password was not accepted.");
        }
        throw new Error(data.message || "Unable to sign in. Please try again.");
      }

      if (!data.accessToken) {
        throw new Error("The API response did not contain an access token. Please contact the site administrator.");
      }

      sessionStorage.setItem("krs_access_token", data.accessToken);
      sessionStorage.setItem("krs_user_email", data.email || email);
      sessionStorage.setItem("krs_user_roles", (data.roles || []).join(", "));

      if (accountDetails && accountPanel) {
        accountDetails.textContent = (data.email || email) +
          ((data.roles && data.roles.length) ? " · " + data.roles.join(", ") : "");
        accountPanel.classList.add("visible");
      }

      loginForm.reset();
      showLoginStatus("You have signed in successfully.", "success");
      var roleNames = (data.roles || []).map(function (role) { return String(role).toLowerCase(); });
      if (roleNames.some(function (role) { return ["system administrator", "training coordinator", "administrator"].includes(role); })) {
        window.location.assign("admin.html");
        return;
      }
    } catch (error) {
      showLoginStatus(error.message || "The KRS API could not be reached. Please try again.", "error");
    } finally {
      if (loginButton) {
        loginButton.disabled = false;
        loginButton.textContent = "Sign in";
      }
    }
  });

  if (logoutButton) {
    logoutButton.addEventListener("click", function () {
      sessionStorage.removeItem("krs_access_token");
      sessionStorage.removeItem("krs_user_email");
      sessionStorage.removeItem("krs_user_roles");
      if (accountPanel) accountPanel.classList.remove("visible");
      if (loginForm) loginForm.reset();
      showLoginStatus("You have signed out of this browser tab.", "success");
    });
  }
});
