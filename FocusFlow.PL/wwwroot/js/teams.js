/* Teams list: create, search, invite links, pending requests. */
(function () {
  "use strict";

  const PENDING_KEY = "ff_pending_teams";
  const grid = document.getElementById("teams-grid");
  const loading = document.getElementById("teams-loading");
  const content = document.getElementById("teams-content");
  const errorBox = document.getElementById("teams-error");
  const pendingSection = document.getElementById("pending-section");
  const pendingList = document.getElementById("pending-list");
  let teams = [];
  let pending = readPending();

  function readPending() {
    try {
      return JSON.parse(localStorage.getItem(PENDING_KEY) || "{}");
    } catch {
      return {};
    }
  }

  function savePending() {
    localStorage.setItem(PENDING_KEY, JSON.stringify(pending));
  }

  function markPending(teamId, name) {
    pending[teamId] = name;
    savePending();
    renderPending();
  }

  function clearPending(teamId) {
    delete pending[teamId];
    savePending();
    renderPending();
  }

  function renderPending() {
    const entries = Object.entries(pending).filter(([id]) => !teams.some((team) => String(team.teamId) === String(id)));
    pendingSection.hidden = entries.length === 0;
    UI.clear(pendingList);
    entries.forEach(([id, name]) => {
      const row = UI.el("div", { class: "list-row" }, [
        UI.el("div", { class: "list-row-main" }, [
          UI.el("div", { class: "list-row-title", text: name || "Team " + id }),
          UI.el("div", { class: "list-row-sub", text: "Request sent — waiting for the owner." })
        ]),
        (() => {
          const remove = UI.el("button", { class: "btn btn-ghost btn-sm", type: "button", text: "Dismiss" });
          remove.addEventListener("click", () => clearPending(id));
          return remove;
        })()
      ]);
      pendingList.appendChild(row);
    });
  }

  function teamCard(team) {
    const card = UI.el("article", { class: "team-card" }, [
      UI.el("div", { class: "team-card-top" }, [
        UI.el("div", null, [
          UI.el("h2", { class: "team-card-name", text: team.name }),
          UI.el("div", { class: "team-card-meta", text: team.memberCount + (team.memberCount === 1 ? " member" : " members") })
        ]),
        UI.el("span", { class: "badge " + (team.role === "Owner" ? "badge-primary" : ""), text: team.role })
      ]),
      team.hasActiveSession ? UI.el("span", { class: "badge badge-success", text: "● Session running" }) : null,
      UI.el("div", { class: "team-card-foot" }, [
        team.hasActiveSession
          ? UI.el("a", { class: "btn btn-primary btn-sm", href: "session-room.html?sessionId=" + team.activeSessionId, text: "Enter Session" })
          : UI.el("a", { class: "btn btn-primary btn-sm", href: "team-room.html?teamId=" + team.teamId, text: "Enter Team Room" })
      ])
    ]);
    return card;
  }

  async function loadTeams() {
    loading.hidden = false;
    content.hidden = true;
    errorBox.hidden = true;
    try {
      teams = await Api.get("/teams");
      teams.forEach((team) => clearPending(team.teamId));
      loading.hidden = true;
      content.hidden = false;
      UI.clear(grid);
      if (!teams.length) {
        grid.appendChild(UI.emptyState("◎", "No teams yet", "Create a team for your study group, or join one with an invite link.", {
          label: "Create a Team",
          onClick: openCreateDialog
        }));
      } else {
        teams.forEach((team) => grid.appendChild(teamCard(team)));
      }
      renderPending();
      if (UI.getParam("join")) handleInvite(UI.getParam("join"));
    } catch (error) {
      loading.hidden = true;
      errorBox.hidden = false;
      UI.clear(errorBox);
      errorBox.appendChild(UI.errorBlock(error.message, loadTeams));
    }
  }

  function openCreateDialog() {
    const name = UI.el("input", { class: "input", type: "text", maxlength: "80", placeholder: "e.g. Calculus Crew" });
    let mode = "Pomodoro";
    const cards = [];
    function modeCard(value, icon, title, description) {
      const card = UI.el("button", { class: "mode-card" + (value === mode ? " selected" : ""), type: "button" }, [
        UI.el("span", { class: "mode-icon", "aria-hidden": "true", text: icon }),
        UI.el("span", { class: "mode-title", text: title }),
        UI.el("span", { class: "mode-desc", text: description })
      ]);
      card.addEventListener("click", () => {
        mode = value;
        cards.forEach((c) => c.classList.toggle("selected", c === card));
      });
      cards.push(card);
      return card;
    }
    const body = UI.el("form", null, [
      UI.field("Team name", name, "3–80 characters. Team names are unique."),
      UI.el("div", { class: "label mb-2", text: "Study mode" }),
      UI.el("div", { class: "mode-options" }, [
        modeCard("Pomodoro", "◷", "Pomodoro", "Focus and break cycles for the team."),
        modeCard("Normal", "◔", "Normal", "A simple shared clock.")
      ])
    ]);
    UI.modal({
      title: "Create a team",
      body,
      actions: [
        { label: "Cancel", className: "btn-ghost" },
        {
          label: "Create team",
          className: "btn-primary",
          onClick: async ({ button }) => {
            if (name.value.trim().length < 3) {
              UI.showFieldError(name, "Use at least 3 characters.");
              return false;
            }
            UI.setLoading(button, true, "Creating…");
            try {
              const team = await Api.post("/teams", { teamName: name.value.trim(), studyMode: mode });
              location.href = "team-room.html?teamId=" + team.teamId;
            } catch (error) {
              UI.toast(error.message, "error");
              UI.setLoading(button, false);
              return false;
            }
          }
        }
      ]
    });
  }

  function openJoinDialog() {
    let tab = "search";
    const searchInput = UI.el("input", { class: "input", type: "search", placeholder: "Search by team name", "aria-label": "Team name" });
    const searchButton = UI.el("button", { class: "btn btn-primary", type: "button", text: "Search" });
    const results = UI.el("div", { class: "mt-4", "aria-live": "polite" });
    const searchPanel = UI.el("div", { class: "tab-panel" }, [
      UI.el("div", { class: "team-search" }, [searchInput, searchButton]),
      results
    ]);

    const inviteInput = UI.el("input", { class: "input", type: "text", placeholder: "Paste an invite link or token" });
    const inviteButton = UI.el("button", { class: "btn btn-primary", type: "button", text: "Join team" });
    const invitePanel = UI.el("div", { class: "tab-panel" }, [
      UI.el("p", { class: "small muted mb-4", text: "Open teams add you immediately. Closed teams send a request to the owner." }),
      UI.el("div", { class: "team-search" }, [inviteInput, inviteButton])
    ]);
    invitePanel.hidden = true;

    const tabSearch = UI.el("button", { class: "tab active", type: "button", text: "Search by name" });
    const tabInvite = UI.el("button", { class: "tab", type: "button", text: "Use invite link" });
    function selectTab(value) {
      tab = value;
      tabSearch.classList.toggle("active", value === "search");
      tabInvite.classList.toggle("active", value === "invite");
      searchPanel.hidden = value !== "search";
      invitePanel.hidden = value !== "invite";
    }
    tabSearch.addEventListener("click", () => selectTab("search"));
    tabInvite.addEventListener("click", () => selectTab("invite"));

    const body = UI.el("div", null, [
      UI.el("div", { class: "tabs" }, [tabSearch, tabInvite]),
      searchPanel,
      invitePanel
    ]);

    async function search() {
      const term = searchInput.value.trim();
      if (!term) {
        UI.showFieldError(searchInput, "Enter a team name.");
        return;
      }
      UI.setLoading(searchButton, true, "Searching…");
      UI.clear(results);
      try {
        const found = await Api.get("/teams/search?name=" + encodeURIComponent(term));
        if (!found.length) {
          results.appendChild(UI.emptyState("⌕", "Team not found", "Check the spelling or ask the owner for an invite link."));
        } else {
          found.forEach((team) => {
            const isMember = teams.some((t) => t.teamId === team.teamId);
            const isPending = pending[team.teamId] || isMember;
            const button = UI.el("button", {
              class: "btn btn-sm " + (isPending ? "" : "btn-primary"),
              type: "button",
              text: isMember ? "Member" : (pending[team.teamId] ? "Request sent" : "Request to join"),
              disabled: Boolean(isPending)
            });
            button.addEventListener("click", async () => {
              UI.setLoading(button, true, "Sending…");
              try {
                await Api.post("/teams/" + team.teamId + "/join-request");
                markPending(team.teamId, team.teamName);
                button.textContent = "Request sent";
                button.disabled = true;
                UI.toast("Request sent. The owner will review it.", "success");
              } catch (error) {
                UI.toast(error.message, "error");
                UI.setLoading(button, false);
              }
            });
            results.appendChild(UI.el("div", { class: "search-result" }, [
              UI.el("div", { class: "search-result-main" }, [
                UI.el("div", { class: "search-result-name", text: team.teamName }),
                UI.el("div", { class: "search-result-meta", text: team.memberCount + (team.memberCount === 1 ? " member" : " members") })
              ]),
              button
            ]));
          });
        }
      } catch (error) {
        UI.clear(results);
        results.appendChild(UI.errorBlock(error.message, search));
      } finally {
        UI.setLoading(searchButton, false);
      }
    }

    searchButton.addEventListener("click", search);
    searchInput.addEventListener("keydown", (event) => {
      if (event.key === "Enter") {
        event.preventDefault();
        search();
      }
    });

    inviteButton.addEventListener("click", async () => {
      const token = extractToken(inviteInput.value);
      if (!token) {
        UI.showFieldError(inviteInput, "Paste a valid invite link or token.");
        return;
      }
      await joinByToken(token, inviteButton);
    });

    UI.modal({ title: "Join a team", body, size: "lg" });
  }

  function extractToken(value) {
    const text = String(value || "").trim();
    if (!text) return "";
    try {
      const url = new URL(text, location.origin);
      return url.searchParams.get("join") || url.pathname.split("/").filter(Boolean).pop() || "";
    } catch {
      return text;
    }
  }

  async function joinByToken(token, button) {
    if (button) UI.setLoading(button, true, "Joining…");
    try {
      const result = await Api.post("/teams/invite/" + encodeURIComponent(token) + "/join");
      if (result.status === "joined") {
        location.href = "team-room.html?teamId=" + result.teamId;
        return;
      }
      let name = "Team " + result.teamId;
      try {
        const preview = await Api.get("/teams/invite/" + encodeURIComponent(token), { allowUnauthorized: true });
        name = preview.teamName;
      } catch {
        /* ignore */
      }
      markPending(result.teamId, name);
      UI.toast("Request sent. The owner will review it.", "success");
      if (button) UI.setLoading(button, false);
      const dialog = document.querySelector(".modal-backdrop");
      if (dialog) dialog.remove();
    } catch (error) {
      UI.toast(error.message, "error");
      if (button) UI.setLoading(button, false);
    }
  }

  async function handleInvite(token) {
    if (!token) return;
    try {
      const preview = await Api.get("/teams/invite/" + encodeURIComponent(token), { allowUnauthorized: true });
      const body = UI.el("div", { class: "state-panel" }, [
        UI.el("div", { class: "state-icon", "aria-hidden": "true", text: "◎" }),
        UI.el("h2", { text: preview.teamName }),
        UI.el("p", { text: preview.accessMode === "Open" ? "This team is open. Join and start studying together." : "This team is closed. Your request will be sent to the owner." })
      ]);
      UI.modal({
        title: "Team invite",
        body,
        actions: [
          { label: "Not now", className: "btn-ghost" },
          {
            label: preview.accessMode === "Open" ? "Join team" : "Request to join",
            className: "btn-primary",
            onClick: async ({ button }) => {
              await joinByToken(token, button);
              return false;
            }
          }
        ]
      });
    } catch (error) {
      UI.toast(error.message, "error");
    }
  }

  document.getElementById("create-team").addEventListener("click", openCreateDialog);
  document.getElementById("join-team").addEventListener("click", openJoinDialog);

  loadTeams();
})();
