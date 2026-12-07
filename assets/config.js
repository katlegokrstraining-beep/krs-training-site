// KRS website API configuration.
// Local development uses the API's Visual Studio HTTPS profile.
// Replace the production placeholder with the deployed HTTPS API origin.
window.KRS_API_BASE_URL = window.location.hostname === "localhost" ||
  window.location.hostname === "127.0.0.1"
  ? "https://localhost:7280"
  : "https://YOUR-KRS-API-HOST";
