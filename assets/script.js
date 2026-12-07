document.addEventListener("DOMContentLoaded", function () {
  var toggle = document.querySelector(".nav-toggle");
  var nav = document.querySelector(".primary-nav");
  if (toggle && nav) {
    toggle.addEventListener("click", function () {
      nav.classList.toggle("open");
      var expanded = nav.classList.contains("open");
      toggle.setAttribute("aria-expanded", expanded);
    });
  }

  var form = document.querySelector("form.enquiry");
  if (form) {
    form.addEventListener("submit", function (e) {
      var status = document.getElementById("form-status");
      if (status) {
        status.textContent = "Sending your enquiry…";
      }
    });
  }
});


  // KRS portal login: authentication is handled by the KRS API.
  var loginForm = document.getElementById("krs-login-form");
  if (loginForm) {
    var loginStatus = document.getElementById("login-status");
    var loginButton = document.getElementById("login-submit");
    var accountPanel = document.getElementById("login-account");
    var accountDetails = document.getElementById("login-account-details");
    var logoutButton = document.getElementById("login-logout");

    function showLoginStatus(message, type) {
      loginStatus.textContent = message;
      loginStatus.className = "login-status visible " + type;
    }

    var existingToken = sessionStorage.getItem("krs_access_token");
    if (existingToken) {
      var existingEmail = sessionStorage.getItem("krs_user_email") || "Signed-in user";
      var existingRoles = sessionStorage.getItem("krs_user_roles") || "";
      accountDetails.textContent = existingEmail + (existingRoles ? " · " + existingRoles : "");
      accountPanel.classList.add("visible");
      showLoginStatus("You already have an active sign-in session in this browser tab.", "success");
    }

    loginForm.addEventListener("submit", async function (event) {
      event.preventDefault();
      var apiBase = (window.KRS_API_BASE_URL || "").replace(/\/$/, "");
      if (!apiBase || apiBase.indexOf("YOUR-KRS-API-HOST") !== -1) {
        showLoginStatus("The KRS API address has not been configured yet. Update assets/config.js after the API is deployed.", "error");
        return;
      }

      var email = document.getElementById("login-email").value.trim();
      var password = document.getElementById("login-password").value;
      loginButton.disabled = true;
      loginButton.textContent = "Signing in…";

      try {
        var response = await fetch(apiBase + "/api/auth/login", {
          method: "POST",
          headers: { "Content-Type": "application/json" },
          body: JSON.stringify({ email: email, password: password })
        });
        var data = await response.json().catch(function () { return {}; });
        if (!response.ok) throw new Error(data.message || "Unable to sign in. Check your email and password.");

        sessionStorage.setItem("krs_access_token", data.accessToken);
        sessionStorage.setItem("krs_user_email", data.email || email);
        sessionStorage.setItem("krs_user_roles", (data.roles || []).join(", "));
        accountDetails.textContent = (data.email || email) +
          ((data.roles && data.roles.length) ? " · " + data.roles.join(", ") : "");
        accountPanel.classList.add("visible");
        loginForm.reset();
        showLoginStatus("You have signed in successfully. Your KRS access token is active for this browser tab.", "success");
      } catch (error) {
        showLoginStatus(error.message || "The KRS API could not be reached. Please try again.", "error");
      } finally {
        loginButton.disabled = false;
        loginButton.textContent = "Sign in";
      }
    });

    if (logoutButton) {
      logoutButton.addEventListener("click", function () {
        sessionStorage.removeItem("krs_access_token");
        sessionStorage.removeItem("krs_user_email");
        sessionStorage.removeItem("krs_user_roles");
        accountPanel.classList.remove("visible");
        showLoginStatus("You have signed out of this browser tab.", "success");
      });
    }
  }
