/* Owner-only spam log: recent incidents plus currently muted members. */
(function () {
  "use strict";
  const C = window.Community;
  const LABELS = {
    RateLimit: "Too many messages", DuplicateMessage: "Repeated message", ExcessiveLinks: "Too many links",
    ExcessiveCaps: "All capitals", RepeatedCharacters: "Repeated characters"
  };

  C.openSpamLog = async function () {
    const body = UI.el("div", { class: "cm-spam" }, UI.loadingBlock("Loading spam log…"));
    const dialog = UI.modal({ title: "Spam protection", body, size: "lg", actions: [{ label: "Close", className: "btn-ghost" }] });
    async function render() {
      try {
        const overview = await Api.get(C.teamPath("/spam"));
        UI.clear(body);
        body.appendChild(UI.el("p", { class: "small muted", text: "Members who send too many messages, repeat themselves or flood links are blocked automatically. Three strikes in ten minutes mutes them for ten minutes." }));
        body.appendChild(UI.el("h3", { class: "cm-section-title", text: "Muted members (" + overview.mutedMembers.length + ")" }));
        if (!overview.mutedMembers.length) body.appendChild(UI.el("p", { class: "small muted", text: "Nobody is muted right now." }));
        overview.mutedMembers.forEach((member) => {
          const button = UI.el("button", { type: "button", class: "btn btn-sm", text: "Unmute" });
          button.addEventListener("click", async () => {
            try { await Api.post(C.teamPath("/members/" + encodeURIComponent(member.userId) + "/unmute")); render(); } catch (error) { C.fail(error); }
          });
          body.appendChild(UI.el("div", { class: "cm-spam-row" }, [
            UI.el("span", { text: member.name + " — until " + UI.formatTime(member.mutedUntil) }), button]));
        });
        body.appendChild(UI.el("h3", { class: "cm-section-title", text: "Recent incidents" }));
        if (!overview.incidents.length) body.appendChild(UI.el("p", { class: "small muted", text: "No spam has been detected." }));
        overview.incidents.forEach((incident) => {
          const channel = incident.channelId ? C.channel(incident.channelId) : null;
          body.appendChild(UI.el("div", { class: "cm-spam-row" }, [
            UI.el("div", null, [
              UI.el("strong", { text: incident.userName }),
              UI.el("span", { class: "badge " + (incident.action === "Muted" ? "badge-danger" : ""), text: incident.action }),
              UI.el("span", { class: "small muted", text: " " + (LABELS[incident.reason] || incident.reason) + (channel ? " · #" + channel.name : "") + " · " + C.formatWhen(incident.createdAt) }),
              UI.el("div", { class: "cm-spam-sample small", text: incident.contentSample })
            ])
          ]));
        });
      } catch (error) {
        UI.clear(body);
        body.appendChild(UI.errorBlock(error.message, render));
      }
    }
    render();
    return dialog;
  };
})();
