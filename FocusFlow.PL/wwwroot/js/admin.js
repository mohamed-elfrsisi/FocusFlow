/* Admin dashboard. All privileged data and mutations are enforced by the API. */
(function () {
  "use strict";
  const $ = (id) => document.getElementById(id);
  const errorBox = $("admin-error");
  let searchTimer;

  function showError(message) { errorBox.textContent = message; errorBox.hidden = false; }
  function clearError() { errorBox.textContent = ""; errorBox.hidden = true; }
  function cell(text, className) {
    const td = document.createElement("td");
    td.textContent = text == null || text === "" ? "—" : String(text);
    if (className) td.className = className;
    return td;
  }
  function date(value) {
    if (!value) return "—";
    const parsed = new Date(value);
    return Number.isNaN(parsed.getTime()) ? "—" : parsed.toLocaleDateString();
  }

  async function authorizeAdmin() {
    const user = await Api.get("/auth/me", { allowUnauthorized: true });
    Api.setUser(user);
    if (user.role !== "Admin") {
      location.replace("dashboard.html");
      throw new Error("Administrator access is required.");
    }
  }

  async function loadOverview() {
    const stats = await Api.get("/admin/overview");
    $("stat-total").textContent = stats.totalUsers;
    $("stat-active").textContent = stats.activeUsers;
    $("stat-admins").textContent = stats.adminUsers;
    $("stat-new").textContent = stats.newUsersLast30Days;
    $("audit-count").textContent = `${stats.auditEvents} recorded events`;
  }

  async function loadUsers(search) {
    const users = await Api.get("/admin/users" + (search ? "?search=" + encodeURIComponent(search) : ""));
    const body = $("users-body");
    body.replaceChildren();
    if (!users.length) {
      const row = document.createElement("tr"); row.appendChild(cell("No users found.", "admin-muted")); row.firstChild.colSpan = 6; body.appendChild(row); return;
    }
    users.forEach((user) => {
      const row = document.createElement("tr");
      const identity = document.createElement("td");
      const name = document.createElement("div"); name.className = "admin-user"; name.textContent = user.fullName;
      const email = document.createElement("div"); email.className = "admin-user-email"; email.textContent = user.email;
      identity.append(name, email); row.appendChild(identity);
      const role = cell(user.role); const tag = document.createElement("span"); tag.className = "admin-tag" + (user.role === "Admin" ? " admin" : ""); tag.textContent = user.role; role.replaceChildren(tag); row.appendChild(role);
      row.appendChild(cell(user.isActive ? "Active" : "Suspended"));
      row.appendChild(cell(user.emailVerified ? "Verified" : "Unverified"));
      row.appendChild(cell(date(user.createdAt)));
      const actionCell = document.createElement("td");
      if (user.isActive) {
        const button = document.createElement("button"); button.type = "button"; button.className = "admin-action";
        button.textContent = user.role === "Admin" ? "Remove admin" : "Make admin";
        button.disabled = !user.emailVerified;
        button.title = user.emailVerified ? "Change account role" : "Email must be verified first";
        button.addEventListener("click", async () => {
          button.disabled = true; clearError();
          try {
            await Api.post(`/admin/users/${user.userId}/${user.role === "Admin" ? "demote" : "promote"}`, null);
            await Promise.all([loadUsers($("user-search").value.trim()), loadOverview(), loadAudit()]);
          } catch (error) { showError(error.message); button.disabled = false; }
        });
        actionCell.appendChild(button);
      } else actionCell.textContent = "—";
      row.appendChild(actionCell); body.appendChild(row);
    });
  }

  async function loadAudit() {
    const logs = await Api.get("/admin/audit-logs");
    const body = $("audit-body"); body.replaceChildren();
    if (!logs.length) { const row = document.createElement("tr"); const td = cell("No administrative activity yet.", "admin-muted"); td.colSpan = 5; row.appendChild(td); body.appendChild(row); return; }
    logs.forEach((log) => {
      const row = document.createElement("tr");
      row.appendChild(cell(new Date(log.createdAt).toLocaleString()));
      row.appendChild(cell(log.adminEmail));
      row.appendChild(cell(log.action));
      row.appendChild(cell(`${log.targetType}${log.targetId ? " #" + log.targetId : ""}`));
      row.appendChild(cell(log.details));
      body.appendChild(row);
    });
  }

  $("user-search").addEventListener("input", () => {
    clearTimeout(searchTimer);
    searchTimer = setTimeout(() => loadUsers($("user-search").value.trim()).catch((error) => showError(error.message)), 250);
  });

  authorizeAdmin().then(() => Promise.all([loadOverview(), loadUsers(""), loadAudit()]))
    .catch((error) => { if (error.status !== 401 && error.message !== "Administrator access is required.") showError(error.message); });
})();
