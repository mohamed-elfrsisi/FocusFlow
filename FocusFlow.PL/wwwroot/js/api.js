/* Focus Flow API client. Authentication is handled by secure HttpOnly cookies. */
(function () {
  "use strict";

  const USER_KEY = "ff_user";

  class ApiError extends Error {
    constructor(message, status, code, details) {
      super(message);
      this.name = "ApiError";
      this.status = status;
      this.code = code;
      this.details = details;
    }
  }

  function setSession(user) {
    localStorage.setItem(USER_KEY, JSON.stringify(user));
  }

  function getUser() {
    try {
      return JSON.parse(localStorage.getItem(USER_KEY) || "null");
    } catch {
      return null;
    }
  }

  function setUser(user) {
    localStorage.setItem(USER_KEY, JSON.stringify(user));
  }

  function clearSession() {
    localStorage.removeItem(USER_KEY);
  }

  async function parseError(response) {
    let payload = null;
    try {
      payload = await response.json();
    } catch {
      /* empty body */
    }
    const message =
      (payload && (payload.message || payload.error)) ||
      (response.status === 401 ? "Please log in again." : "Something went wrong. Please try again.");
    return new ApiError(message, response.status, payload && payload.error, payload && payload.details);
  }

  async function request(path, options = {}) {
    const headers = Object.assign({ Accept: "application/json" }, options.headers || {});

    let body = options.body;
    if (body !== undefined && body !== null && !(body instanceof FormData)) {
      headers["Content-Type"] = "application/json";
      body = JSON.stringify(body);
    }

    let response;
    try {
      response = await fetch("/api" + path, {
        method: options.method || "GET",
        headers,
        body,
        credentials: "same-origin",
        signal: options.signal
      });
    } catch (error) {
      if (error.name === "AbortError") throw error;
      throw new ApiError("Cannot reach the server. Check your connection and try again.", 0, "network_error");
    }

    if (response.status === 401 && !options.allowUnauthorized) {
      clearSession();
      if (!location.pathname.endsWith("/login") && location.pathname !== "/") {
        location.replace("/login?expired=1");
      }
      throw await parseError(response);
    }

    if (!response.ok) {
      throw await parseError(response);
    }

    if (response.status === 204) return null;
    const type = response.headers.get("content-type") || "";
    if (type.includes("application/json")) return response.json();
    return response;
  }

  async function upload(path, formData, onProgress) {
    return new Promise((resolve, reject) => {
      const xhr = new XMLHttpRequest();
      xhr.open("POST", "/api" + path);
      xhr.responseType = "text";
      if (onProgress) {
        xhr.upload.onprogress = (event) => {
          if (event.lengthComputable) onProgress(Math.round((event.loaded / event.total) * 100));
        };
      }
      xhr.onload = () => {
        let payload = null;
        try {
          payload = xhr.responseText ? JSON.parse(xhr.responseText) : null;
        } catch {
          /* non-json */
        }
        if (xhr.status >= 200 && xhr.status < 300) {
          resolve(payload);
        } else if (xhr.status === 401) {
          clearSession();
          location.replace("/login?expired=1");
          reject(new ApiError("Please log in again.", 401, "unauthorized"));
        } else {
          reject(new ApiError(
            (payload && (payload.message || payload.error)) || "Upload failed.",
            xhr.status,
            payload && payload.error,
            payload && payload.details
          ));
        }
      };
      xhr.onerror = () => reject(new ApiError("Cannot reach the server.", 0, "network_error"));
      missing.clear();
      xhr.send(formData);
    });
  }

  const missing = new Set(); // files already known to be absent (e.g. no profile picture)

  async function fetchBlob(path) {
    if (missing.has(path)) throw new ApiError("Not found.", 404);
    const headers = {};
    const response = await fetch("/api" + path, { headers, credentials: "same-origin", cache: "no-store" });
    if (response.status === 404) missing.add(path);
    if (!response.ok) throw await parseError(response);
    return response.blob();
  }

  window.Api = {
    ApiError,
    getUser,
    setUser,
    setSession,
    clearSession,
    request,
    upload,
    fetchBlob,
    get: (path, options) => request(path, Object.assign({ method: "GET" }, options)),
    post: (path, body, options) => request(path, Object.assign({ method: "POST", body }, options)),
    put: (path, body, options) => request(path, Object.assign({ method: "PUT", body }, options)),
    patch: (path, body, options) => request(path, Object.assign({ method: "PATCH", body }, options)),
    del: (path, options) => request(path, Object.assign({ method: "DELETE" }, options))
  };
})();
