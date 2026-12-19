/* Owner-only spam log: recent incidents plus currently muted members. */
(function () {
  "use strict";

  /** Translate a UI key; extra arguments fill {0}, {1}, ... in the string. */
  function T(key) {
    return window.FocusFlowI18n ? window.FocusFlowI18n.t.apply(null, arguments) : key;
  }
  const C = window.Community;
  const LABELS = {
    RateLimit: T("Spam.TooMany"), DuplicateMessage: T("Spam.Repeated"), ExcessiveLinks: T("Spam.Links"),
    ExcessiveCaps: T("Spam.Caps"), RepeatedCharacters: T("Spam.Chars")
  };

  C.openSpamLog = async function () {
    const body = UI.el("div", { class: "cm-spam" }, UI.loadingBlock(T("Spam.Loading")));
    const dialog = UI.modal({ title: T("Spam.Title"), body, size: "lg", actions: [{ label: "Close", className: "btn-ghost" }] });
    const scanOut = UI.el("div", { class: "ai-result" });
    const scanBtn = UI.el("button", { type: "button", class: "btn btn-sm", text: T("Spam.AiScan") });
    scanBtn.addEventListener("click", async () => {
      const channelId = C.state.channelId || ((C.allChannels().find((item) => item.type === T("Community.Text")) || {}).channelId);
      if (!channelId) { UI.toast(T("Community.OpenTextFirst"), "info"); return; }
      UI.setLoading(scanBtn, true, T("Spam.AiScanning"));
      UI.clear(scanOut);
      try {
        const result = await Api.post("/ai/teams/" + C.state.teamId + "/channels/" + channelId + "/spam-scan");
        UI.clear(scanOut);
        scanOut.appendChild(UI.el("p", { text: result.summary }));
        result.flagged.forEach((member) => {
          const badgeClass = member.risk === "high" ? "badge-danger" : "badge-warning";
          scanOut.appendChild(UI.el("div", { class: "cm-spam-row" }, [
            UI.el("div", null, [
              UI.el("strong", { text: member.senderName }),
              UI.el("span", { class: "badge " + badgeClass, text: member.risk.toUpperCase() }),
              UI.el("span", { class: "small muted", text: " " + T("Spam.AiMessages", member.messageCount) }),
              member.aiReason ? UI.el("div", { class: "small", text: member.aiReason }) : null,
              member.signals.length ? UI.el("ul", { class: "small" }, member.signals.map((signal) => UI.el("li", { text: signal }))) : null
            ])
          ]));
        });
      } catch (error) {
        UI.clear(scanOut);
        scanOut.appendChild(UI.el("p", { class: "small muted", text: error.message }));
      } finally {
        UI.setLoading(scanBtn, false);
      }
    });
    const scanSection = UI.el("div", { class: "cm-spam-scan" }, [scanBtn, scanOut]);

    async function render() {
      try {
        const overview = await Api.get(C.teamPath("/spam"));
        UI.clear(body);
        body.appendChild(scanSection);
        body.appendChild(UI.el("p", { class: "small muted", text: "Members who send too many messages, repeat themselves or flood links are blocked automatically. Three strikes in ten minutes mutes them for ten minutes." }));
        body.appendChild(UI.el("h3", { class: "cm-section-title", text: T("Spam.MutedMembers", overview.mutedMembers.length) }));
        if (!overview.mutedMembers.length) body.appendChild(UI.el("p", { class: "small muted", text: T("Spam.Nobody") }));
        overview.mutedMembers.forEach((member) => {
          const button = UI.el("button", { type: "button", class: "btn btn-sm", text: T("Spam.Unmute") });
          button.addEventListener("click", async () => {
            try { await Api.post(C.teamPath("/members/" + encodeURIComponent(member.userId) + "/unmute")); render(); } catch (error) { C.fail(error); }
          });
          body.appendChild(UI.el("div", { class: "cm-spam-row" }, [
            UI.el("span", { text: member.name + " — until " + UI.formatTime(member.mutedUntil) }), button]));
        });
        body.appendChild(UI.el("h3", { class: "cm-section-title", text: T("Spam.Recent") }));
        if (!overview.incidents.length) body.appendChild(UI.el("p", { class: "small muted", text: T("Spam.None") }));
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
