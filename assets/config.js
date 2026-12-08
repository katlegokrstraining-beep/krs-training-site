// KRS website API configuration.
// Production API is hosted separately from the static KRS website.
window.KRS_API_BASE_URL = window.location.hostname === "localhost" ||
  window.location.hostname === "127.0.0.1"
  ? "https://localhost:7280"
  : "https://krsonline.runasp.net";
