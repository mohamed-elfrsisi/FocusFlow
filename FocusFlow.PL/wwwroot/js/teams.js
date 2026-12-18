/* Teams: data + dialogs for creating, joining and switching teams. The workspace itself is built by community/main.js. */
(function () {
  "use strict";

  /** Translate a UI key; extra arguments fill {0}, {1}, ... in the string. */
  function T(key) {
    return window.FocusFlowI18n ? window.FocusFlowI18n.t.apply(null, arguments) : key;
  }

  const PENDING_KEY = "ff_pending_teams";
  let teams = [];
  let pending = readPending();

  function readPending() {
    try { return JSON.parse(localStorage.getItem(PENDING_KEY) || "{}"); } catch { return {}; }
  }
  function savePending() { localStorage.setItem(PENDING_KEY, JSON.stringify(pending)); }
  function markPending(teamId, name) { pending[teamId] = name; savePending(); window.dispatchEvent(new Event("ff:pending-teams")); }
  function clearPending(teamId) {
    if (!(teamId in pending)) return;
    delete pending[teamId];
    savePending();
    window.dispatchEvent(new Event("ff:pending-teams"));
  }
  function memberWord(count) { return count === 1 ? T("Teams.MemberOne") : T("Teams.MemberWord", count); }

  function renderMobileTeams() {
    const host = document.getElementById("m-teams-list");
    if (!host) return;
    UI.clear(host);
    if (!teams.length) {
      const create = UI.el("button", { class: "btn btn-primary", type: "button", text: T("Teams.CreateTitle") });
      create.addEventListener("click", openCreateDialog);
      const join = UI.el("button", { class: "btn", type: "button", text: T("Teams.JoinTitle") });
      join.addEventListener("click", openJoinDialog);
      host.appendChild(UI.el("div", { class: "m-teams-empty" }, [
        UI.el("strong", { text: T("Teams.NoTeams") }),
        UI.el("p", { text: T("Teams.NoTeamsHint") }),
        UI.el("div", { class: "m-teams-empty-actions" }, [create, join])
      ]));
      return;
    }
    teams.forEach((team) => {
      const sub = [memberWord(team.memberCount)];
      if (team.role) sub.push(team.role);
      if (team.hasActiveSession) sub.push(T("Teams.FocusLive"));
      host.appendChild(UI.el("a", { class: "m-row", href: "/teams?teamId=" + team.teamId }, [
        UI.el("span", { class: "m-row-ico", "aria-hidden": "true", text: "#" }),
        UI.el("div", { class: "m-row-main" }, [
          UI.el("div", { class: "m-row-title", text: team.name }),
          UI.el("div", { class: "m-row-sub", text: sub.join(" · ") })
        ]),
        team.hasActiveSession ? UI.el("span", { class: "ff-live-pip", title: T("Teams.SessionLive") }) : null,
        UI.el("span", { class: "m-row-meta", "aria-hidden": "true", text: "›" })
      ]));
    });
    Object.entries(pending)
      .filter(([id]) => !teams.some((team) => String(team.teamId) === String(id)))
      .forEach(([id, name]) => {
        const dismiss = UI.el("button", { class: "btn btn-ghost btn-sm", type: "button", text: T("Teams.Dismiss") });
        dismiss.addEventListener("click", () => clearPending(Number(id)));
        host.appendChild(UI.el("div", { class: "m-row" }, [
          UI.el("span", { class: "m-row-ico", "aria-hidden": "true", text: "⏳" }),
          UI.el("div", { class: "m-row-main" }, [
            UI.el("div", { class: "m-row-title", text: name || T("Teams.TeamLabel") + " " + id }),
            UI.el("div", { class: "m-row-sub", text: T("Teams.RequestWaiting") })
          ]),
          dismiss
        ]));
      });
  }

  function bindMobileActions() {
    const create = document.getElementById("m-teams-create");
    const join = document.getElementById("m-teams-join");
    if (create) create.addEventListener("click", openCreateDialog);
    if (join) join.addEventListener("click", openJoinDialog);
    window.addEventListener("ff:pending-teams", renderMobileTeams);
  }
  bindMobileActions();

  function openCreateDialog() {
    const name = UI.el("input", { class: "input", type: "text", maxlength: "80", placeholder: T("Teams.NamePlaceholder") });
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
      UI.field(T("Teams.NameLabel"), name, T("Teams.NameHint")),
      UI.el("div", { class: "label mb-2", text: T("Teams.StudyMode") }),
      UI.el("div", { class: "mode-options" }, [
        modeCard("Pomodoro", "◷", T("Tasks.ModePomodoro"), T("Teams.PomodoroHint")),
        modeCard("Normal", "◔", T("Tasks.ModeNormal"), T("Teams.NormalHint"))
      ])
    ]);
    UI.modal({
      title: T("Teams.CreateTitle"),
      body,
      actions: [
        { label: T("Common.Cancel"), className: "btn-ghost" },
        {
          label: T("Teams.CreateAction"),
          className: "btn-primary",
          onClick: async ({ button }) => {
            if (name.value.trim().length < 3) {
              UI.showFieldError(name, T("Teams.MinNameChars"));
              return false;
            }
            UI.setLoading(button, true, T("Teams.Creating"));
            try {
              const team = await Api.post("/teams", { teamName: name.value.trim(), studyMode: mode });
              location.href = "/teams?teamId=" + team.teamId;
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
    const searchInput = UI.el("input", { class: "input", type: "search", placeholder: T("Teams.SearchPlaceholder"), "aria-label": T("Teams.NameLabel") });
    const searchButton = UI.el("button", { class: "btn btn-primary", type: "button", text: T("Teams.Search") });
    const results = UI.el("div", { class: "mt-4", "aria-live": "polite" });
    const searchPanel = UI.el("div", { class: "tab-panel" }, [
      UI.el("div", { class: "team-search" }, [searchInput, searchButton]),
      results
    ]);

    const inviteInput = UI.el("input", { class: "input", type: "text", placeholder: T("Teams.InvitePlaceholder") });
    const inviteButton = UI.el("button", { class: "btn btn-primary", type: "button", text: T("Teams.JoinAction") });
    const invitePanel = UI.el("div", { class: "tab-panel" }, [
      UI.el("p", { class: "small muted mb-4", text: T("Teams.JoinHint") }),
      UI.el("div", { class: "team-search" }, [inviteInput, inviteButton])
    ]);
    invitePanel.hidden = true;

    const tabSearch = UI.el("button", { class: "tab active", type: "button", text: T("Teams.SearchByName") });
    const tabInvite = UI.el("button", { class: "tab", type: "button", text: T("Teams.UseInvite") });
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
        UI.showFieldError(searchInput, T("Teams.EnterName"));
        return;
      }
      UI.setLoading(searchButton, true, T("Teams.Searching"));
      UI.clear(results);
      try {
        const found = await Api.get("/teams/search?name=" + encodeURIComponent(term));
        if (!found.length) {
          results.appendChild(UI.emptyState("⌕", T("Teams.NotFound"), T("Teams.NotFoundHint")));
        } else {
          found.forEach((team) => {
            const isMember = teams.some((t) => t.teamId === team.teamId);
            const isPending = pending[team.teamId] || isMember;
            const button = UI.el("button", {
              class: "btn btn-sm " + (isPending ? "" : "btn-primary"),
              type: "button",
              text: isMember ? T("Teams.MemberLabel") : (pending[team.teamId] ? T("Teams.RequestSent") : T("Teams.RequestToJoin")),
              disabled: Boolean(isPending)
            });
            button.addEventListener("click", async () => {
              UI.setLoading(button, true, T("Common.Sending"));
              try {
                await Api.post("/teams/" + team.teamId + "/join-request");
                markPending(team.teamId, team.teamName);
                button.textContent = T("Teams.RequestSent");
                button.disabled = true;
                UI.toast(T("Teams.RequestSentHint"), "success");
              } catch (error) {
                UI.toast(error.message, "error");
                UI.setLoading(button, false);
              }
            });
            results.appendChild(UI.el("div", { class: "search-result" }, [
              UI.el("div", { class: "search-result-main" }, [
                UI.el("div", { class: "search-result-name", text: team.teamName }),
                UI.el("div", { class: "search-result-meta", text: memberWord(team.memberCount) })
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
        UI.showFieldError(inviteInput, T("Teams.InvalidInvite"));
        return;
      }
      await joinByToken(token, inviteButton);
    });

    UI.modal({ title: T("Teams.JoinTitle"), body, size: "lg" });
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
    if (button) UI.setLoading(button, true, T("Teams.Joining"));
    try {
      const result = await Api.post("/teams/invite/" + encodeURIComponent(token) + "/join");
      if (result.status === "joined") {
        location.href = "/teams?teamId=" + result.teamId;
        return;
      }
      let name = T("Teams.TeamLabel") + " " + result.teamId;
      try {
        const preview = await Api.get("/teams/invite/" + encodeURIComponent(token), { allowUnauthorized: true });
        name = preview.teamName;
      } catch {
        /* ignore */
      }
      markPending(result.teamId, name);
      UI.toast(T("Teams.RequestSentHint"), "success");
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
        UI.el("p", { text: preview.accessMode === "Open" ? T("Teams.OpenHint") : T("Teams.ClosedHint") })
      ]);
      UI.modal({
        title: T("Teams.InviteTitle"),
        body,
        actions: [
          { label: T("Teams.NotNow"), className: "btn-ghost" },
          {
            label: preview.accessMode === "Open" ? T("Teams.JoinAction") : T("Teams.RequestToJoin"),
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


  async function load() {
    teams = await Api.get("/teams");
    teams.forEach((team) => clearPending(team.teamId));
    renderMobileTeams();
    return teams;
  }

  /** Slack-style workspace switcher: a menu of your teams plus create / join. */
  function openSwitcher(anchor, currentTeamId, extraItems) {
    const items = (extraItems || []).slice();
    if (items.length) items.push("-");
    teams.forEach((team) => items.push({
      label: team.name,
      icon: "hash",
      hint: String(team.teamId) === String(currentTeamId) ? "current" : memberWord(team.memberCount),
      href: "/teams?teamId=" + team.teamId
    }));
    items.push("-");
    items.push({ label: T("Teams.CreateTitle"), icon: "plus", onClick: openCreateDialog });
    items.push({ label: T("Teams.JoinTitle"), icon: "search", onClick: openJoinDialog });
    window.App.popover(anchor, items, { title: T("Teams.SwitchTeam") });
  }

  window.TeamsUi = {
    load,
    get teams() { return teams; },
    get pending() { return pending; },
    clearPending,
    openCreateDialog,
    openJoinDialog,
    handleInvite,
    openSwitcher,
    memberWord
  };
})();
